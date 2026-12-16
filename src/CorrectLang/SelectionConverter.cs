using System.IO;
using CorrectLang.Core;

namespace CorrectLang;

/// <summary>สลับภาษาข้อความที่เลือกอยู่ โดยยืม clipboard แล้วคืนของเดิม</summary>
internal static class SelectionConverter
{
    private const ushort VK_C = 0x43;
    private const ushort VK_V = 0x56;

    /// <returns>ข้อความหลังแปลง หรือ null ถ้าไม่มีข้อความที่เลือก</returns>
    public static async Task<string?> RunAsync(Action<Action> withModifiersReleased)
    {
        var saved = Snapshot();
        Clipboard.Clear();
        try
        {
            withModifiersReleased(() => CtrlPlus(VK_C));
            var text = await WaitForTextAsync();
            if (string.IsNullOrEmpty(text)) return null;

            var converted = LayoutConverter.Toggle(text);
            var data = new DataObject();
            data.SetText(converted, TextDataFormat.UnicodeText);
            // ไม่ให้ข้อความชั่วคราวนี้เข้า Clipboard History
            data.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]));
            Clipboard.SetDataObject(data, copy: true);

            withModifiersReleased(() => CtrlPlus(VK_V));
            Native.SwitchForegroundLayout(LayoutConverter.LooksThai(converted));
            await Task.Delay(400); // รอให้โปรแกรมปลายทางอ่าน clipboard ก่อนคืนของเดิม
            return converted;
        }
        finally
        {
            if (saved is null) Clipboard.Clear();
            else Clipboard.SetDataObject(saved, copy: true);
        }
    }

    private static void CtrlPlus(ushort vk)
    {
        Native.KeyDown(Native.VK_CONTROL);
        Native.KeyDown(vk);
        Native.KeyUp(vk);
        Native.KeyUp(Native.VK_CONTROL);
    }

    private static async Task<string?> WaitForTextAsync()
    {
        for (var attempt = 0; attempt < 25; attempt++)
        {
            await Task.Delay(20);
            if (Clipboard.ContainsText()) return Clipboard.GetText();
        }
        return null;
    }

    /// <summary>คัดลอกรูปแบบที่พบบ่อยของ clipboard เก็บไว้ (ข้อความ, HTML, RTF, รูปภาพ, ไฟล์)</summary>
    private static DataObject? Snapshot()
    {
        var current = Clipboard.GetDataObject();
        if (current is null) return null;

        var copy = new DataObject();
        var any = false;
        if (Clipboard.ContainsText(TextDataFormat.UnicodeText))
        {
            copy.SetText(Clipboard.GetText(TextDataFormat.UnicodeText), TextDataFormat.UnicodeText);
            any = true;
        }
        foreach (var format in new[] { TextDataFormat.Html, TextDataFormat.Rtf })
        {
            if (!Clipboard.ContainsText(format)) continue;
            copy.SetText(Clipboard.GetText(format), format);
            any = true;
        }
        if (Clipboard.ContainsImage() && Clipboard.GetImage() is { } image)
        {
            copy.SetImage(image);
            any = true;
        }
        if (Clipboard.ContainsFileDropList())
        {
            copy.SetFileDropList(Clipboard.GetFileDropList());
            any = true;
        }
        return any ? copy : null;
    }
}
