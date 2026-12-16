using CorrectLang.Core;

namespace CorrectLang.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private string SettingsFile => Path.Combine(_folder, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void DefaultsMatchTheRequestedScreen()
    {
        var s = AppSettings.Load(SettingsFile);
        Assert.True(s.LearnNewWords && s.ShowNotifications && s.NotifyNewWord);
        Assert.False(s.NotifyAutoFix || s.NotifyManualFix || s.ConvertInTerminal);
        Assert.Equal(Hotkey.DefaultTyped, s.TypedHotkey);
        Assert.Equal(Hotkey.DefaultSelection, s.SelectionHotkey);
    }

    [Fact]
    public void TerminalOptionLiftsOnlyTerminalExclusions()
    {
        var s = new AppSettings();
        Assert.True(s.Excludes("windowsterminal") && s.Excludes("cmd") && s.Excludes("KeePass"));
        s.ConvertInTerminal = true;
        Assert.False(s.Excludes("windowsterminal") || s.Excludes("cmd"));
        Assert.True(s.Excludes("KeePass") && s.Excludes("mstsc"));
    }

    [Fact]
    public void SurvivesReload()
    {
        new AppSettings { Language = "en", TypedHotkey = new Hotkey(0x20, true, false, true), ExcludedProcesses = ["notepad"] }.Save(SettingsFile);
        var s = AppSettings.Load(SettingsFile);
        Assert.Equal("en", s.Language);
        Assert.Equal(new Hotkey(0x20, true, false, true), s.TypedHotkey);
        Assert.Equal(["notepad"], s.ExcludedProcesses);
    }

    [Fact]
    public void BrokenFileFallsBackToDefaultsAndKeepsACopy()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(SettingsFile, "{ nope");
        Assert.Equal("th", AppSettings.Load(SettingsFile).Language);
        Assert.True(File.Exists(SettingsFile + ".bad"));
    }

    [Theory]
    [InlineData(0x08, false, false, true, true)]   // Shift+Backspace
    [InlineData(0x4B, true, true, false, true)]    // Ctrl+Alt+K
    [InlineData(0x78, false, false, false, true)]  // F9
    [InlineData(0x41, false, false, true, false)]  // Shift+A คือการพิมพ์ปกติ
    [InlineData(0x20, false, false, true, false)]  // Shift+Space
    [InlineData(0x08, false, false, false, false)] // Backspace
    [InlineData(0x10, true, false, true, false)]   // modifier ล้วน
    public void HotkeyValidity(int key, bool ctrl, bool alt, bool shift, bool valid) =>
        Assert.Equal(valid, new Hotkey(key, ctrl, alt, shift).IsValid);
}
