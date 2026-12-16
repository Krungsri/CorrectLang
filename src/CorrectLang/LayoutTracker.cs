namespace CorrectLang;

/// <summary>
/// ภาษาแป้นพิมพ์ของโปรแกรมปลายทาง การสั่งสลับมีผลช้ากว่าปุ่มถัดไปได้ จึงจำค่าที่เพิ่งสั่งไว้ชั่วครู่
/// </summary>
internal sealed class LayoutTracker
{
    private bool? _requestedThai; // ภาษาที่เพิ่งสั่งสลับ ระหว่างที่โปรแกรมปลายทางยังสลับไม่เสร็จ
    private long _requestedAt;

    /// <returns>true ไทย, false อังกฤษ, null ภาษาอื่น</returns>
    public bool? CurrentIsThai()
    {
        var actual = Native.ForegroundIsThai();
        if (_requestedThai is null) return actual;
        if (actual == _requestedThai || Environment.TickCount64 - _requestedAt > 250)
        {
            _requestedThai = null;
            return actual;
        }
        return _requestedThai;
    }

    public void Switch(bool thai)
    {
        _requestedThai = thai;
        _requestedAt = Environment.TickCount64;
        Native.SwitchForegroundLayout(thai);
    }

    /// <summary>เลิกเชื่อค่าที่สั่งไว้ เช่นเมื่อผู้ใช้สลับภาษาเองหรือย้ายหน้าต่าง</summary>
    public void Forget() => _requestedThai = null;
}
