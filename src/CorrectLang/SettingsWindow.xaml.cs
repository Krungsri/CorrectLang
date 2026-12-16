using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CorrectLang.Core;
using static CorrectLang.L;
using Binding = System.Windows.Data.Binding;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using ComboBox = System.Windows.Controls.ComboBox;
using FontFamily = System.Windows.Media.FontFamily;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using ListBox = System.Windows.Controls.ListBox;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;

namespace CorrectLang;

/// <summary>หน้าตั้งค่าแบบ Windows 11: เปลี่ยนแล้วมีผลทันที</summary>
internal partial class SettingsWindow : Window
{
    private static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    private readonly Func<AppSettings> _current;
    private readonly Func<AppSettings, bool> _apply;
    private readonly LearnedWords _learned;
    private readonly Action<bool> _capturingHotkey;
    private readonly (string Icon, string Title, Func<UIElement> Build)[] _pages;

    public SettingsWindow(Func<AppSettings> current, Func<AppSettings, bool> apply, LearnedWords learned,
        Action<bool> capturingHotkey, int page = 0)
    {
        _current = current;
        _apply = apply;
        _learned = learned;
        _capturingHotkey = capturingHotkey;

        InitializeComponent();
#pragma warning disable WPF0001 // ธีม Fluent ของ WPF ยังติดป้ายทดลอง
        ThemeMode = ThemeMode.System;
#pragma warning restore WPF0001
        Title = T("ตั้งค่า CorrectLang", "CorrectLang Settings");
        using (var stream = typeof(SettingsWindow).Assembly.GetManifestResourceStream("app.ico")!)
            Icon = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

        _pages =
        [
            ("", T("ทั่วไป", "General"), GeneralPage),
            ("", T("ปุ่มลัด", "Shortcuts"), ShortcutPage),
            ("", T("การแจ้งเตือน", "Notifications"), NotificationPage),
            ("", T("คำที่จำไว้", "Learned words"), WordsPage),
            ("", T("โปรแกรมยกเว้น", "Excluded programs"), ExcludedPage),
        ];
        foreach (var (icon, title, _) in _pages)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new TextBlock { Text = icon, FontFamily = Icons, Margin = new Thickness(0, 2, 12, 0), VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(new TextBlock { Text = title });
            var item = new ListBoxItem { Content = row, Padding = new Thickness(10, 8, 10, 8) };
            AutomationProperties.SetName(item, title);
            Nav.Items.Add(item);
        }
        Nav.SelectionChanged += (_, _) => Reload();
        Nav.SelectedIndex = page;

        Deactivated += (_, _) => _capturingHotkey(false);
        Closed += (_, _) => _capturingHotkey(false);
    }

    public int Page => Nav.SelectedIndex;

    /// <summary>สร้างหน้าปัจจุบันใหม่จากค่าล่าสุด</summary>
    public void Reload()
    {
        var (_, title, build) = _pages[Nav.SelectedIndex];
        PageTitle.Text = title;
        PageHost.Content = build();
    }

    // ---------- หน้าต่าง ๆ ----------

    private UIElement GeneralPage()
    {
        var s = _current();
        var language = new ComboBox { Width = 140, ItemsSource = new[] { "ไทย", "English" }, SelectedIndex = s.Language == "en" ? 1 : 0 };
        AutomationProperties.SetName(language, T("ภาษาที่ใช้แสดงผล", "Display language"));
        language.SelectionChanged += (_, _) => Change(x => x with { Language = language.SelectedIndex == 1 ? "en" : "th" });

        return Scroll(
            Heading(T("การแก้ไขอัตโนมัติ", "Auto-correction")),
            Toggle(T("แปลงอัตโนมัติ", "Convert automatically"), T("สลับภาษาให้เมื่อพิมพ์ผิดแป้น", "Fix text typed with the wrong layout"),
                s.AutoConvert, v => x => x with { AutoConvert = v }),
            Toggle(T("แปลงระหว่างพิมพ์", "Convert while typing"), T("ไม่ต้องรอกด Space", "Without waiting for Space"),
                s.ConvertWhileTyping, v => x => x with { ConvertWhileTyping = v }, enabled: s.AutoConvert),
            Toggle(T("แปลงในเทอร์มินัล", "Convert in terminals"),
                T("สำหรับคุยกับ AI agent ระวังตอนพิมพ์คำสั่งและรหัสผ่าน", "For chatting with AI agents. Take care with commands and passwords"),
                s.ConvertInTerminal, v => x => x with { ConvertInTerminal = v }, enabled: s.AutoConvert),
            Toggle(T("เรียนรู้คำใหม่", "Learn new words"), T("จำจากการกดสลับเอง", "Remember words you switch yourself"),
                s.LearnNewWords, v => x => x with { LearnNewWords = v }),
            Heading(T("ระบบ", "System")),
            Toggle(T("เริ่มพร้อม Windows", "Start with Windows"), null, s.StartWithWindows, v => x => x with { StartWithWindows = v }),
            Toggle(T("รันแบบ Administrator", "Run as administrator"), T("ใช้กับโปรแกรมที่รันด้วยสิทธิ์สูง", "Needed for programs that run elevated"),
                s.RunAsAdmin, v => x => x with { RunAsAdmin = v }),
            Card(T("ภาษาที่ใช้แสดงผล", "Display language"), null, language));
    }

