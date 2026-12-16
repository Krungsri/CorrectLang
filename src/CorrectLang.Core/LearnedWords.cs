using System.Text.Json;

namespace CorrectLang.Core;

/// <summary>การจำคำหนึ่งครั้ง เก็บไว้เพื่อให้ผู้ใช้สั่งเลิกจำหรือยกเว้นได้</summary>
/// <param name="Wanted">ข้อความที่ผู้ใช้ต้องการ</param>
/// <param name="Unwanted">ข้อความอีกภาษาของปุ่มชุดเดียวกัน</param>
/// <param name="ReplacedUnwanted">การจำครั้งนี้ลบ <paramref name="Unwanted"/> ออกจากคำที่จำไว้ด้วย</param>
public sealed record LearnedEntry(string Wanted, string Unwanted, bool ReplacedUnwanted);

/// <summary>
/// คำที่ผู้ใช้ยืนยันด้วยการกดสลับเอง: เห็นคำนี้บนจอไม่ต้องแปลง และพิมพ์ผิดภาษามาเป็นคำนี้ให้แปลง
/// และคำยกเว้นที่ไม่ให้จำหรือแปลงอัตโนมัติ สองรายการนี้เป็นข้อมูลเดียวเกี่ยวกับการพิมพ์ที่บันทึกลงดิสก์
/// </summary>
public sealed class LearnedWords
{
    private readonly WordSet _words;
    private readonly WordSet _excluded;

    /// <param name="path">ไฟล์คำที่จำไว้ คำยกเว้นเก็บในไฟล์ excluded-words.json ข้างกัน</param>
    public LearnedWords(string? path = null)
    {
        _words = new WordSet(path);
        _excluded = new WordSet(path is null ? null : Path.Combine(Path.GetDirectoryName(path)!, "excluded-words.json"));
    }

    public bool Contains(string word) => _words.Items.Contains(word);

    public bool HasPrefix(string prefix) => _words.HasPrefix(prefix);

    public bool IsExcluded(string word) => _excluded.Items.Contains(word);

    public bool HasExcludedPrefix(string prefix) => _excluded.HasPrefix(prefix);

    public IReadOnlyList<string> All => _words.Items.Order().ToList();

    public IReadOnlyList<string> Excluded => _excluded.Items.Order().ToList();

    public void Add(IEnumerable<string> words)
    {
        var added = Valid(words);
        _excluded.Change(set => set.ExceptWith(added));
        _words.Change(set => set.UnionWith(added));
    }

    public void Remove(IEnumerable<string> words) => _words.Change(set => set.ExceptWith(words));

    public void AddExcluded(IEnumerable<string> words)
    {
        var added = Valid(words);
        _words.Change(set => set.ExceptWith(added));
        _excluded.Change(set => set.UnionWith(added));
    }

    public void RemoveExcluded(IEnumerable<string> words) => _excluded.Change(set => set.ExceptWith(words));

    /// <summary>สำรองคำที่จำไว้และคำยกเว้นเป็นไฟล์เดียว</summary>
    public void Export(string path) => File.WriteAllText(path, JsonSerializer.Serialize(new Backup(All, Excluded), WordSet.Json));

    /// <summary>รวมคำจากไฟล์สำรองเข้ากับที่มีอยู่</summary>
    /// <returns>false เมื่อไฟล์ไม่ใช่ไฟล์สำรองของแอปนี้</returns>
    public bool Import(string path)
    {
        Backup? backup;
        try
        {
            backup = JsonSerializer.Deserialize<Backup>(File.ReadAllText(path), WordSet.Json);
        }
        catch (JsonException)
        {
            return false;
        }
        if (backup?.Words is null || backup.Excluded is null) return false;
        Add(backup.Words.OfType<string>());
        AddExcluded(backup.Excluded.OfType<string>());
        return true;
    }

    private sealed record Backup(IReadOnlyList<string>? Words, IReadOnlyList<string>? Excluded);

    /// <returns>รายละเอียดเมื่อมีคำใหม่ถูกเพิ่ม ไม่อย่างนั้น null</returns>
    public LearnedEntry? Learn(string wanted, string unwanted)
    {
        wanted = wanted.Trim();
        unwanted = unwanted.Trim();
        if (!IsValid(wanted) || IsExcluded(wanted) || IsExcluded(unwanted)) return null;

        var replaced = Contains(unwanted);
        var isNew = !Contains(wanted);
        _words.Change(set =>
        {
            set.Remove(unwanted);
            set.Add(wanted);
        });
        return isNew ? new LearnedEntry(wanted, unwanted, replaced) : null;
    }

    /// <summary>ย้อนการจำครั้งนั้น</summary>
    public void Undo(LearnedEntry entry) => _words.Change(set =>
    {
        set.Remove(entry.Wanted);
        if (entry.ReplacedUnwanted) set.Add(entry.Unwanted);
    });

    /// <summary>เลิกจำและไม่ให้จำหรือแปลงคำนี้อัตโนมัติอีก</summary>
    public void Exclude(LearnedEntry entry)
    {
        _words.Change(set => set.Remove(entry.Unwanted));
        AddExcluded([entry.Wanted]);
    }

    private static bool IsValid(string word) => word.Length is >= 2 and <= 40;

    private static List<string> Valid(IEnumerable<string> words) => words.Select(w => w.Trim()).Where(IsValid).ToList();

    /// <summary>ชุดคำที่บันทึกเป็นไฟล์ JSON เมื่อเปลี่ยน</summary>
    private sealed class WordSet
    {
        public static readonly JsonSerializerOptions Json = new()
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        private readonly string? _path;

        public HashSet<string> Items { get; } = new(StringComparer.OrdinalIgnoreCase);

        public WordSet(string? path)
        {
            _path = path;
            if (path is null || !File.Exists(path)) return;
            try
            {
                Items.UnionWith(JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? []);
            }
            catch (JsonException)
            {
                File.Copy(path, path + ".bad", overwrite: true); // เก็บไฟล์เสียไว้ก่อนเขียนทับ
            }
        }

        public bool HasPrefix(string prefix) => Items.Any(w => w.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

        public void Change(Action<HashSet<string>> edit)
        {
            var before = Items.ToArray();
            edit(Items);
            if (_path is null || Items.SetEquals(before)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path + ".tmp", JsonSerializer.Serialize(Items.Order(), Json));
            File.Move(_path + ".tmp", _path, overwrite: true);
        }
    }
}
