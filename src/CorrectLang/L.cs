namespace CorrectLang;

/// <summary>ข้อความบนหน้าจอสองภาษา</summary>
internal static class L
{
    public static bool English { get; set; }

    public static string T(string thai, string english) => English ? english : thai;
}
