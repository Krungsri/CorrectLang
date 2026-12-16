using System.Diagnostics;
using System.IO;
using CorrectLang.Core;
using static CorrectLang.L;

namespace CorrectLang;

/// <summary>หน้าต่างถามตอบของการติดตั้งและถอนการติดตั้ง</summary>
internal static class SetupDialogs
{
    private const string Title = "CorrectLang";

    /// <summary>ใช้ตอนเปิดตัวเองใหม่ด้วยสิทธิ์ Administrator เพื่อติดตั้งให้ทุกคน</summary>
    public const string AllUsersArgument = "--all-users";

    public static void Install(AppSettings settings, bool allUsers)
    {
        if (!allUsers)
        {
            var choice = MessageBox.Show(
                T($"ติดตั้ง CorrectLang ให้ผู้ใช้ทุกคนในเครื่องไหม\n\nYes = ทุกคน ใน {InstallTarget.Machine.Folder} (ต้องใช้สิทธิ์ผู้ดูแล)\nNo = เฉพาะฉัน",
                    $"Install CorrectLang for everyone on this computer?\n\nYes = everyone, in {InstallTarget.Machine.Folder} (needs administrator)\nNo = just me"),
                Title, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (choice == DialogResult.Cancel) return;
            allUsers = choice == DialogResult.Yes;
        }
        if (allUsers && !Startup.IsElevated)
        {
            Startup.RestartElevated(AllUsersArgument);
            return;
        }
        var target = allUsers ? InstallTarget.Machine : InstallTarget.CurrentUser;
        if (!WaitUntilClosed()) return;

        try
        {
            // แบบ Administrator ใช้ Scheduled Task จึงไม่สร้าง Run key ซ้ำ
            Installer.Install(target, Environment.ProcessPath!, settings.StartWithWindows && !settings.RunAsAdmin);
            if (allUsers) RemoveCurrentUserCopy();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Tell(T("ติดตั้งไม่สำเร็จ", "Installation failed.") + "\n" + error.Message);
            return;
        }

        var note = settings.StartWithWindows && settings.RunAsAdmin
            ? T("\n\nให้ปิดแล้วเปิด \"เริ่มพร้อม Windows\" ในหน้าตั้งค่าอีกครั้ง", "\n\nTurn \"Start with Windows\" off and on again in Settings.")
            : "";
        Tell(T("ติดตั้งเสร็จแล้ว เปิดได้จาก Start Menu", "Installed. You can open it from the Start menu.") + note);
        // ตัวติดตั้งที่ยกสิทธิ์แล้วให้ Explorer เปิดแอป เพื่อไม่ให้แอปรันแบบ Administrator โดยไม่ตั้งใจ
        if (Startup.IsElevated) Process.Start("explorer.exe", $"\"{target.Exe}\"");
        else Process.Start(new ProcessStartInfo(target.Exe, "--settings") { UseShellExecute = true });
    }

    // ไม่ให้มีสองชุดในเครื่อง: ลบชุดที่เคยติดตั้งเฉพาะผู้ใช้
    private static void RemoveCurrentUserCopy()
    {
        var old = InstallTarget.CurrentUser;
        if (!File.Exists(old.Exe)) return;
        File.Delete(old.Shortcut);
        Microsoft.Win32.Registry.CurrentUser.DeleteSubKey(old.UninstallKey, throwOnMissingSubKey: false);
        File.Delete(old.Exe);
        if (!Directory.EnumerateFileSystemEntries(old.Folder).Any()) Directory.Delete(old.Folder);
    }

    public static void Uninstall(string dataFolder, AppSettings settings)
    {
        var machine = InstallTarget.Machine;
        var target = string.Equals(Environment.ProcessPath, machine.Exe, StringComparison.OrdinalIgnoreCase) ? machine : InstallTarget.CurrentUser;
        if (target.AllUsers && !Startup.IsElevated)
        {
            Startup.RestartElevated("--uninstall");
            return;
        }
        if (!Ask(T("ถอนการติดตั้ง CorrectLang ใช่ไหม", "Uninstall CorrectLang?"))) return;
        if (!WaitUntilClosed()) return;

        if (settings.StartWithWindows && settings.RunAsAdmin && !Startup.Apply(false, false))
            Tell(T("ลบงานเริ่มพร้อม Windows ไม่สำเร็จ ลบได้ใน Task Scheduler ชื่อ CorrectLang",
                "Could not remove the startup task. Delete \"CorrectLang\" in Task Scheduler."));
        Installer.Unregister(target);

        if (Directory.Exists(dataFolder) && Ask(T("ลบคำที่จำไว้และค่าตั้งด้วยไหม", "Also delete learned words and settings?"), defaultNo: true))
            Directory.Delete(dataFolder, recursive: true);

        Tell(T("ถอนการติดตั้งแล้ว", "CorrectLang has been uninstalled."));
        DeleteAfterExit(target);
    }

    // ลบ exe ของตัวเองหลังปิดแล้ว: rmdir ไม่มี /s จึงลบโฟลเดอร์เฉพาะเมื่อว่าง
    private static void DeleteAfterExit(InstallTarget target)
    {
        if (!string.Equals(Environment.ProcessPath, target.Exe, StringComparison.OrdinalIgnoreCase)) return;
        Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping -n 4 127.0.0.1 >nul & del \"{target.Exe}\" & rmdir \"{target.Folder}\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = Environment.SystemDirectory,
        });
    }

    private static bool WaitUntilClosed()
    {
        while (IsRunning())
        {
            var retry = MessageBox.Show(
                T("CorrectLang กำลังทำงานอยู่ กด \"ออก\" จากไอคอนที่ถาดระบบ แล้วกด Retry",
                    "CorrectLang is running. Choose Exit from its tray icon, then press Retry."),
                Title, MessageBoxButtons.RetryCancel, MessageBoxIcon.Information);
            if (retry != DialogResult.Retry) return false;
        }
        return true;
    }

    private static bool IsRunning()
    {
        try
        {
            if (!Mutex.TryOpenExisting(@"Local\CorrectLang", out var mutex)) return false;
            mutex.Dispose();
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return true; // ตัวที่รันอยู่ใช้สิทธิ์ Administrator
        }
    }

    private static bool Ask(string text, bool defaultNo = false) =>
        MessageBox.Show(text, Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            defaultNo ? MessageBoxDefaultButton.Button2 : MessageBoxDefaultButton.Button1) == DialogResult.Yes;

    private static void Tell(string text) => MessageBox.Show(text, Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
}
