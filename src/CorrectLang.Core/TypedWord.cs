using System.Text;

namespace CorrectLang.Core;

/// <summary>
/// ปุ่มของคำล่าสุดที่พิมพ์ (รวมเว้นวรรคท้ายคำ) เก็บในหน่วยความจำเท่านั้น
/// </summary>
public sealed class TypedWord
{
    private const int MaxLength = 200;
    private readonly record struct Stroke(char UsKey, bool Shift, bool CapsLock);
    private readonly List<Stroke> _strokes = [];

    /// <summary>ภาษาของแป้นพิมพ์ที่ข้อความบนจอถูกพิมพ์ออกมา</summary>
    public bool Thai { get; private set; }

    public int Length => _strokes.Count;

    /// <summary>รู้แน่ว่าคำนี้ขึ้นต้นหลังเว้นวรรคหรือต้นบรรทัด</summary>
    private bool _afterBoundary;

    /// <summary>กันสระและวรรณยุกต์ลอยไม่ให้ขึ้นจอ (ปิดใน terminal และช่องรหัสผ่าน)</summary>
    public bool Filtering { get; set; } = true;

    public bool EndsWithSpace => _strokes.Count > 0 && _strokes[^1].UsKey == ' ';

    /// <summary>คำนี้ถูกแปลงไปแล้ว (อัตโนมัติหรือกดเอง) จึงไม่แปลงอัตโนมัติซ้ำ</summary>
    public bool Locked { get; private set; }

    /// <summary>ผู้ใช้กดสลับเองและยังไม่ได้จำคำนี้</summary>
    public bool PendingLearn { get; set; }

    public void Lock() => Locked = true;

    /// <summary>ปุ่มถัดไปด้วยภาษานี้จะเริ่มคำใหม่หรือไม่</summary>
    public bool StartsNewWord(bool thai) =>
        _strokes.Count > 0 && (EndsWithSpace || Thai != thai || _strokes.Count >= MaxLength);

    public void Add(char usKey, bool shift, bool capsLock, bool thai)
    {
        if (StartsNewWord(thai)) Clear(atBoundary: EndsWithSpace);

        Thai = thai;
        _strokes.Add(new Stroke(usKey, shift, capsLock));
    }

    public void AddSpace()
    {
        if (_strokes.Count == 0) return;
        if (_strokes.Count >= MaxLength) Clear();
        else _strokes.Add(new Stroke(' ', false, false));
    }

    /// <summary>ลบตัวอักษรบนจอหนึ่งตัว พร้อมปุ่มที่ไม่ได้ขึ้นจอซึ่งตามหลังมา</summary>
    public void Backspace()
    {
        if (_strokes.Count == 0) return;
        var target = OnScreen().Length - 1;
        while (_strokes.Count > 0 && OnScreen().Length > target) _strokes.RemoveAt(_strokes.Count - 1);
        if (_strokes.Count == 0) Clear();
    }

    /// <param name="atBoundary">true เมื่อเคอร์เซอร์อยู่ต้นคำแน่นอน เช่นหลังกด Enter</param>
    public void Clear(bool atBoundary = false)
    {
        _afterBoundary = atBoundary;
        _strokes.Clear();
        Locked = false;
        PendingLearn = false;
    }

    /// <summary>ข้อความของปุ่มชุดนี้ในภาษาที่ระบุ รวมเว้นวรรคท้าย</summary>
    public string Render(bool thai)
    {
        var text = new StringBuilder(_strokes.Count);
        foreach (var s in _strokes)
            text.Append(s.UsKey == ' ' ? ' ' : LayoutConverter.CharFor(s.UsKey, s.Shift, s.CapsLock, thai));
        return text.ToString();
    }

    /// <summary>ข้อความที่เห็นบนจอจริง ซึ่งอาจสั้นกว่า <see cref="Render"/> เมื่อเป็นภาษาไทย</summary>
    public string OnScreen()
    {
        var text = Render(Thai);
        return Thai && Filtering ? ThaiSpelling.Filter(text, _afterBoundary ? ' ' : '\0') : text;
    }

    /// <summary>
    /// สลับภาษาของคำ คืนข้อความใหม่ที่ต้องพิมพ์แทน <see cref="OnScreen"/> เดิม
    /// </summary>
    public string Toggle()
    {
        Thai = !Thai;
        return OnScreen();
    }
}
