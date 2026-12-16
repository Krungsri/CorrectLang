using System.IO;
using CorrectLang.Core;
using static CorrectLang.L;

namespace CorrectLang;

/// <summary>ไอคอนที่ system tray, บอลลูนแจ้งเตือน และหน้าตั้งค่า</summary>
internal sealed class TrayApp : IDisposable
{
    private readonly string _settingsPath;
    private readonly LearnedWords _learned;
    private readonly KeyboardEngine _engine;
    private readonly NotifyIcon _tray = new() { Icon = AppIcons.Tray, Visible = true };
    private AppSettings _settings;
    private SettingsWindow? _window;
    private Toast? _toast;
    private LearnedEntry? _toastEntry;
    private readonly System.Windows.Forms.Timer _resume = new();

    public TrayApp(string folder, AppSettings settings)
    {
        _settingsPath = Path.Combine(folder, "settings.json");
        _settings = settings;
        _learned = new LearnedWords(Path.Combine(folder, "words.json"));
        _engine = new KeyboardEngine(new Detector(WordList.English(), WordList.Thai(), _learned), _learned, settings);
        _engine.Notice += ShowNotice;
        _engine.WordLearned += ShowNewWord;
        _engine.WordRetracted += entry =>
        {
            if (_toastEntry == entry) _toast?.Close();
            _window?.Reload();
        };
        _engine.ToggleRequested += () =>
        {
            SetEnabled(!_engine.Enabled);
            BuildMenu();
            Show(new Toast("CorrectLang", _engine.Enabled ? T("เปิดใช้งานแล้ว", "Enabled") : T("ปิดใช้งานแล้ว", "Disabled")));
        };
        _resume.Tick += (_, _) =>
        {
            SetEnabled(true);
            BuildMenu();
            if (_settings.ShowNotifications) Show(new Toast("CorrectLang", T("หมดเวลาพัก เปิดใช้งานแล้ว", "Pause is over. Enabled again.")));
        };
        _tray.DoubleClick += (_, _) => ShowSettings();
        BuildMenu();
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnThemeChanged;
    }

    private void BuildMenu()
    {
        var menu = TrayMenu.Build(_settings, _engine.Enabled, new TrayActions(
            SetEnabled: SetEnabled,
            SetAuto: value => UseFromMenu(_settings with { AutoConvert = value }),
            SetTyping: value => UseFromMenu(_settings with { ConvertWhileTyping = value }),
            ShowSettings: () => ShowSettings(),
            Exit: Application.Exit,
            Pause: time =>
            {
                SetEnabled(false);
                _resume.Interval = (int)time.TotalMilliseconds;
                _resume.Start();
                SynchronizationContext.Current!.Post(_ => BuildMenu(), null);
            },
            CurrentApp: () => (_engine.LastApp, _settings.ExcludedProcesses.Contains(_engine.LastApp, StringComparer.OrdinalIgnoreCase)),
            ToggleExcluded: name => UseFromMenu(_settings with
            {
                ExcludedProcesses = _settings.ExcludedProcesses.Contains(name, StringComparer.OrdinalIgnoreCase)
                    ? _settings.ExcludedProcesses.Where(p => !p.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList()
                    : [.. _settings.ExcludedProcesses, name],
            })));

        var old = _tray.ContextMenuStrip;
        _tray.ContextMenuStrip = menu;
        old?.Dispose();

        // ข้อความ tooltip ของ tray ยาวได้ไม่เกิน 127 ตัวอักษร
        var tip = $"CorrectLang\n{HotkeyText.Format(_settings.TypedHotkey)}\n{HotkeyText.Format(_settings.SelectionHotkey)}";
        _tray.Text = tip.Length > 127 ? tip[..127] : tip;
    }

    /// <summary>เปิดหรือปิดเองจะยกเลิกการพักที่ค้างอยู่</summary>
    private void SetEnabled(bool value)
    {
        _resume.Stop();
        _engine.Enabled = value;
        _tray.Icon = value ? AppIcons.Tray : AppIcons.TrayDisabled;
    }

    private void OnThemeChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (e.Category == Microsoft.Win32.UserPreferenceCategory.General && _tray.ContextMenuStrip is not { Visible: true })
            BuildMenu();
    }

