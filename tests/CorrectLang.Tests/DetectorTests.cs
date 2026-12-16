using CorrectLang.Core;
using Xunit.Abstractions;

namespace CorrectLang.Tests;

public class DetectorTests(ITestOutputHelper output)
{
    private static readonly WordList En = WordList.English();
    private static readonly WordList Th = WordList.Thai();
    private static Detector New(LearnedWords? learned = null) => new(En, Th, learned ?? new LearnedWords());

    private static bool Convert(Detector detector, string onScreen, bool finished) =>
        detector.ShouldConvert(onScreen, LayoutConverter.Toggle(onScreen), LayoutConverter.LooksThai(onScreen), finished);

    [Theory]
    [InlineData("ฉสฟีกำ")]   // Claude
    [InlineData("้ำสสน")]    // hello
    [InlineData("l;ylfu")]   // สวัสดี
    [InlineData("8iy[")]     // ครับ
    [InlineData("it[[")]     // ระบบ
    [InlineData("-v[86I")]   // ขอบคุณ
    public void ConvertsWrongLayout(string onScreen) => Assert.True(Convert(New(), onScreen, finished: true));

    [Theory]
    [InlineData("hello")]
    [InlineData("Claude")]
    [InlineData("hello,")]
    [InlineData("สวัสดี")]
    [InlineData("ขอบคุณครับ")]
    [InlineData("v2")]
    [InlineData("555")]
    [InlineData("10.30")]
    [InlineData("2026")]
    [InlineData("x64")]
    [InlineData("utf8")]
    [InlineData("D:\\CorrectLang")]
    [InlineData("user@example.com")]
    [InlineData("getUserName()")]
    public void LeavesCorrectTextAlone(string onScreen) => Assert.False(Convert(New(), onScreen, finished: true));

    [Theory]
    [InlineData("ฉสฟี")]
    [InlineData("l;yl")]
    public void ConvertsWhileTyping(string onScreen) => Assert.True(Convert(New(), onScreen, finished: false));

    [Fact]
    public void LearnedWordStopsConversion()
    {
        var learned = new LearnedWords();
        learned.Learn("้ำสสน", "hello");
        Assert.False(Convert(New(learned), "้ำสสน", finished: true));
    }

    [Fact]
    public void LearnedWordForcesConversion()
    {
        var learned = new LearnedWords();
        Assert.False(Convert(New(learned), LayoutConverter.Toggle("zxqv"), finished: true));
        learned.Learn("zxqv", LayoutConverter.Toggle("zxqv"));
        Assert.True(Convert(New(learned), LayoutConverter.Toggle("zxqv"), finished: true));
    }

    [Fact]
    public void UndoRestoresWhatWasThereBefore()
    {
        var learned = new LearnedWords();
        learned.Learn("hello", "้ำสสน");
        var entry = learned.Learn("้ำสสน", "hello")!;
        learned.Undo(entry);
        Assert.Equal(["hello"], learned.All);
    }

    [Fact]
    public void ExcludedWordIsNeitherLearnedNorConverted()
    {
        var learned = new LearnedWords();
        learned.Exclude(learned.Learn("ฉสฟีกำ", "Claude")!);

        Assert.Empty(learned.All);
        Assert.Null(learned.Learn("ฉสฟีกำ", "Claude"));
        Assert.Null(learned.Learn("Claude", "ฉสฟีกำ"));
        Assert.False(Convert(New(learned), "ฉสฟีกำ", finished: true));
        Assert.False(Convert(New(learned), "ฉสฟี", finished: false));
        learned.RemoveExcluded(["ฉสฟีกำ"]);
        Assert.True(Convert(New(learned), "ฉสฟีกำ", finished: true));
    }

    [Fact]
    public void LearningTheSameWordAgainIsNotNews()
    {
        var learned = new LearnedWords();
        Assert.NotNull(learned.Learn("zxqv", "ผปๆอ"));
        Assert.Null(learned.Learn("zxqv", "ผปๆอ"));
    }

