namespace CorrectLang.Core;

/// <summary>ดูจากช่องที่ focus อยู่ว่าเป็นเทอร์มินัลที่ฝังในโปรแกรมอื่นหรือไม่</summary>
public static class TerminalFocus
{
    public static bool Matches(string process, string? className, string? name) =>
        // xterm.js ใช้ใน VS Code, Cursor และเทอร์มินัลบนเว็บ
        className?.Contains("xterm", StringComparison.OrdinalIgnoreCase) == true
        || process is "Code" or "Code - Insiders" or "Cursor" or "VSCodium"
            && name?.StartsWith("Terminal ", StringComparison.Ordinal) == true
            && name.Length > 9 && char.IsAsciiDigit(name[9]);
}
