namespace CorrectLang;

/// <summary>ไอคอนของแอป สร้างจาก design/icons.ps1</summary>
internal static class AppIcons
{
    public static Icon Window { get; } = Load("app.ico", SystemInformation.IconSize);
    public static Icon Tray { get; } = Load("app.ico", SystemInformation.SmallIconSize);
    public static Icon TrayDisabled { get; } = Load("disabled.ico", SystemInformation.SmallIconSize);

    private static Icon Load(string name, Size size)
    {
        using var stream = typeof(AppIcons).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"ไม่พบไอคอน {name}");
        return new Icon(stream, size);
    }
}
