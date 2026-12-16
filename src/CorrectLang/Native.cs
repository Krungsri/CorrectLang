using System.Runtime.InteropServices;

namespace CorrectLang;

internal static class Native
{
    public const int WH_KEYBOARD_LL = 13;
    public const int WH_MOUSE_LL = 14;
    public const int WM_KEYDOWN = 0x100;
    public const int WM_KEYUP = 0x101;
    public const int WM_SYSKEYDOWN = 0x104;
    public const int WM_SYSKEYUP = 0x105;
    public const int WM_LBUTTONDOWN = 0x201;
    public const int WM_RBUTTONDOWN = 0x204;
    public const int WM_MBUTTONDOWN = 0x207;
    public const int WM_INPUTLANGCHANGEREQUEST = 0x50;
    public const uint LLKHF_EXTENDED = 0x01;

    public const ushort VK_BACK = 0x08;
    public const ushort VK_TAB = 0x09;
    public const ushort VK_RETURN = 0x0D;
    public const ushort VK_SHIFT = 0x10;
    public const ushort VK_CONTROL = 0x11;
    public const ushort VK_MENU = 0x12;
    public const ushort VK_CAPITAL = 0x14;
    public const ushort VK_SPACE = 0x20;
    public const ushort VK_LWIN = 0x5B;
    public const ushort VK_RWIN = 0x5C;
    public const ushort VK_LSHIFT = 0xA0;
    public const ushort VK_RSHIFT = 0xA1;
    public const ushort VK_LCONTROL = 0xA2;
    public const ushort VK_RCONTROL = 0xA3;
    public const ushort VK_LMENU = 0xA4;
    public const ushort VK_RMENU = 0xA5;

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x2;
    private const uint KEYEVENTF_UNICODE = 0x4;

    /// <summary>ติดป้ายอินพุตที่แอปส่งเอง เพื่อไม่ให้ hook รับกลับมาประมวลผลซ้ำ</summary>
    public static readonly nint OwnInput = 0x434C4E47;

    public delegate nint HookProc(int code, nint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public nint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public KEYBDINPUT keyboard;
        [FieldOffset(0)] public MOUSEINPUT mouse; // สมาชิกที่ใหญ่สุด กำหนดขนาดของ union
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public nint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public nint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left, top, right, bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO
    {
        public int cbSize;
        public uint flags;
        public nint hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
        public RECT rcCaret;
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern nint SetWindowsHookEx(int idHook, HookProc proc, nint hMod, uint threadId);

    [DllImport("user32.dll")]
    public static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    public static extern nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    public static extern nint GetModuleHandle(string? name);

    [DllImport("user32.dll")]
    public static extern short GetKeyState(int vk);

    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int vk);

    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint hwnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint hwnd, char[] name, int max);

    [DllImport("user32.dll")]
    private static extern nint GetKeyboardLayout(uint threadId);

    [DllImport("user32.dll")]
    private static extern int GetKeyboardLayoutList(int count, nint[]? list);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(nint hwnd, int msg, nint wParam, nint lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, INPUT[] inputs, int size);

    private static nint FocusedWindow()
    {
        var foreground = GetForegroundWindow();
        var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
        var thread = GetWindowThreadProcessId(foreground, out _);
        return GetGUIThreadInfo(thread, ref info) && info.hwndFocus != 0 ? info.hwndFocus : foreground;
    }

    private static bool IsThai(nint layout) => (layout & 0x3FF) == 0x1E;
    private static bool IsEnglish(nint layout) => (layout & 0x3FF) == 0x09;

    /// <summary>ภาษาแป้นพิมพ์ของหน้าต่างที่ใช้งานอยู่: true ไทย, false อังกฤษ, null ภาษาอื่น</summary>
    public static bool? ForegroundIsThai()
    {
        var layout = GetKeyboardLayout(GetWindowThreadProcessId(FocusedWindow(), out _));
        if (IsThai(layout)) return true;
        return IsEnglish(layout) ? false : null;
    }

    public static void SwitchForegroundLayout(bool thai)
    {
        var layouts = new nint[GetKeyboardLayoutList(0, null)];
        GetKeyboardLayoutList(layouts.Length, layouts);
        var target = Array.Find(layouts, l => thai ? IsThai(l) : IsEnglish(l));
        if (target != 0) PostMessage(FocusedWindow(), WM_INPUTLANGCHANGEREQUEST, 0, target);
    }

    public static bool ForegroundIsConsole()
    {
        var name = new char[256];
        var length = GetClassName(GetForegroundWindow(), name, name.Length);
        return new string(name, 0, length) is "ConsoleWindowClass" or "CASCADIA_HOSTING_WINDOW_CLASS" or "mintty";
    }

    /// <summary>แถบงาน ถาดระบบ หรือเดสก์ท็อป</summary>
    public static bool ForegroundIsShell()
    {
        var name = new char[256];
        var length = GetClassName(GetForegroundWindow(), name, name.Length);
        return new string(name, 0, length) is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "NotifyIconOverflowWindow"
            or "TopLevelWindowForOverflowXamlIsland" or "Progman" or "WorkerW";
    }

    private static INPUT Key(ushort vk, ushort scan, uint flags) => new()
    {
        type = INPUT_KEYBOARD,
        data = new InputUnion
        {
            keyboard = new KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = flags, dwExtraInfo = OwnInput },
        },
    };

    private static void Send(List<INPUT> inputs)
    {
        if (inputs.Count > 0) SendInput((uint)inputs.Count, [.. inputs], Marshal.SizeOf<INPUT>());
    }

    public static void KeyDown(ushort vk) => Send([Key(vk, 0, 0)]);

    public static void KeyUp(ushort vk) => Send([Key(vk, 0, KEYEVENTF_KEYUP)]);

    public static void Tap(ushort vk) => Send([Key(vk, 0, 0), Key(vk, 0, KEYEVENTF_KEYUP)]);

    public static string ForegroundProcessName()
    {
        GetWindowThreadProcessId(FocusedWindow(), out var id);
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById((int)id);
            return process.ProcessName;
        }
        catch (ArgumentException)
        {
            return "";
        }
    }

    public static bool FocusedIsWin32Password()
    {
        const int GWL_STYLE = -16, ES_PASSWORD = 0x20;
        var focused = FocusedWindow();
        var name = new char[256];
        var length = GetClassName(focused, name, name.Length);
        return new string(name, 0, length).Contains("EDIT", StringComparison.OrdinalIgnoreCase)
            && (GetWindowLong(focused, GWL_STYLE) & ES_PASSWORD) != 0;
    }

    public static bool FullScreenGameRunning()
    {
        const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;
        return SHQueryUserNotificationState(out var state) == 0 && state == QUNS_RUNNING_D3D_FULL_SCREEN;
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(nint hwnd, int index);

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    public static void Retype(int deleteCount, string text)
    {
        var inputs = new List<INPUT>((deleteCount + text.Length) * 2);
        for (var i = 0; i < deleteCount; i++)
        {
            inputs.Add(Key(VK_BACK, 0, 0));
            inputs.Add(Key(VK_BACK, 0, KEYEVENTF_KEYUP));
        }
        foreach (var c in text)
        {
            inputs.Add(Key(0, c, KEYEVENTF_UNICODE));
            inputs.Add(Key(0, c, KEYEVENTF_UNICODE | KEYEVENTF_KEYUP));
        }
        Send(inputs);
    }
}