    [Fact]
    public void ExcludedWordsSurviveReload()
    {
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        new LearnedWords(Path.Combine(folder, "words.json")).AddExcluded(["Claude"]);
        Assert.True(new LearnedWords(Path.Combine(folder, "words.json")).IsExcluded("claude"));
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void BackupCanBeRestoredElsewhere()
    {
        var file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        var from = new LearnedWords();
        from.Add(["สวัสดี"]);
        from.AddExcluded(["Claude"]);
        from.Export(file);

        var to = new LearnedWords();
        Assert.True(to.Import(file));
        Assert.Equal(["สวัสดี"], to.All);
        Assert.Equal(["Claude"], to.Excluded);

        File.WriteAllText(file, "[1,2]");
        Assert.False(to.Import(file));
        File.WriteAllText(file, "{}");
        Assert.False(to.Import(file));
        File.Delete(file);
    }

    [Theory]
    [InlineData("Code", "xterm-helper-textarea", "", true)]
    [InlineData("msedge", "xterm-helper-textarea", "Terminal input", true)]
    [InlineData("Code", "", "Terminal 1, pwsh", true)]
    [InlineData("Code", "inputarea", "Terminal.cs, Editor Group 1", false)]
    [InlineData("notepad", "Edit", "Terminal 1", false)]
    public void RecognisesEmbeddedTerminals(string process, string className, string name, bool expected) =>
        Assert.Equal(expected, TerminalFocus.Matches(process, className, name));

    [Fact]
    public void LearnedWordsSurviveReload()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "words.json");
        new LearnedWords(path).Learn("สวัสดี", "l;ylfu");
        Assert.True(new LearnedWords(path).Contains("สวัสดี"));
        Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
    }

    /// <summary>จำลองการพิมพ์ถูกภาษาทีละตัวกับทุกคำในพจนานุกรม แล้ววัดว่าถูกแปลงผิดกี่คำ</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FalsePositiveRate(bool thai)
    {
        var detector = New();
        var resource = typeof(WordList).Assembly.GetManifestResourceStream(thai ? "th.txt" : "en.txt")!;
        var words = new StreamReader(resource).ReadToEnd().Split('\n', StringSplitOptions.TrimEntries)
            .SkipWhile(w => !thai && w != "---")
            .Where(w => w.Length >= 2 && (thai ? ThaiSpelling.IsPossible(w) : w.All(char.IsAsciiLetter)))
            .ToArray();
        var wrong = words.Where(word =>
            Enumerable.Range(2, word.Length - 2).Any(n => Convert(detector, word[..n], finished: false))
            || Convert(detector, word, finished: true)).ToArray();

        output.WriteLine($"{wrong.Length}/{words.Length}: {string.Join(" ", wrong.Take(40))}");
        Assert.True(wrong.Length <= words.Length / 500, $"{wrong.Length}/{words.Length}: {string.Join(" ", wrong.Take(40))}");
    }

    /// <summary>จำลองการพิมพ์ผิดภาษา แล้ววัดว่าจับได้กี่คำ</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CatchRate(bool intendedThai)
    {
        var detector = New();
        string[] words = intendedThai
            ? ["สวัสดี", "ขอบคุณ", "ครับ", "ค่ะ", "ประชุม", "เอกสาร", "โรงเรียน", "มหาวิทยาลัย", "นักศึกษา", "วันนี้", "พรุ่งนี้", "ทำงาน", "อาจารย์", "รายงาน", "ส่งงาน", "เรียบร้อย", "ข้อมูล", "ระบบ", "ต้องการ", "สามารถ"]
            : ["Claude", "hello", "thank", "please", "meeting", "report", "email", "google", "school", "student", "project", "update", "server", "system", "download", "password", "database", "python", "window", "message"];
        var missed = words.Where(w => !Convert(detector, LayoutConverter.Toggle(w), finished: true)).ToArray();

        output.WriteLine($"missed {missed.Length}/{words.Length}: {string.Join(" ", missed)}");
        Assert.True(missed.Length <= words.Length / 10, string.Join(" ", missed));
    }
}
