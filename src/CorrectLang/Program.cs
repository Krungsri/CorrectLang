using System.IO;
using CorrectLang.Core;

namespace CorrectLang;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CorrectLang");
        var settings = AppSettings.Load(Path.Combine(folder, "settings.json"));

        // ไฟล์เดียวกันเป็นทั้งแอปและตัวติดตั้ง ดูจากชื่อไฟล์ เช่น CorrectLang-Setup.exe
        var setup = Path.GetFileNameWithoutExtension(Environment.ProcessPath)!.Contains("Setup", StringComparison.OrdinalIgnoreCase);
        if (setup || args.Contains("--uninstall"))
        {
            ApplicationConfiguration.Initialize();
            L.English = settings.Language == "en";
            if (setup) SetupDialogs.Install(settings, args.Contains(SetupDialogs.AllUsersArgument));
            else SetupDialogs.Uninstall(folder, settings);
            return;
        }

        if (settings.RunAsAdmin && !Startup.IsElevated && Startup.RestartElevated()) return;

        using var mutex = new Mutex(false, @"Local\CorrectLang");
        try
        {
            // รอเผื่อตัวเก่ากำลังปิดเพื่อเปิดใหม่ด้วยสิทธิ์อื่น
            if (!mutex.WaitOne(TimeSpan.FromSeconds(3))) return;
        }
        catch (AbandonedMutexException)
        {
            // ตัวก่อนหน้าปิดไม่เรียบร้อย ถือว่าได้ mutex แล้ว
        }

        ApplicationConfiguration.Initialize();
        L.English = settings.Language == "en";
        using var app = new TrayApp(folder, settings);
        if (args.Contains("--settings")) app.ShowSettings();
        Application.Run();
    }
}
