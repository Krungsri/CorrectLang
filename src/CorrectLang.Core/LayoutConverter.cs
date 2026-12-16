namespace CorrectLang.Core;

/// <summary>แปลงระหว่างแป้น US QWERTY กับแป้นไทยเกษมณี (ตำแหน่งปุ่มเดียวกัน)</summary>
public static class LayoutConverter
{
    // ทั้งสี่ชุดเรียงตามตำแหน่งปุ่มเดียวกัน
    private const string EnNormal = "`1234567890-=qwertyuiop[]\\asdfghjkl;'zxcvbnm,./";
    private const string EnShift = "~!@#$%^&*()_+QWERTYUIOP{}|ASDFGHJKL:\"ZXCVBNM<>?";
    private const string ThNormal = "_ๅ/-ภถุึคตจขชๆไำพะัีรนยบลฃฟหกดเ้่าสวงผปแอิืทมใฝ";
    private const string ThShift = "%+๑๒๓๔ู฿๕๖๗๘๙๐\"ฎฑธํ๊ณฯญฐ,ฅฤฆฏโฌ็๋ษศซ.()ฉฮฺ์?ฒฬฦ";

    private static readonly Dictionary<char, char> EnToTh = BuildMap(EnNormal + EnShift, ThNormal + ThShift);
    private static readonly Dictionary<char, char> ThToEn = BuildMap(ThNormal + ThShift, EnNormal + EnShift);

    private static Dictionary<char, char> BuildMap(string from, string to)
    {
        var map = new Dictionary<char, char>();
        for (var i = 0; i < from.Length; i++) map[from[i]] = to[i];
        return map;
    }

    /// <summary>ตัวอักษรที่ได้จากการกดปุ่มหนึ่งปุ่ม โดยระบุปุ่มด้วยตัวอักษร US แบบไม่กด Shift</summary>
    public static char CharFor(char usKey, bool shift, bool capsLock, bool thai)
    {
        var index = EnNormal.IndexOf(usKey);
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(usKey), usKey, "ไม่ใช่ปุ่มตัวอักษร");

        // Caps Lock บนแป้นอังกฤษมีผลเฉพาะตัวอักษร บนแป้นไทยมีผลทุกปุ่ม
        var upper = shift ^ (capsLock && (thai || usKey is >= 'a' and <= 'z'));
        if (thai) return upper ? ThShift[index] : ThNormal[index];
        return upper ? EnShift[index] : EnNormal[index];
    }

    /// <summary>ข้อความนี้ควรถือว่าพิมพ์ด้วยแป้นไทยหรือไม่ ตัดสินจากตัวอักษรส่วนใหญ่</summary>
    public static bool LooksThai(string text)
    {
        var thai = 0;
        var latin = 0;
        foreach (var c in text)
        {
            if (c is >= '฀' and <= '๿') thai++;
            else if (char.IsAsciiLetter(c)) latin++;
        }
        return thai > latin;
    }

    /// <summary>สลับภาษาของข้อความทั้งก้อน ตัวอักษรที่ไม่อยู่บนแป้นคงไว้ตามเดิม</summary>
    public static string Toggle(string text)
    {
        var map = LooksThai(text) ? ThToEn : EnToTh;
        return string.Create(text.Length, (text, map), static (span, state) =>
        {
            for (var i = 0; i < span.Length; i++)
                span[i] = state.map.GetValueOrDefault(state.text[i], state.text[i]);
        });
    }
}
