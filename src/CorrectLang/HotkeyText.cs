using CorrectLang.Core;

namespace CorrectLang;

internal static class HotkeyText
{
    public static string Format(Hotkey hotkey)
    {
        if (!hotkey.IsValid) return L.T("ไม่ได้ตั้ง", "Not set");
        var key = (Keys)hotkey.Key switch
        {
            Keys.Back => "Backspace",
            Keys.CapsLock => "Caps Lock",
            var k => k.ToString(),
        };
        return (hotkey.Ctrl ? "Ctrl + " : "") + (hotkey.Alt ? "Alt + " : "") + (hotkey.Shift ? "Shift + " : "") + key;
    }
}