    private UIElement ShortcutPage()
    {
        var s = _current();
        return Scroll(
            Card(T("สลับภาษาข้อความที่กำลังป้อน", "Switch language of typed text"), null,
                HotkeyInput(T("สลับภาษาข้อความที่กำลังป้อน", "Switch language of typed text"), s.TypedHotkey,
                    x => [x.SelectionHotkey, x.ToggleHotkey], (x, key) => x with { TypedHotkey = key })),
            Card(T("สลับภาษาข้อความที่เลือก", "Switch language of selected text"), null,
                HotkeyInput(T("สลับภาษาข้อความที่เลือก", "Switch language of selected text"), s.SelectionHotkey,
                    x => [x.TypedHotkey, x.ToggleHotkey], (x, key) => x with { SelectionHotkey = key })),
            Card(T("เปิด/ปิดการทำงาน", "Turn on or off"), T("กด Delete เพื่อยกเลิกปุ่มลัดนี้", "Press Delete to clear"),
                HotkeyInput(T("เปิด/ปิดการทำงาน", "Turn on or off"), s.ToggleHotkey,
                    x => [x.TypedHotkey, x.SelectionHotkey], (x, key) => x with { ToggleHotkey = key }, clearable: true)),
            Note(T("คลิกในช่องแล้วกดชุดปุ่มที่ต้องการ", "Click a box, then press the keys you want.")));
    }

    private UIElement NotificationPage()
    {
        var s = _current();
        return Scroll(
            Toggle(T("แสดงบอลลูนแจ้งเตือน", "Show notifications"), null, s.ShowNotifications, v => x => x with { ShowNotifications = v }),
            Heading(T("เตือนเมื่อ", "Notify me about")),
            Toggle(T("แก้ไขอัตโนมัติ", "Automatic fix"), null, s.NotifyAutoFix, v => x => x with { NotifyAutoFix = v }, enabled: s.ShowNotifications),
            Toggle(T("แก้ไขโดยผู้ใช้", "Manual fix"), null, s.NotifyManualFix, v => x => x with { NotifyManualFix = v }, enabled: s.ShowNotifications),
            Toggle(T("เพิ่มคำใหม่", "New word"), null, s.NotifyNewWord, v => x => x with { NotifyNewWord = v }, enabled: s.ShowNotifications));
    }

