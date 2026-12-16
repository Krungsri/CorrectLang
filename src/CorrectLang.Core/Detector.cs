namespace CorrectLang.Core;

/// <summary>ตัดสินว่าคำบนจอถูกพิมพ์ผิดภาษาหรือไม่ โดยเอนไปทางไม่แปลงเมื่อไม่แน่ใจ</summary>
public sealed class Detector(WordList english, WordList thai, LearnedWords learned)
{
    /// <summary>จำนวนตัวอักษรขั้นต่ำก่อนแปลงระหว่างพิมพ์</summary>
    public const int MinTypingLength = 4;

    private const string Punctuation = " \"'`()[]{}<>.,:;!?-_/\\|+=*&^%$#@~";

    /// <param name="onScreen">ข้อความที่เห็นบนจอ (ไม่รวมเว้นวรรคท้าย)</param>
    /// <param name="other">ข้อความจากปุ่มชุดเดียวกันในอีกภาษา</param>
    /// <param name="screenIsThai">ภาษาของข้อความบนจอ</param>
    /// <param name="finished">true เมื่อจบคำแล้ว (กด Space หรือ Enter)</param>
    public bool ShouldConvert(string onScreen, string other, bool screenIsThai, bool finished)
    {
        // ตัวเลขล้วน เช่น 555 หรือ 10.30 ไม่แปลง ส่วนตัวเลขปนตัวอักษรอาจเป็นคำไทย (8iy[ = ครับ)
        if (onScreen.Length < 2 || onScreen.All(c => char.IsAsciiDigit(c) || ".,:-/+%".Contains(c))) return false;
        // คำยกเว้น: ทั้งคำ หรือระหว่างพิมพ์ที่ยังอาจกลายเป็นคำยกเว้น
        if (learned.IsExcluded(onScreen) || learned.IsExcluded(other)) return false;
        if (!finished && (learned.HasExcludedPrefix(onScreen) || learned.HasExcludedPrefix(other))) return false;
        if (learned.Contains(onScreen)) return false;
        if (learned.Contains(other)) return finished || onScreen.Length >= MinTypingLength;
        if (!finished && (onScreen.Length < MinTypingLength || learned.HasPrefix(onScreen))) return false;

        return screenIsThai
            ? !IsThai(onScreen, finished) && IsEnglish(other, finished)
            : !IsEnglish(onScreen, finished) && IsThai(other, finished);
    }

    private bool IsEnglish(string text, bool finished)
    {
        // ตัดเฉพาะวรรคตอนที่ติดคำอังกฤษได้จริง ตัวอย่าง it[[ คือคำว่า ระบบ ไม่ใช่ it
        var core = text.TrimStart('(', '"', '\'').TrimEnd('.', ',', '!', '?', ':', ';', ')', '"', '\'');
        if (core.Length < 2 || !core.All(c => char.IsAsciiLetter(c) || c == '\'')) return false;

        core = core.ToLowerInvariant();
        return finished ? english.Contains(core) : english.HasPrefix(core);
    }

    /// <summary>
    /// ภาษาไทยไม่เว้นวรรค จึงตรวจว่าตัดเป็นคำในพจนานุกรมต่อกันได้ตลอดข้อความหรือไม่
    /// ถ้ายังพิมพ์ไม่จบ ท่อนสุดท้ายเป็นแค่ต้นคำได้
    /// </summary>
    private bool IsThai(string text, bool finished)
    {
        var core = text.Trim(Punctuation.ToCharArray());
        if (core.EndsWith('ๆ')) core = core[..^1];
        if (core.Length < 2 || !ThaiSpelling.IsPossible(core)) return false;

        var reachable = new bool[core.Length + 1];
        reachable[0] = true;
        for (var start = 0; start < core.Length; start++)
        {
            if (!reachable[start]) continue;
            for (var end = start + 1; end <= core.Length; end++)
            {
                var part = core[start..end];
                if (!thai.HasPrefix(part)) break;
                if (part.Length >= 2 && thai.Contains(part)) reachable[end] = true;
            }
            if (!finished && thai.HasPrefix(core[start..])) return true;
        }
        return reachable[core.Length];
    }
}
