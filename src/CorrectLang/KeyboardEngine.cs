using System.ComponentModel;
using System.Runtime.InteropServices;
using CorrectLang.Core;

namespace CorrectLang;

/// <summary>ดักแป้นพิมพ์ทั้งระบบ จำคำล่าสุด และจัดการปุ่มลัดทั้งสองปุ่ม</summary>
internal sealed class KeyboardEngine : IDisposable
{
    private readonly TypedWord _word = new();
    private readonly Control _ui = new();
    private readonly Native.HookProc _keyboardProc; // เก็บ delegate ไว้ไม่ให้ GC เก็บกวาด
    private readonly Native.HookProc _mouseProc;
    private readonly nint _keyboardHook;
    private readonly nint _mouseHook;
    private readonly HashSet<uint> _swallowed = [];
    private nint _window;
    private readonly HashSet<ushort> _held = []; // ปุ่ม Shift, Ctrl, Alt ที่ผู้ใช้กดค้างอยู่จริง
    private bool _busy;
    private readonly Detector _detector;
    private readonly LearnedWords _learned;
    private readonly FocusGuard _guard;
    // หยุดพิมพ์หลังกดสลับเองเท่านี้ ถือว่าจบคำแล้ว (คำท้ายประโยคไม่มี Space ตามมา)
    private readonly System.Windows.Forms.Timer _learnDelay = new() { Interval = 1000 };
    private LearnedEntry? _learnedEarly; // จำไปแล้วระหว่างที่คำยังอาจพิมพ์ต่อได้
    private readonly LayoutTracker _layout = new();

    public AppSettings Settings { get; set; }

    public bool Enabled { get; set; } = true;

    /// <summary>หยุดชั่วคราวระหว่างหน้าตั้งค่ารับปุ่มลัดใหม่</summary>
    public bool Paused { get; set; }

    public event Action<NoticeKind, string>? Notice;

    public event Action? ToggleRequested;

    public string LastApp => _guard.LastApp;

    public event Action<LearnedEntry>? WordLearned;

    /// <summary>คำที่จำไปแล้วกลายเป็นคำครึ่งเดียว เพราะผู้ใช้พิมพ์ต่อ</summary>
    public event Action<LearnedEntry>? WordRetracted;