    private UIElement WordsPage()
    {
        var learned = ListPage(
            T("คำที่ต้องการให้เป็น: เห็นแล้วไม่แปลง และพิมพ์ผิดภาษาแล้วแปลงให้", "Wanted words: never converted, and restored when typed in the wrong language."),
            _learned.All,
            word => _learned.Add([word]),
            words => _learned.Remove(words));
        var ignored = ListPage(
            T("คำยกเว้น: ไม่จำ และไม่แปลงอัตโนมัติ", "Ignored words: never learned and never converted automatically."),
            _learned.Excluded,
            word => _learned.AddExcluded([word]),
            words => _learned.RemoveExcluded(words),
            prefix: T("คำยกเว้น", "Ignored "));
        ignored.Margin = new Thickness(0, 12, 0, 0);

        var export = new Button { Content = T("ส่งออก…", "Export…"), MinWidth = 90 };
        export.Click += (_, _) => ExportWords();
        var import = new Button { Content = T("นำเข้า…", "Import…"), MinWidth = 90, Margin = new Thickness(8, 0, 0, 0) };
        import.Click += (_, _) => ImportWords();
        var backup = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        backup.Children.Add(export);
        backup.Children.Add(import);

        var page = new Grid();
        page.RowDefinitions.Add(new RowDefinition());
        page.RowDefinitions.Add(new RowDefinition());
        page.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(ignored, 1);
        Grid.SetRow(backup, 2);
        page.Children.Add(backup);
        page.Children.Add(learned);
        page.Children.Add(ignored);
        return page;
    }

    private const string BackupFilter = "CorrectLang backup (*.json)|*.json";

