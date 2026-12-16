using System.Text.Json;

namespace CorrectLang.Core;

public sealed record AppSettings
{
    public bool AutoConvert { get; set; } = true;
    public bool ConvertWhileTyping { get; set; } = true;
    /// <summary>แปลงในเทอร์มินัลทุกแบบด้วย เช่นตอนคุยกับ AI agent</summary>
    public bool ConvertInTerminal { get; set; }
    public bool LearnNewWords { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;
    public bool NotifyAutoFix { get; set; }
    public bool NotifyManualFix { get; set; }
    public bool NotifyNewWord { get; set; } = true;
    public Hotkey TypedHotkey { get; set; } = Hotkey.DefaultTyped;
    public Hotkey SelectionHotkey { get; set; } = Hotkey.DefaultSelection;
    /// <summary>ปุ่มลัดเปิด/ปิดการทำงาน ค่าเริ่มต้นคือไม่ตั้ง</summary>
    public Hotkey ToggleHotkey { get; set; }
    public string Language { get; set; } = "th";
    public bool StartWithWindows { get; set; }
    public bool RunAsAdmin { get; set; }

    public List<string> ExcludedProcesses { get; set; } =
    [
        "WindowsTerminal", "OpenConsole", "conhost", "cmd", "powershell", "pwsh", "mintty", "putty",
        "wezterm-gui", "alacritty", "mstsc", "msrdc", "vmconnect", "TeamViewer", "AnyDesk",
        "KeePass", "KeePassXC", "1Password", "Bitwarden",
    ];

    private static readonly string[] TerminalProcesses =
        ["WindowsTerminal", "OpenConsole", "conhost", "cmd", "powershell", "pwsh", "mintty", "putty", "wezterm-gui", "alacritty"];

    /// <summary>โปรแกรมนี้ห้ามแปลงอัตโนมัติหรือไม่ เมื่อเปิด <see cref="ConvertInTerminal"/> จะไม่นับเทอร์มินัลในรายการยกเว้น</summary>
    public bool Excludes(string process) =>
        ExcludedProcesses.Contains(process, StringComparer.OrdinalIgnoreCase)
        && !(ConvertInTerminal && TerminalProcesses.Contains(process, StringComparer.OrdinalIgnoreCase));

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static AppSettings Load(string path)
    {
        if (!File.Exists(path)) return new AppSettings();
        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Json) ?? new AppSettings();
            if (!settings.TypedHotkey.IsValid) settings.TypedHotkey = Hotkey.DefaultTyped;
            if (!settings.SelectionHotkey.IsValid) settings.SelectionHotkey = Hotkey.DefaultSelection;
            settings.ExcludedProcesses ??= new AppSettings().ExcludedProcesses;
            return settings;
        }
        catch (JsonException)
        {
            File.Copy(path, path + ".bad", overwrite: true);
            return new AppSettings();
        }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this, Json));
        File.Move(path + ".tmp", path, overwrite: true);
    }
}
