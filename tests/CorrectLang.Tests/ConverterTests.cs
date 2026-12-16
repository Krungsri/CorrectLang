using CorrectLang.Core;

namespace CorrectLang.Tests;

public class ConverterTests
{
    [Theory]
    [InlineData("ฉสฟีกำ", "Claude")]
    [InlineData("l;ylfu", "สวัสดี")]
    [InlineData("สวัสดี", "l;ylfu")]
    [InlineData("ฉสฟีกำ ฉนกำ", "Claude Code")]
    [InlineData("", "")]
    public void Toggle(string input, string expected) => Assert.Equal(expected, LayoutConverter.Toggle(input));

    [Fact]
    public void EveryKeyRoundTrips()
    {
        const string keys = "`1234567890-=qwertyuiop[]\\asdfghjkl;'zxcvbnm,./";
        var en = new HashSet<char>();
        var th = new HashSet<char>();
        foreach (var key in keys)
        foreach (var shift in new[] { false, true })
        {
            Assert.True(en.Add(LayoutConverter.CharFor(key, shift, false, false)));
            Assert.True(th.Add(LayoutConverter.CharFor(key, shift, false, true)));
        }
    }

    [Fact]
    public void CapsLockAffectsOnlyLettersInEnglish()
    {
        Assert.Equal('A', LayoutConverter.CharFor('a', false, true, false));
        Assert.Equal('1', LayoutConverter.CharFor('1', false, true, false));
        Assert.Equal('+', LayoutConverter.CharFor('1', false, true, true));
    }

    private static TypedWord Typed(string keys, bool thai)
    {
        var word = new TypedWord();
        foreach (var key in keys)
        {
            if (key == ' ') word.AddSpace();
            else word.Add(char.ToLowerInvariant(key), char.IsUpper(key), false, thai);
        }
        return word;
    }

    [Fact]
    public void ToggleTwiceRestores()
    {
        var word = Typed("Claude", thai: true);
        Assert.Equal("Claude", word.Toggle());
        Assert.Equal("ฉสฟีกำ", word.Toggle());
    }

    [Fact]
    public void KeepsWordAndTrailingSpace() => Assert.Equal("Claude ", Typed("Claude ", thai: true).Toggle());

    [Fact]
    public void NewWordAfterSpaceDropsPreviousWord() => Assert.Equal("de", Typed("ab de", thai: true).Toggle());

    [Fact]
    public void LayoutChangeStartsNewWord()
    {
        var word = Typed("ab", thai: true);
        word.Add('c', false, false, thai: false);
        Assert.Equal(1, word.Length);
    }

    [Fact]
    public void FloatingMarksNeverReachTheScreen()
    {
        var word = new TypedWord();
        word.Clear(atBoundary: true);
        foreach (var key in "hello") word.Add(key, false, false, thai: true);
        Assert.Equal("สสน", word.OnScreen());
        Assert.Equal("้ำสสน", word.Render(thai: true));
        Assert.Equal("hello", word.Toggle());
        Assert.Equal("สสน", word.Toggle());
    }

    [Fact]
    public void MarkIsKeptWhenPreviousCharacterIsUnknown()
    {
        var word = new TypedWord();
        word.Add('h', false, false, thai: true); // ้
        Assert.Equal("้", word.OnScreen());
    }

    [Fact]
    public void BackspaceRemovesLastKey()
    {
        var word = Typed("abc", thai: true);
        word.Backspace();
        Assert.Equal("ab", word.Toggle());
    }
}