    public KeyboardEngine(Detector detector, LearnedWords learned, AppSettings settings)
    {
        _detector = detector;
        _learned = learned;
        Settings = settings;
        _guard = new FocusGuard(() => Settings.ExcludedProcesses);
        _learnDelay.Tick += (_, _) =>
        {
            _learnDelay.Stop();
            _learnedEarly = CommitLearning();
        };
        _ui.CreateControl();
        _ = _ui.Handle;
        _keyboardProc = OnKeyboard;
        _mouseProc = OnMouse;
        var module = Native.GetModuleHandle(null);
        _keyboardHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _keyboardProc, module, 0);
        _mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseProc, module, 0);
        if (_keyboardHook == 0 || _mouseHook == 0) throw new Win32Exception();
    }

    private nint OnMouse(int code, nint wParam, nint lParam)
    {
        // คลิกแล้วเคอร์เซอร์อาจย้าย คำที่จำไว้จึงใช้ไม่ได้
        if (code >= 0 && wParam is Native.WM_LBUTTONDOWN or Native.WM_RBUTTONDOWN or Native.WM_MBUTTONDOWN)
        {
            EndWord();
            _guard.Refresh();
        }
        return Native.CallNextHookEx(0, code, wParam, lParam);
    }

    private nint OnKeyboard(int code, nint wParam, nint lParam)
    {
        if (code >= 0)
        {
            var key = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
            if (key.dwExtraInfo != Native.OwnInput)
            {
                var down = wParam is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN;
                if (Handle(key, down)) return 1;
            }
        }
        return Native.CallNextHookEx(0, code, wParam, lParam);
    }

    /// <returns>true เมื่อต้องกลืนปุ่มนี้ ไม่ส่งต่อให้โปรแกรมปลายทาง</returns>
    private bool Handle(Native.KBDLLHOOKSTRUCT key, bool down)
    {
        var vk = (ushort)key.vkCode;
        if (vk is >= Native.VK_LSHIFT and <= Native.VK_RMENU)
        {
            if (down) _held.Add(vk);
            else _held.Remove(vk);
            // ผู้ใช้อาจกำลังสลับภาษาเอง (Alt+Shift) จึงเลิกเชื่อค่าที่แอปสั่งไว้
            if (vk >= Native.VK_LCONTROL) _layout.Forget();
            return false;
        }
        if (!down) return _swallowed.Remove(key.vkCode);
        if (Paused) return false;
        // ต้องตรวจก่อน Enabled ไม่อย่างนั้นปิดแล้วเปิดกลับด้วยปุ่มลัดไม่ได้
        if (Settings.ToggleHotkey.IsValid && CurrentHotkey(vk) == Settings.ToggleHotkey
            && !Pressed(Native.VK_LWIN) && !Pressed(Native.VK_RWIN))
        {
            if (_swallowed.Add(key.vkCode))
            {
                EndWord();
                _ui.BeginInvoke(() => ToggleRequested?.Invoke());
            }
            return true;
        }
        if (!Enabled) return false;

        var window = Native.GetForegroundWindow();
        if (window != _window)
        {
            EndWord();
            _window = window;
            _layout.Forget();
            _guard.Refresh();
        }

        // Win+Space หรือปุ่ม ` ก็สลับภาษาได้เช่นกัน
        if (key.scanCode == 0x29 || vk is Native.VK_LWIN or Native.VK_RWIN) _layout.Forget();
        if (vk is Native.VK_LWIN or Native.VK_RWIN) return false;

        var pressed = CurrentHotkey(vk);
        var win = Pressed(Native.VK_LWIN) || Pressed(Native.VK_RWIN);
        var (ctrl, alt, shift) = (pressed.Ctrl, pressed.Alt, pressed.Shift);

        if (!win && pressed == Settings.TypedHotkey && (_word.Length > 0 || _busy))
        {
            _swallowed.Add(key.vkCode);
            _ui.BeginInvoke(ConvertTypedWord);
            return true;
        }
        if (!win && pressed == Settings.SelectionHotkey)
        {
            if (_swallowed.Add(key.vkCode)) _ui.BeginInvoke(ConvertSelectionAsync); // กันปุ่มค้างยิงซ้ำ
            return true;
        }
        if (ctrl || alt || win)
        {
            EndWord();
            return false;
        }

        if (vk == Native.VK_CAPITAL) return false;
        if (vk == Native.VK_BACK)
        {
            if (_word.Length > 0) ContinueWord();
            _word.Backspace();
            return false;
        }
        if (vk == Native.VK_SPACE) return OnSpace(key.vkCode, shift);
        if (vk == Native.VK_RETURN) return OnEnter(key.vkCode);
        if (vk == Native.VK_TAB) { EndWord(atBoundary: true); _guard.Refresh(); return false; }

        var usKey = (key.flags & Native.LLKHF_EXTENDED) == 0 ? UsKeyFromScanCode(key.scanCode) : null;
        var thai = usKey is null ? null : _layout.CurrentIsThai();
        if (usKey is null || thai is null) { EndWord(); return false; }

        var capsLock = (Native.GetKeyState(Native.VK_CAPITAL) & 1) != 0;
        if (_word.StartsNewWord(thai.Value))
        {
            var afterSpace = _word.EndsWithSpace;
            EndWord(atBoundary: afterSpace);
        }
        else
        {
            ContinueWord();
        }
        _word.Filtering = !_guard.Excluded;
        var shown = _word.Length == 0 ? 0 : _word.OnScreen().Length;
        _word.Add(usKey.Value, shift, capsLock, thai.Value);

        if (Settings.ConvertWhileTyping && ShouldAutoConvert(finished: false))
        {
            // ปุ่มนี้ยังไม่ถึงโปรแกรมปลายทาง จึงลบเท่าที่เห็นก่อนกดปุ่มนี้
            _swallowed.Add(key.vkCode);
            ApplyAutoConvert(shown);
            return true;
        }
        if (_word.OnScreen().Length > shown) return false;
        _swallowed.Add(key.vkCode); // สระหรือวรรณยุกต์ลอย ไม่ส่งต่อ
        return true;
    }

    private Hotkey CurrentHotkey(ushort vk)
    {
        // เผื่อพลาดเหตุการณ์ปล่อยปุ่ม เช่นตอนล็อกหน้าจอ
        _held.RemoveWhere(k => !Pressed(k));
        return new Hotkey(vk,
            _held.Contains(Native.VK_LCONTROL) || _held.Contains(Native.VK_RCONTROL),
            _held.Contains(Native.VK_LMENU) || _held.Contains(Native.VK_RMENU),
            _held.Contains(Native.VK_LSHIFT) || _held.Contains(Native.VK_RSHIFT));
    }

    private bool OnSpace(uint vkCode, bool shift)
    {
        var convert = !_word.EndsWithSpace && ShouldAutoConvert(finished: true);
        if (convert)
        {
            _swallowed.Add(vkCode);
            ApplyAutoConvert(_word.OnScreen().Length);
            WithModifiersReleased(() => Native.Tap(Native.VK_SPACE));
        }
        _learnDelay.Stop();
        CommitLearning();
        _word.AddSpace();
        return convert;
    }

    private bool OnEnter(uint vkCode)
    {
        var convert = !_word.EndsWithSpace && ShouldAutoConvert(finished: true);
        if (convert)
        {
            // แปลงก่อนแล้วค่อยส่ง Enter ไม่อย่างนั้นข้อความผิดจะถูกส่งออกไปก่อน
            _swallowed.Add(vkCode);
            ApplyAutoConvert(_word.OnScreen().Length);
            Native.Tap(Native.VK_RETURN);
        }
        EndWord(atBoundary: true);
        return convert;
    }

    private bool ShouldAutoConvert(bool finished) =>
        Settings.AutoConvert && _word.Length > 0 && !_word.Locked && !_busy && !_guard.Excluded &&
        _detector.ShouldConvert(_word.Render(_word.Thai), _word.Render(!_word.Thai), _word.Thai, finished);

    private void ApplyAutoConvert(int deleteCount)
    {
        var text = _word.Toggle();
        _word.Lock();
        WithModifiersReleased(() => Native.Retype(deleteCount, text));
        _layout.Switch(_word.Thai);
        Raise(NoticeKind.AutoFix, $"{_word.Render(!_word.Thai).Trim()} → {text.Trim()}");
    }

    // ส่งต่อผ่าน message loop เพราะ hook ต้องคืนค่าให้เร็ว
    private void Raise(NoticeKind kind, string text) => _ui.BeginInvoke(() => Notice?.Invoke(kind, text));

    private LearnedEntry? CommitLearning()
    {
        if (!_word.PendingLearn) return null;
        _word.PendingLearn = false;
        if (!Settings.LearnNewWords || _guard.Excluded) return null;
        var entry = _learned.Learn(_word.Render(_word.Thai), _word.Render(!_word.Thai));
        if (entry is not null) _ui.BeginInvoke(() => WordLearned?.Invoke(entry));
        return entry;
    }

    /// <summary>ผู้ใช้ยังแก้คำเดิมอยู่: เลื่อนการจำไปตอนจบคำ และถอนคำครึ่งเดียวที่จำไปแล้ว</summary>
    private void ContinueWord()
    {
        _learnDelay.Stop();
        if (_learnedEarly is not { } entry) return;
        _learnedEarly = null;
        _learned.Undo(entry);
        _word.PendingLearn = true;
        _ui.BeginInvoke(() => WordRetracted?.Invoke(entry));
    }

    private void EndWord(bool atBoundary = false)
    {
        _learnDelay.Stop();
        CommitLearning();
        _learnedEarly = null;
        _word.Clear(atBoundary);
    }

    private static bool Pressed(int vk) => (Native.GetAsyncKeyState(vk) & 0x8000) != 0;

    private static char? UsKeyFromScanCode(uint scan) => scan switch
    {
        0x29 => '`',
        >= 0x02 and <= 0x0D => "1234567890-="[(int)scan - 0x02],
        >= 0x10 and <= 0x1B => "qwertyuiop[]"[(int)scan - 0x10],
        0x2B => '\\',
        >= 0x1E and <= 0x28 => "asdfghjkl;'"[(int)scan - 0x1E],
        >= 0x2C and <= 0x35 => "zxcvbnm,./"[(int)scan - 0x2C],
        _ => null,
    };

    private void ConvertTypedWord()
    {
        if (_word.Length == 0) return;
        ContinueWord(); // สลับซ้ำ: นับใหม่ และจำเฉพาะผลสุดท้าย
        var length = _word.OnScreen().Length;
        var text = _word.Toggle();
        _word.Lock();
        _word.PendingLearn = true;
        WithModifiersReleased(() => Native.Retype(length, text));
        _layout.Switch(_word.Thai);
        Raise(NoticeKind.ManualFix, $"{_word.Render(!_word.Thai).Trim()} → {text.Trim()}");
        if (_word.EndsWithSpace) CommitLearning(); // คำจบแล้ว จำได้เลย
        else _learnDelay.Start();
    }

    private async void ConvertSelectionAsync()
    {
        // Ctrl+C ใน terminal คือการยกเลิกคำสั่ง จึงไม่ทำ
        if (_busy || Native.ForegroundIsConsole() || _guard.Terminal) return;
        _busy = true;
        try
        {
            EndWord();
            _layout.Forget();
            if (await SelectionConverter.RunAsync(WithModifiersReleased) is { } converted)
                Raise(NoticeKind.ManualFix, converted.Length > 60 ? converted[..60] + "…" : converted);
        }
        catch (ExternalException)
        {
            // โปรแกรมอื่นถือ clipboard ค้างอยู่ ผู้ใช้กดปุ่มลัดใหม่ได้
        }
        finally
        {
            _busy = false;
        }
    }

    /// <summary>ปล่อย Shift, Ctrl, Alt ชั่วคราวระหว่างส่งปุ่ม แล้วกดกลับถ้าผู้ใช้ยังกดค้างอยู่</summary>
    private void WithModifiersReleased(Action send)
    {
        var held = _held.ToArray();
        // แตะ Ctrl ก่อนปล่อย Alt ไม่ให้โปรแกรมเปิดแถบเมนู
        if (held.Any(k => k is Native.VK_LMENU or Native.VK_RMENU)) Native.Tap(Native.VK_CONTROL);
        foreach (var k in held) Native.KeyUp(k);
        send();
        foreach (var k in held) Native.KeyDown(k);
    }

    public void Dispose()
    {
        Native.UnhookWindowsHookEx(_keyboardHook);
        Native.UnhookWindowsHookEx(_mouseHook);
        _learnDelay.Dispose();
        _guard.Dispose();
        _ui.Dispose();
    }
}

internal enum NoticeKind { AutoFix, ManualFix }
