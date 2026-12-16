using System.IO;
using System.Windows.Automation;
using CorrectLang.Core;

namespace CorrectLang;

/// <summary>บอกว่าช่องที่กำลังพิมพ์อยู่ห้ามแปลงอัตโนมัติและห้ามจำคำ</summary>
internal sealed class FocusGuard : IDisposable
{
    private static readonly string OwnProcess = System.Diagnostics.Process.GetCurrentProcess().ProcessName;

    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 300 };
    private volatile bool _password;
    private volatile bool _terminal;
    private bool _excludedWindow;
    private bool _querying;

    private readonly Func<IEnumerable<string>> _excludedProcesses;

    public FocusGuard(Func<IEnumerable<string>> excludedProcesses)
    {
        _excludedProcesses = excludedProcesses;
        // focus ย้ายได้โดยไม่มีปุ่มหรือคลิกที่เราเห็น จึงตรวจซ้ำเป็นระยะ
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
    }

    /// <summary>เทอร์มินัลที่ฝังในโปรแกรมอื่น เช่น VS Code</summary>
    public bool Terminal => _terminal;

    /// <summary>โปรแกรมล่าสุดที่ผู้ใช้อยู่ ไม่นับแอปนี้กับแถบงาน ใช้กับเมนู "ยกเว้นโปรแกรมนี้"</summary>
    public string LastApp { get; private set; } = "";

    public bool Excluded => _excludedWindow || _terminal || _password || Native.FocusedIsWin32Password();

    /// <summary>ตรวจใหม่แบบไม่บล็อก hook เพราะ UI Automation อาจตอบช้า</summary>
    public async void Refresh()
    {
        if (_querying) return;
        _querying = true;
        try
        {
            await Task.Delay(30); // ให้คลิกหรือ Tab ที่เพิ่งเกิดย้าย focus เสร็จก่อน
            var process = Native.ForegroundProcessName();
            if (process.Length > 0 && !process.Equals(OwnProcess, StringComparison.OrdinalIgnoreCase) && !Native.ForegroundIsShell())
                LastApp = process;
            // ไม่แปลงในหน้าตั้งค่าของตัวเอง ไม่อย่างนั้นจะพิมพ์คำที่อยากเพิ่มไม่ได้
            _excludedWindow = Native.ForegroundIsConsole() || Native.FullScreenGameRunning()
                || process.Equals(OwnProcess, StringComparison.OrdinalIgnoreCase)
                || _excludedProcesses().Contains(process, StringComparer.OrdinalIgnoreCase);
            (_password, _terminal) = await Task.Run(() => InspectFocus(process));
        }
        finally
        {
            _querying = false;
        }
    }

    private static (bool Password, bool Terminal) InspectFocus(string process)
    {
        try
        {
            if (AutomationElement.FocusedElement is not { } element) return default;
            var current = element.Current;
            return (current.IsPassword, TerminalFocus.Matches(process, current.ClassName, current.Name));
        }
        catch (Exception e) when (e is ElementNotAvailableException or InvalidOperationException
            or System.Runtime.InteropServices.COMException or TimeoutException or ArgumentException)
        {
            return default;
        }
    }

    public void Dispose() => _timer.Dispose();
}
