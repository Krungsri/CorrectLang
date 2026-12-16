namespace CorrectLang.Core;

/// <summary>ปุ่มลัดหนึ่งชุด <paramref name="Key"/> คือ virtual-key code ของ Windows</summary>
public readonly record struct Hotkey(int Key, bool Ctrl, bool Alt, bool Shift)
{
    public static readonly Hotkey DefaultTyped = new(0x08, false, false, true);      // Shift+Backspace
    public static readonly Hotkey DefaultSelection = new(0x14, false, false, true);  // Shift+CapsLock

    /// <summary>ปุ่มที่ไม่ได้พิมพ์ตัวอักษร ใช้คู่กับ Shift อย่างเดียวได้</summary>
    private static bool IsNonPrinting(int key) =>
        key is 0x08 or 0x13 or 0x14 or >= 0x21 and <= 0x28 or 0x2D or 0x2E or >= 0x70 and <= 0x87 or 0x91;

    /// <summary>กันไม่ให้ตั้งปุ่มลัดทับการพิมพ์ปกติ หรือใช้ปุ่ม modifier เป็นปุ่มหลัก</summary>
    public bool IsValid =>
        Key is > 0 and < 0xFF
        && Key is not (0x10 or 0x11 or 0x12 or 0x5B or 0x5C or >= 0xA0 and <= 0xA5)
        && (Ctrl || Alt || (IsNonPrinting(Key) && Shift) || Key is >= 0x70 and <= 0x87 or 0x13 or 0x91);
}