    private void ExportWords()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { Filter = BackupFilter, FileName = "CorrectLang-words.json" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            _learned.Export(dialog.FileName);
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            System.Windows.MessageBox.Show(this, e.Message, Title);
        }
    }

    private void ImportWords()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = BackupFilter };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            if (!_learned.Import(dialog.FileName))
                System.Windows.MessageBox.Show(this, T("ไฟล์นี้ไม่ใช่ไฟล์สำรองของ CorrectLang", "This is not a CorrectLang backup file."), Title);
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            System.Windows.MessageBox.Show(this, e.Message, Title);
        }
        Reload();
    }

    private UIElement ExcludedPage() => ListPage(
        T("ชื่อโปรแกรม (ไม่ต้องใส่ .exe) ที่ไม่ให้แปลงอัตโนมัติ", "Program names (without .exe) where nothing is converted automatically."),
        _current().ExcludedProcesses.Order(StringComparer.OrdinalIgnoreCase),
        name => Change(x => x with { ExcludedProcesses = [.. x.ExcludedProcesses, name] }),
        names => Change(x => x with { ExcludedProcesses = x.ExcludedProcesses.Except(names).ToList() }));

    // ---------- ชิ้นส่วน ----------

    private void Change(Func<AppSettings, AppSettings> edit)
    {
        _apply(edit(_current()));
        // สร้างหน้าใหม่หลังจบ event ของ control ปัจจุบัน (สำเร็จหรือไม่ก็แสดงค่าจริง)
        Dispatcher.BeginInvoke(Reload);
    }

    private static ScrollViewer Scroll(params UIElement[] children)
    {
        var stack = new StackPanel();
        foreach (var child in children) stack.Children.Add(child);
        return new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    }

    private static TextBlock Text(string text, string brush, double size = 14)
    {
        var block = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap };
        block.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return block;
    }

    private static TextBlock Heading(string text)
    {
        var block = Text(text, "TextFillColorPrimaryBrush", 13);
        block.FontWeight = FontWeights.SemiBold;
        block.Margin = new Thickness(0, 10, 0, 6);
        return block;
    }

    private static TextBlock Note(string text)
    {
        var block = Text(text, "TextFillColorSecondaryBrush", 12);
        block.Margin = new Thickness(2, 6, 0, 8);
        return block;
    }

    private static Border Card(string title, string? subtitle, FrameworkElement control)
    {
        var label = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        label.Children.Add(Text(title, "TextFillColorPrimaryBrush"));
        if (subtitle is not null) label.Children.Add(Text(subtitle, "TextFillColorSecondaryBrush", 12));

        control.VerticalAlignment = VerticalAlignment.Center;
        control.Margin = new Thickness(12, 0, 0, 0);
        var row = new DockPanel();
        DockPanel.SetDock(control, Dock.Right);
        row.Children.Add(control);
        row.Children.Add(label);

        var card = new Border { Child = row, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(16, 10, 16, 10), MinHeight = 52, Margin = new Thickness(0, 0, 0, 4) };
        card.SetResourceReference(Border.BackgroundProperty, "CardBackgroundFillColorDefaultBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "CardStrokeColorDefaultBrush");
        return card;
    }

    private Border Toggle(string title, string? subtitle, bool value, Func<bool, Func<AppSettings, AppSettings>> edit, bool enabled = true)
    {
        var box = new CheckBox { IsChecked = value, IsEnabled = enabled, Style = (Style)FindResource("Switch") };
        AutomationProperties.SetName(box, title);
        box.Checked += (_, _) => Change(edit(true));
        box.Unchecked += (_, _) => Change(edit(false));
        return Card(title, subtitle, box);
    }

    private TextBox HotkeyInput(string name, Hotkey value, Func<AppSettings, Hotkey[]> others, Func<AppSettings, Hotkey, AppSettings> set,
        bool clearable = false)
    {
        var box = new TextBox { Text = HotkeyText.Format(value), IsReadOnly = true, Width = 210, TextAlignment = TextAlignment.Center, IsUndoEnabled = false };
        AutomationProperties.SetName(box, name);
        box.GotKeyboardFocus += (_, _) => _capturingHotkey(true);
        box.LostKeyboardFocus += (_, _) => _capturingHotkey(false);
        box.PreviewKeyDown += (_, e) =>
        {
            if (clearable && e.Key == Key.Delete && Keyboard.Modifiers == ModifierKeys.None)
            {
                e.Handled = true;
                Change(x => set(x, default));
            }
            else CaptureHotkey(e, others, set);
        };
        return box;
    }

    private void CaptureHotkey(KeyEventArgs e, Func<AppSettings, Hotkey[]> others, Func<AppSettings, Hotkey, AppSettings> set)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var modifiers = Keyboard.Modifiers;
        // ปล่อย Tab และ Esc ให้ใช้เลื่อนช่องตามปกติ
        if (key is Key.Tab or Key.Escape) return;
        e.Handled = true;

        var hotkey = new Hotkey(KeyInterop.VirtualKeyFromKey(key), modifiers.HasFlag(ModifierKeys.Control),
            modifiers.HasFlag(ModifierKeys.Alt), modifiers.HasFlag(ModifierKeys.Shift));
        if (!hotkey.IsValid) return;
        if (others(_current()).Contains(hotkey))
        {
            System.Windows.MessageBox.Show(this, T("ปุ่มลัดต้องไม่ซ้ำกัน", "Shortcuts must be different."), Title);
            return;
        }
        Change(x => set(x, hotkey));
    }

    private DockPanel ListPage(string description, IEnumerable<string> items, Action<string> add, Action<string[]> remove, string prefix = "")
    {
        var list = new ListBox { SelectionMode = System.Windows.Controls.SelectionMode.Extended, ItemsSource = items.ToList() };
        AutomationProperties.SetName(list, description);
        var input = new TextBox { VerticalContentAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(input, prefix + T("รายการใหม่", "New item"));
        var addButton = new Button { Content = T("เพิ่ม", "Add"), MinWidth = 80, Margin = new Thickness(8, 0, 0, 0) };
        var removeButton = new Button { Content = T("ลบที่เลือก", "Remove"), MinWidth = 90, Margin = new Thickness(8, 0, 0, 0) };

        AutomationProperties.SetName(addButton, prefix + T("เพิ่ม", "Add"));
        AutomationProperties.SetName(removeButton, prefix + T("ลบที่เลือก", "Remove"));

        void Add()
        {
            var text = input.Text.Trim();
            if (text.Length < 2 || list.Items.Cast<string>().Contains(text, StringComparer.OrdinalIgnoreCase)) return;
            add(text);
            Dispatcher.BeginInvoke(Reload);
        }

        addButton.Click += (_, _) => Add();
        input.KeyDown += (_, e) => { if (e.Key == Key.Enter) Add(); };
        removeButton.Click += (_, _) =>
        {
            if (list.SelectedItems.Count == 0) return;
            remove([.. list.SelectedItems.Cast<string>()]);
            Dispatcher.BeginInvoke(Reload);
        };

        var bottom = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(removeButton, Dock.Right);
        DockPanel.SetDock(addButton, Dock.Right);
        bottom.Children.Add(removeButton);
        bottom.Children.Add(addButton);
        bottom.Children.Add(input);

        var note = Note(description);
        var page = new DockPanel();
        DockPanel.SetDock(note, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        page.Children.Add(note);
        page.Children.Add(bottom);
        page.Children.Add(list);
        return page;
    }
}
