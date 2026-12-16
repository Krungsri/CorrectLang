using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace CorrectLang;

/// <summary>ที่ปลายทางของการติดตั้ง แยกออกมาเพื่อให้ทดสอบกับโฟลเดอร์และ registry ชั่วคราวได้</summary>
/// <param name="UninstallKey">คีย์ใต้ HKCU ที่ทำให้แอปขึ้นในหน้า "แอปที่ติดตั้ง" ของ Windows</param>
internal sealed record InstallTarget(string Folder, string Shortcut, string UninstallKey, string RunKey, bool AllUsers = false)
{
    /// <summary>รายการถอนการติดตั้งของทุกคนอยู่ใน HKLM ส่วน Run key เป็นของผู้ใช้แต่ละคนเสมอ</summary>
    public RegistryKey Hive => AllUsers ? Registry.LocalMachine : Registry.CurrentUser;

    public string Exe => Path.Combine(Folder, "CorrectLang.exe");

    /// <summary>ติดตั้งเฉพาะผู้ใช้คนนี้ ไม่ต้องใช้สิทธิ์ Administrator</summary>
    public static InstallTarget CurrentUser { get; } = new(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "CorrectLang"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "CorrectLang.lnk"),
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CorrectLang",
        @"Software\Microsoft\Windows\CurrentVersion\Run");

    /// <summary>ติดตั้งใน Program Files ซึ่งผู้ใช้ทั่วไปแก้ไฟล์ไม่ได้ ต้องใช้สิทธิ์ Administrator</summary>
    public static InstallTarget Machine { get; } = CurrentUser with
    {
        Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "CorrectLang"),
        Shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "CorrectLang.lnk"),
        AllUsers = true,
    };
}

/// <summary>คัดลอกไฟล์ สร้างทางลัด และลงทะเบียนถอนการติดตั้ง</summary>
internal static class Installer
{
    private const string Name = "CorrectLang";

    public static void Install(InstallTarget target, string sourceExe, bool startWithWindows)
    {
        Directory.CreateDirectory(target.Folder);
        if (!string.Equals(Path.GetFullPath(sourceExe), target.Exe, StringComparison.OrdinalIgnoreCase))
            File.Copy(sourceExe, target.Exe, overwrite: true);

        CreateShortcut(target.Shortcut, target.Exe);

        using (var key = target.Hive.CreateSubKey(target.UninstallKey))
        {
            key.SetValue("DisplayName", Name);
            key.SetValue("DisplayVersion", Assembly.GetExecutingAssembly().GetName().Version!.ToString(3));
            key.SetValue("Publisher", Name);
            key.SetValue("DisplayIcon", target.Exe);
            key.SetValue("InstallLocation", target.Folder);
            key.SetValue("UninstallString", $"\"{target.Exe}\" --uninstall");
            key.SetValue("EstimatedSize", (int)(new FileInfo(target.Exe).Length / 1024), RegistryValueKind.DWord);
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }

        // การเริ่มพร้อม Windows ต้องชี้ไปที่ไฟล์ที่ติดตั้ง ไม่ใช่ไฟล์เดิม
        using var run = Registry.CurrentUser.CreateSubKey(target.RunKey);
        if (startWithWindows || run.GetValue(Name) is not null) run.SetValue(Name, $"\"{target.Exe}\"");
    }

    /// <summary>ลบทุกอย่างยกเว้นไฟล์ exe ซึ่งลบตัวเองขณะรันไม่ได้</summary>
    public static void Unregister(InstallTarget target)
    {
        File.Delete(target.Shortcut);
        target.Hive.DeleteSubKey(target.UninstallKey, throwOnMissingSubKey: false);
        using var run = Registry.CurrentUser.OpenSubKey(target.RunKey, writable: true);
        // ลบเฉพาะรายการที่ชี้มาที่ชุดติดตั้งนี้
        if (run?.GetValue(Name) as string == $"\"{target.Exe}\"") run.DeleteValue(Name);
    }

    private static void CreateShortcut(string shortcut, string exe)
    {
        var type = Type.GetTypeFromProgID("WScript.Shell")!;
        var shell = Activator.CreateInstance(type)!;
        var link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, [shortcut])!;
        void Set(string property, string value) =>
            link.GetType().InvokeMember(property, BindingFlags.SetProperty, null, link, [value]);
        Set("TargetPath", exe);
        Set("WorkingDirectory", Path.GetDirectoryName(exe)!);
        link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
    }
}
