using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using static CorrectLang.L;
using Button = System.Windows.Controls.Button;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;

namespace CorrectLang;

/// <summary>หน้าต่างแจ้งเตือนมุมขวาล่าง ไม่แย่ง focus จากช่องที่กำลังพิมพ์</summary>
internal sealed class Toast : Window
{
    private readonly DispatcherTimer _timer = new();

    /// <summary>มีปุ่มให้กด จึงไม่ควรถูกการแจ้งเตือนธรรมดาแทนที่</summary>
    public bool HasActions { get; }

    public Toast(string heading, string message, params (string Text, Action Run)[] actions)
    {
        HasActions = actions.Length > 0;
        _timer.Interval = TimeSpan.FromSeconds(HasActions ? 6 : 3);
#pragma warning disable WPF0001 // ธีม Fluent ของ WPF ยังติดป้ายทดลอง
        ThemeMode = ThemeMode.System;
#pragma warning restore WPF0001
        Title = "CorrectLang";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Width = 340;
        SizeToContent = SizeToContent.Height;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        FontSize = 14;

        // ไอคอนกับชื่อแอปให้รู้ทันทีว่าแจ้งเตือนมาจากไหน
        var title = new StackPanel { Orientation = Orientation.Horizontal };
        title.Children.Add(new System.Windows.Controls.Image { Source = AppImage, Width = 18, Height = 18, Margin = new Thickness(0, 0, 8, 0) });
        var name = Text("CorrectLang", "TextFillColorPrimaryBrush", 12);
        name.FontWeight = FontWeights.SemiBold;
        title.Children.Add(name);
        title.Children.Add(Text($" · {heading}", "TextFillColorSecondaryBrush", 12));
        var close = new Button { Content = "✕", Padding = new Thickness(8, 2, 8, 2), Focusable = false, BorderThickness = new Thickness(0), Background = System.Windows.Media.Brushes.Transparent };
        System.Windows.Automation.AutomationProperties.SetName(close, T("ปิด", "Close"));
        close.Click += (_, _) => Close();

        var header = new DockPanel();
        DockPanel.SetDock(close, Dock.Right);
        header.Children.Add(close);
        header.Children.Add(title);

        var shown = Text(message, "TextFillColorPrimaryBrush", HasActions ? 18 : 15);
        shown.Margin = new Thickness(0, 6, 0, HasActions ? 10 : 0);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        foreach (var (text, run) in actions) buttons.Children.Add(Action(text, run));

        var content = new StackPanel { Margin = new Thickness(16, 10, 12, 14) };
        content.Children.Add(header);
        content.Children.Add(shown);
        content.Children.Add(buttons);
        var root = new Border { Child = content, BorderThickness = new Thickness(1) };
        root.SetResourceReference(Border.BackgroundProperty, "SolidBackgroundFillColorBaseBrush");
        root.SetResourceReference(Border.BorderBrushProperty, "CardStrokeColorDefaultBrush");
        Content = root;

        SourceInitialized += (_, _) => MakeNonActivating();
        Loaded += (_, _) => MoveToCorner();
        SizeChanged += (_, _) => MoveToCorner();
        _timer.Tick += (_, _) => Close();
        MouseEnter += (_, _) => _timer.Stop(); // ชี้ค้างไว้แล้วไม่หายไปเอง
        MouseLeave += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
        _timer.Start();
    }

    // ใช้ภาพใหญ่สุดในไฟล์ .ico เพื่อให้คมบนจอที่ขยายสเกล
    private static readonly System.Windows.Media.Imaging.BitmapSource AppImage = LoadAppImage();

    private static System.Windows.Media.Imaging.BitmapSource LoadAppImage()
    {
        using var stream = typeof(Toast).Assembly.GetManifestResourceStream("app.ico")!;
        var decoder = new System.Windows.Media.Imaging.IconBitmapDecoder(stream,
            System.Windows.Media.Imaging.BitmapCreateOptions.None, System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
        return decoder.Frames.MaxBy(frame => frame.PixelWidth)!;
    }

    private Button Action(string text, Action run)
    {
        var button = new Button { Content = text, Focusable = false, MinWidth = 96, Margin = new Thickness(8, 0, 0, 0) };
        button.Click += (_, _) =>
        {
            run();
            Close();
        };
        return button;
    }

    private static TextBlock Text(string text, string brush, double size)
    {
        var block = new TextBlock { Text = text, FontSize = size, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        block.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return block;
    }

    private void MoveToCorner()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - ActualWidth - 12;
        Top = area.Bottom - ActualHeight - 12;
    }

    private void MakeNonActivating()
    {
        const int GWL_EXSTYLE = -20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
        const int DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWCP_ROUND = 2;
        var handle = new WindowInteropHelper(this).Handle;
        _ = SetWindowLong(handle, GWL_EXSTYLE, GetWindowLong(handle, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        var round = DWMWCP_ROUND;
        _ = DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(nint window, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(nint window, int index, int value);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
}
