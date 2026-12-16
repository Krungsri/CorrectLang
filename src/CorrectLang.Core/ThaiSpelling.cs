namespace CorrectLang.Core;

/// <summary>กฎลำดับอักขระไทย: สระและวรรณยุกต์ต้องอยู่ในตำแหน่งที่เขียนได้จริง</summary>
public static class ThaiSpelling
{
    private static bool IsConsonant(char c) => c is >= 'ก' and <= 'ฮ';
    private static bool IsUpperOrLowerVowel(char c) => c is 'ั' or >= 'ิ' and <= 'ฺ';
    private static bool IsTone(char c) => c is >= '่' and <= '๋';
    private static bool IsLeadingVowel(char c) => c is >= 'เ' and <= 'ไ';

    public static bool IsPossible(string text)
    {
        var previous = '\0';
        foreach (var c in text)
        {
            if (c is not (>= 'ก' and <= '๎')) return false; // มีตัวที่ไม่ใช่อักษรไทย
            if (IsLeadingVowel(previous) && !IsConsonant(c)) return false;
            if (!CanAttach(previous, c)) return false;
            if (c is 'ะ' or 'า' && !(IsConsonant(previous) || IsTone(previous) || c == 'ะ' && previous == 'า'))
                return false;
            previous = c;
        }
        return true;
    }

    /// <summary>สระบน สระล่าง วรรณยุกต์ และสระอำ ต้องเกาะตัวข้างหน้าที่เหมาะสม ตัวอื่นตามอะไรก็ได้</summary>
    private static bool CanAttach(char previous, char c) => c switch
    {
        '็' or 'ํ' => IsConsonant(previous),
        _ when IsUpperOrLowerVowel(c) => IsConsonant(previous),
        _ when IsTone(c) => IsConsonant(previous) || IsUpperOrLowerVowel(previous),
        '์' => IsConsonant(previous) || previous is 'ิ' or 'ุ',
        'ำ' => IsConsonant(previous) || IsTone(previous),
        _ => true,
    };

    /// <summary>ตัดตัวที่เกาะไม่ได้ออก เหมือนที่ช่องข้อความของ Windows ปฏิเสธตอนพิมพ์</summary>
    /// <param name="previous">ตัวอักษรก่อนข้อความ หรือ '\0' ถ้าไม่ทราบ</param>
    public static string Filter(string text, char previous)
    {
        var kept = new System.Text.StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (previous != '\0' && !CanAttach(previous, c)) continue;
            kept.Append(c);
            previous = c;
        }
        return kept.ToString();
    }
}
