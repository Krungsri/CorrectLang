using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace CorrectLang;

/// <summary>การเริ่มพร้อม Windows และการรันแบบ Administrator</summary>
internal static class Startup
{
    private const string Name = "CorrectLang";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool IsElevated { get; } =
        new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

    /// <summary>
    /// สิทธิ์ปกติใช้ Run key ส่วนสิทธิ์ Administrator ใช้ Scheduled Task เพื่อไม่ต้องถาม UAC ทุกครั้งที่ล็อกอิน
    /// </summary>
    /// <returns>false เมื่อผู้ใช้ยกเลิก UAC หรือ Windows ไม่ยอมทำ</returns>
    public static bool Apply(bool startWithWindows, bool asAdmin)
    {
        var useTask = startWithWindows && asAdmin;
        if (useTask)
        {
            if (!CreateTask()) return false;
        }
        else if (TaskExists() && !Schtasks($"/Delete /TN {Name} /F", elevate: true))
        {
            return false;
        }

        using var run = Registry.CurrentUser.CreateSubKey(RunKey);
        if (startWithWindows && !useTask) run.SetValue(Name, $"\"{Environment.ProcessPath}\"");
        else run.DeleteValue(Name, throwOnMissingValue: false);
        return true;
    }

    /// <summary>เปิดตัวเองใหม่ด้วยสิทธิ์ Administrator</summary>
    public static bool RestartElevated(string arguments = "") => Start(Environment.ProcessPath!, arguments, "runas");

    /// <summary>เปิดตัวเองใหม่ด้วยสิทธิ์ปกติ โดยให้ Explorer เป็นผู้เปิด</summary>
    public static bool RestartNormal() => Start("explorer.exe", $"\"{Environment.ProcessPath}\"", "");

    private static bool TaskExists() => Schtasks($"/Query /TN {Name}", elevate: false);

    private static bool CreateTask()
    {
        var user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
        var exe = SecurityElement.Escape(Environment.ProcessPath);
        // ค่าปกติของ schtasks จะไม่รันบนแบตเตอรี่และปิดเองหลัง 72 ชั่วโมง จึงต้องกำหนดผ่าน XML
        var xml = $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <Triggers><LogonTrigger><UserId>{user}</UserId></LogonTrigger></Triggers>
              <Principals><Principal id="Author"><UserId>{user}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
              </Settings>
              <Actions Context="Author"><Exec><Command>{exe}</Command></Exec></Actions>
            </Task>
            """;
        var file = Path.Combine(Path.GetTempPath(), $"{Name}-{Guid.NewGuid():N}.xml");
        File.WriteAllText(file, xml, Encoding.Unicode);
        try
        {
            return Schtasks($"/Create /TN {Name} /XML \"{file}\" /F", elevate: true);
        }
        finally
        {
            File.Delete(file);
        }
    }

    private static bool Schtasks(string arguments, bool elevate) =>
        Start(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), arguments,
            elevate && !IsElevated ? "runas" : "", wait: true);

    private static bool Start(string file, string arguments, string verb, bool wait = false)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(file, arguments)
            {
                UseShellExecute = true,
                Verb = verb,
                WindowStyle = ProcessWindowStyle.Hidden,
            });
            if (!wait) return true;
            process!.WaitForExit();
            return process.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false; // ผู้ใช้กด No ที่หน้าต่าง UAC
        }
    }
}