    private void Use(AppSettings settings)
    {
        _settings = settings;
        _engine.Settings = settings;
        settings.Save(_settingsPath);
    }

    private void UseFromMenu(AppSettings settings)
    {
        Use(settings);
        _window?.Reload();
    }

    public void ShowSettings(int page = 0)
    {
        if (_window is not null)
        {
            _window.WindowState = System.Windows.WindowState.Normal;
            _window.Activate();
            return;
        }
        _window = new SettingsWindow(() => _settings, Apply, _learned, capturing => _engine.Paused = capturing, page);
        _window.Closed += (_, _) => _window = null;
        // ให้หน้าต่าง WPF รับแป้นพิมพ์ได้ภายใต้ message loop ของ WinForms
        System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(_window);
        _window.Show();
        _window.Activate();
    }

    private bool Apply(AppSettings updated)
    {
        var previous = _settings;
        var startupChanged = updated.StartWithWindows != previous.StartWithWindows
            || updated.StartWithWindows && updated.RunAsAdmin != previous.RunAsAdmin;
        if (startupChanged && !Startup.Apply(updated.StartWithWindows, updated.RunAsAdmin))
        {
            MessageBox.Show(T("ตั้งค่าการเริ่มพร้อม Windows ไม่สำเร็จ", "Could not change the startup setting."), "CorrectLang");
            return false;
        }

        Use(updated);
        L.English = updated.Language == "en";

        if (updated.RunAsAdmin != previous.RunAsAdmin && updated.RunAsAdmin != Startup.IsElevated)
        {
            var restarted = updated.RunAsAdmin ? Startup.RestartElevated() : Startup.RestartNormal();
            if (restarted) Application.Exit();
            else Use(updated with { RunAsAdmin = previous.RunAsAdmin });
            return restarted;
        }

        // สร้างเมนูและหน้าต่างใหม่หลังจบ event ปัจจุบัน ให้ตรงกับค่าและภาษาล่าสุด
        SynchronizationContext.Current!.Post(_ =>
        {
            BuildMenu();
            if (updated.Language == previous.Language || _window is null) return;
            var page = _window.Page;
            _window.Close();
            ShowSettings(page);
        }, null);
        return true;
    }

    private void ShowNotice(NoticeKind kind, string text)
    {
        var (wanted, title) = kind == NoticeKind.AutoFix
            ? (_settings.NotifyAutoFix, T("แก้ไขอัตโนมัติ", "Automatic fix"))
            : (_settings.NotifyManualFix, T("แก้ไขโดยผู้ใช้", "Manual fix"));
        if (!_settings.ShowNotifications || !wanted) return;
        if (_toast is { HasActions: true }) return; // ไม่บังปุ่มของการแจ้งคำใหม่
        Show(new Toast(title, text));
    }

    private void ShowNewWord(LearnedEntry entry)
    {
        _window?.Reload();
        if (!_settings.ShowNotifications || !_settings.NotifyNewWord) return;

        Show(new Toast(T("จำคำใหม่แล้ว", "New word learned"), entry.Wanted,
            (T("เลิกจำ", "Forget"), () => { _learned.Undo(entry); _window?.Reload(); }),
            (T("ยกเว้นคำนี้", "Always ignore"), () => { _learned.Exclude(entry); _window?.Reload(); })));
        _toastEntry = entry;
    }

    private void Show(Toast toast)
    {
        _toast?.Close();
        _toast = toast;
        _toastEntry = null;
        toast.Closed += (_, _) => { if (_toast == toast) _toast = null; };
        toast.Show();
    }

    public void Dispose()
    {
        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnThemeChanged;
        _resume.Dispose();
        _engine.Dispose();
        _tray.Dispose();
    }
}
