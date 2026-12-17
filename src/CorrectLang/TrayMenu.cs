using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using CorrectLang.Core;
using static CorrectLang.L;

namespace CorrectLang;

/// <summary>สิ่งที่เมนูคลิกขวาของ tray สั่งให้ทำ</summary>
internal sealed record TrayActions(
    Action<bool> SetEnabled, Action<bool> SetAuto, Action<bool> SetTyping, Action ShowSettings, Action Exit,
    Action<TimeSpan> Pause, Func<(string Name, bool Excluded)> CurrentApp, Action<string> ToggleExcluded);

internal static class TrayMenu
{
    public static ContextMenuStrip Build(AppSettings settings, bool enabled, TrayActions actions)
    {
        var menu = new ContextMenuStrip
        {
            Renderer = new MenuRenderer(),
            Font = new Font("Segoe UI", 9.5f),
            ShowImageMargin = false,
            ShowCheckMargin = true,
            Padding = new Padding(4, 5, 4, 5),
        };
        var settingsItem = Item(T("ตั้งค่า…", "Settings…"), actions.ShowSettings);

        var appName = "";
        var exclude = Item("", () => actions.ToggleExcluded(appName));
        menu.Opening += (_, _) =>
        {
            var (name, excluded) = actions.CurrentApp();
            appName = name;
            exclude.Visible = name.Length > 0;
            exclude.Text = T($"ยกเว้น {name}", $"Ignore {name}");
            exclude.Checked = excluded;
        };

        menu.Items.AddRange([
            Toggle(T("เปิดใช้งาน", "Enabled"), enabled, actions.SetEnabled),
            Toggle(T("แปลงอัตโนมัติ", "Convert automatically"), settings.AutoConvert, actions.SetAuto),
            Toggle(T("แปลงระหว่างพิมพ์", "Convert while typing"), settings.ConvertWhileTyping, actions.SetTyping),
            new ToolStripSeparator(),
            exclude,
            Item(T("พัก 10 นาที", "Pause for 10 minutes"), () => actions.Pause(TimeSpan.FromMinutes(10))),
            Item(T("พัก 1 ชั่วโมง", "Pause for 1 hour"), () => actions.Pause(TimeSpan.FromHours(1))),
            new ToolStripSeparator(),
            Glyph(settingsItem, "\uE713"),
            Glyph(Item(T("ออก", "Exit"), actions.Exit), "\uE7E8"),
        ]);
        // ช่องว่างในคอลัมน์ปุ่มลัด ทำให้ทุกรายการกว้างขึ้นพร้อมกันและแถบเลือกยังเต็มเมนู
        settingsItem.ShortcutKeyDisplayString = new string(' ', 16);
        menu.HandleCreated += (_, _) => RoundCorners(menu.Handle);
        return menu;
    }

    private static ToolStripMenuItem Item(string text, Action? click = null)
    {
        var item = new ToolStripMenuItem(text) { Padding = new Padding(0, 7, 0, 7) };
        if (click is not null) item.Click += (_, _) => click();
        return item;
    }

    private static ToolStripMenuItem Toggle(string text, bool value, Action<bool> changed)
    {
        var item = Item(text);
        item.Checked = value;
        item.CheckOnClick = true;
        item.CheckedChanged += (_, _) => changed(item.Checked);
        return item;
    }

    /// <summary>ไอคอนจากฟอนต์ของ Windows วาดในช่องเดียวกับเครื่องหมายถูก</summary>
    private static ToolStripMenuItem Glyph(ToolStripMenuItem item, string glyph)
    {
        item.Tag = glyph;
        return item;
    }

    /// <summary>มุมโค้งแบบ Windows 11 (Windows 10 จะเพิกเฉย)</summary>
    private static void RoundCorners(nint window)
    {
        const int DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWCP_ROUND = 2;
        var preference = DWMWCP_ROUND;
        _ = DwmSetWindowAttribute(window, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    private sealed class MenuRenderer : ToolStripProfessionalRenderer
    {
        private static bool Dark => IsDarkTheme();
        private readonly Color Back = Dark ? Color.FromArgb(44, 44, 44) : Color.FromArgb(249, 249, 249);
        private readonly Color Hover = Dark ? Color.FromArgb(61, 61, 61) : Color.FromArgb(234, 234, 234);
        private readonly Color Ink = Dark ? Color.White : Color.FromArgb(27, 27, 27);
        private readonly Color Line = Dark ? Color.FromArgb(70, 70, 70) : Color.FromArgb(222, 222, 222);

        private static bool IsDarkTheme() => Microsoft.Win32.Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0;

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) => e.Graphics.Clear(Back);

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            var area = new Rectangle(2, 1, e.Item.Width - 4, e.Item.Height - 2);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = new GraphicsPath();
            const int d = 10;
            path.AddArc(area.Left, area.Top, d, d, 180, 90);
            path.AddArc(area.Right - d, area.Top, d, d, 270, 90);
            path.AddArc(area.Right - d, area.Bottom - d, d, d, 0, 90);
            path.AddArc(area.Left, area.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            using var brush = new SolidBrush(Hover);
            e.Graphics.FillPath(brush, path);
        }

        // ตำแหน่งคอลัมน์ของ ToolStripDropDownMenu ปรับไม่ได้ จึงเลื่อนตอนวาดแทน ที่ว่างด้านขวามีพอ
        private static int Scaled(ToolStripItem item, int pixels) => pixels * (item.Owner?.DeviceDpi ?? 96) / 96;

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            var inset = Scaled(e.Item, 10);
            var text = e.TextRectangle;
            // ตัวอักษรไทยดูชิดบนกว่ากึ่งกลางของบรรทัด จึงเลื่อนลงให้ตัวพยัญชนะอยู่กลางรายการ
            text.Offset(inset, Scaled(e.Item, 2));
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, text, Ink, e.TextFormat);
            if (e.Item.Tag is not string glyph) return;
            using var icons = new Font("Segoe MDL2 Assets", e.TextFont!.SizeInPoints);
            var area = new Rectangle(inset, 0, e.TextRectangle.Left - 2, e.Item.Height);
            TextRenderer.DrawText(e.Graphics, glyph, icons, area, Ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var area = e.ImageRectangle;
            area.Offset(Scaled(e.Item, 10), Scaled(e.Item, 1));
            TextRenderer.DrawText(e.Graphics, "✓", e.Item.Font, area, Ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using var pen = new Pen(Line);
            var y = e.Item.Height / 2;
            e.Graphics.DrawLine(pen, Scaled(e.Item, 12), y, e.Item.Width - Scaled(e.Item, 12), y);
        }
    }
}
