using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using D = System.Drawing;

namespace Ultimate2CBattery;

/// <summary>
/// Picks the color of any pixel on any monitor: takes a picture of the screen, covers it with an almost invisible window and
/// reads the pixel under the click. The picture stays in memory only while picking.
/// </summary>
public sealed class Eyedropper : Window
{
    const int Zoomed = 13;
    readonly Window[] ours;
    readonly System.Windows.Controls.Image lens = new() { Width = 130, Height = 130, Stretch = Stretch.Fill };
    readonly Border swatch = new() { Width = 26, Height = 26, CornerRadius = new(4), BorderBrush = Theme.Text, BorderThickness = new(1) };
    readonly TextBlock text = new() { Foreground = Theme.Text, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
    readonly Border panel;
    readonly D.Rectangle screen = System.Windows.Forms.SystemInformation.VirtualScreen;
    BitmapSource shot;
    bool hidden;
    string? picked;

    /// <param name="ours">Windows of this app, which can be hidden to reach what is behind them.</param>
    public static string? Pick(params Window[] ours)
    {
        var w = new Eyedropper(ours);
        try { w.ShowDialog(); } finally { w.HideOurs(false); }
        return w.picked;
    }

    Eyedropper(Window[] ours)
    {
        this.ours = ours;
        shot = Capture();
        WindowStyle = WindowStyle.None; AllowsTransparency = true; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true;
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)); Cursor = Cursors.Cross; FontFamily = Theme.Font; Left = Top = 0; Width = Height = 100;

        RenderOptions.SetBitmapScalingMode(lens, BitmapScalingMode.NearestNeighbor);
        var glass = new Grid();
        glass.Children.Add(lens);
        glass.Children.Add(new Border { Width = 12, Height = 12, BorderBrush = Brushes.White, BorderThickness = new(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        glass.Children.Add(new Border { Width = 14, Height = 14, BorderBrush = Brushes.Black, BorderThickness = new(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 8, 0, 6) };
        row.Children.Add(swatch); row.Children.Add(text);
        var box = new StackPanel { Width = 130 };
        box.Children.Add(glass); box.Children.Add(row);
        box.Children.Add(new TextBlock { Text = Loc.T("Click: pick\nSpace: hide or show our windows\nEsc: cancel", "Clique: pegar\nEspaço: esconder ou mostrar nossas janelas\nEsc: cancelar"), Foreground = Theme.Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap });
        panel = new Border { Child = box, Background = Theme.Dark, BorderBrush = Theme.Line, BorderThickness = new(1), CornerRadius = new(6), Padding = new(8), IsHitTestVisible = false };
        var canvas = new Canvas(); canvas.Children.Add(panel); Content = canvas;

        SourceInitialized += (_, _) => SetWindowPos(new WindowInteropHelper(this).Handle, -1, screen.X, screen.Y, screen.Width, screen.Height, 0);
        Loaded += (_, _) => { Activate(); Focus(); Follow(); };
        MouseMove += (_, _) => Follow();
        MouseLeftButtonUp += (_, _) => { picked = Under(out _, out _); Close(); };
        MouseRightButtonUp += (_, _) => Close();
        KeyDown += async (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
            else if (e.Key == Key.Space && !e.IsRepeat)
            {
                HideOurs(!hidden);
                panel.Visibility = Visibility.Hidden;
                await Task.Delay(250); // time for Windows to draw what was behind
                shot = Capture();
                panel.Visibility = Visibility.Visible;
                Activate(); Follow();
            }
        };
    }

    void HideOurs(bool hide)
    {
        if (hide == hidden) return;
        hidden = hide;
        foreach (var w in ours) ShowWindow(new WindowInteropHelper(w).Handle, hide ? 0 : 8);
    }

    BitmapSource Capture()
    {
        using var bmp = new D.Bitmap(screen.Width, screen.Height, D.Imaging.PixelFormat.Format32bppRgb);
        using (var g = D.Graphics.FromImage(bmp)) g.CopyFromScreen(screen.Location, D.Point.Empty, screen.Size);
        var data = bmp.LockBits(new(0, 0, bmp.Width, bmp.Height), D.Imaging.ImageLockMode.ReadOnly, bmp.PixelFormat);
        try { var s = BitmapSource.Create(bmp.Width, bmp.Height, 96, 96, PixelFormats.Bgr32, null, data.Scan0, data.Stride * bmp.Height, data.Stride); s.Freeze(); return s; }
        finally { bmp.UnlockBits(data); }
    }

    string Under(out int x, out int y)
    {
        GetCursorPos(out var p);
        x = Math.Clamp(p.X - screen.X, 0, shot.PixelWidth - 1); y = Math.Clamp(p.Y - screen.Y, 0, shot.PixelHeight - 1);
        var pixel = new byte[4];
        shot.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);
        return ColorMath.Hex(pixel[2], pixel[1], pixel[0]);
    }

    void Follow()
    {
        string hex = Under(out int x, out int y);
        swatch.Background = Theme.B(hex); text.Text = hex;
        // Pixels outside the screen stay black, so the center is always the one under the cursor.
        int half = Zoomed / 2, left = Math.Max(0, x - half), top = Math.Max(0, y - half), right = Math.Min(shot.PixelWidth, x + half + 1), bottom = Math.Min(shot.PixelHeight, y + half + 1);
        var around = new byte[Zoomed * Zoomed * 4];
        shot.CopyPixels(new Int32Rect(left, top, right - left, bottom - top), around, Zoomed * 4, ((top - (y - half)) * Zoomed + left - (x - half)) * 4);
        lens.Source = BitmapSource.Create(Zoomed, Zoomed, 96, 96, PixelFormats.Bgr32, null, around, Zoomed * 4);

        var at = Mouse.GetPosition(this);
        panel.UpdateLayout();
        double w = panel.ActualWidth, h = panel.ActualHeight;
        Canvas.SetLeft(panel, at.X + 24 + w > ActualWidth ? at.X - 24 - w : at.X + 24);
        Canvas.SetTop(panel, at.Y + 24 + h > ActualHeight ? at.Y - 24 - h : at.Y + 24);
    }

    [StructLayout(LayoutKind.Sequential)] struct Pt { public int X, Y; }
    [DllImport("user32")] static extern bool GetCursorPos(out Pt p);
    [DllImport("user32")] static extern bool ShowWindow(nint h, int how);
    [DllImport("user32")] static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int hgt, uint flags);
}
