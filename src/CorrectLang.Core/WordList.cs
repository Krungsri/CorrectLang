namespace CorrectLang.Core;

/// <summary>รายการคำที่ค้นได้ทั้งคำเต็มและต้นคำ (เรียงแบบ ordinal แล้วค้นแบบ binary search)</summary>
public sealed class WordList
{
    private readonly string[] _words;

    public WordList(IEnumerable<string> words)
    {
        _words = words.Distinct(StringComparer.Ordinal).ToArray();
        Array.Sort(_words, StringComparer.Ordinal);
    }

    public bool Contains(string word) => Array.BinarySearch(_words, word, StringComparer.Ordinal) >= 0;

    public bool HasPrefix(string prefix)
    {
        var index = Array.BinarySearch(_words, prefix, StringComparer.Ordinal);
        if (index >= 0) return true;
        index = ~index;
        return index < _words.Length && _words[index].StartsWith(prefix, StringComparison.Ordinal);
    }

    private static IEnumerable<string> ReadResource(string name)
    {
        using var stream = typeof(WordList).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"ไม่พบพจนานุกรม {name}");
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line) yield return line.Trim();
    }

    public static WordList English() => new(
        ReadResource("en.txt")
            .SkipWhile(line => line != "---").Skip(1) // หัวไฟล์คือข้อความลิขสิทธิ์
            .Where(word => word.Length > 0)
            .Select(word => word.ToLowerInvariant()));

    public static WordList Thai() => new(
        ReadResource("th.txt").Where(word => word.Length >= 2 && !word.Contains(' ') && !word.Contains('.')));
}
