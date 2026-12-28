using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Ultimate2CBattery;

/// <summary>Notice in the top right corner: borderless, always on top, click-through and never focused.</summary>
public sealed class ToastWindow : Window
{
    readonly AppSettings settings;
    readonly NoticeCard card = new();
    readonly Border shell;
    readonly TranslateTransform slide = new(40, 0);
    readonly ScaleTransform zoom = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(3) };
    readonly DispatcherTimer keepTop = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly Queue<Notice> queue = new();
    Notice? pinned, current;
    AppTheme theme;
    bool showing;

    public ToastWindow(AppSettings settings, AppTheme theme)
    {
        this.settings = settings; this.theme = theme;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false; ShowActivated = false; Topmost = true; Focusable = false; IsHitTestVisible = false;
        SizeToContent = SizeToContent.WidthAndHeight; FontFamily = Theme.Font; Title = "Ultimate 2C"; UseLayoutRounding = true;

        shell = new Border { Padding = new(20), Child = card, RenderTransform = slide, LayoutTransform = zoom, Opacity = 0 };
        Content = shell;

        timer.Tick += (_, _) => Next();
        keepTop.Tick += (_, _) => Raise();
        SizeChanged += (_, _) => Place();
        SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            const int ExStyle = -20, Transparent = 0x20, ToolWindow = 0x80, NoActivate = 0x08000000;
            SetWindowLongPtr(h, ExStyle, GetWindowLongPtr(h, ExStyle) | Transparent | ToolWindow | NoActivate);
        };
    }

    public void Push(Notice n)
    {
        if (queue.Count > 2) queue.Dequeue();
        queue.Enqueue(n);
        if (!timer.IsEnabled) Next();
    }

    /// <summary>Keeps a notice on screen while the Steam menu is open (null = release).</summary>
    public void Pin(Notice? n)
    {
        pinned = n;
        if (!timer.IsEnabled) Next();
    }

    void Next()
    {
        timer.Stop();
        if (queue.TryDequeue(out var n)) { Fill(n); Reveal(); timer.Start(); }
        else if (pinned != null) { Fill(pinned); Reveal(); }
        else Conceal();
    }

    /// <summary>Changes the look, including of a notice that is on screen.</summary>
    public void Use(AppTheme theme)
    {
        this.theme = theme;
        if (showing && current != null) Fill(current);
    }

    /// <summary>After a change of position or size.</summary>
    public void Refresh() { if (showing && current != null) { Fill(current); UpdateLayout(); Place(); } }

    void Fill(Notice n)
    {
        current = n;
        card.Show(theme, n);
        zoom.ScaleX = zoom.ScaleY = settings.Scale;
    }

    void Reveal()
    {
        keepTop.Start();
        if (!showing) { showing = true; if (!IsVisible) Show(); }
        UpdateLayout(); Place(); Raise();
        Animate(1, 0, 260, null);
    }

    void Conceal()
    {
        if (!showing) return;
        showing = false;
        Animate(0, 40, 320, () => { if (!showing) { keepTop.Stop(); Hide(); } });
    }

    void Animate(double opacity, double x, int ms, Action? done)
    {
        var ease = new CubicEase { EasingMode = opacity > 0 ? EasingMode.EaseOut : EasingMode.EaseIn };
        var fade = new DoubleAnimation(opacity, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease };
        if (done != null) fade.Completed += (_, _) => done();
        shell.BeginAnimation(OpacityProperty, fade);
        slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(x, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease });
    }

    /// <summary>Top right corner of the monitor in use, in physical pixels (correct at any scale).</summary>
    void Place()
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h == 0) return;
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        nint monitor = MonitorFromWindow(GetForegroundWindow(), 1);
        if (!GetMonitorInfo(monitor, ref info)) return;
        GetDpiForMonitor(monitor, 0, out uint dpi, out _);
        double k = dpi / 96.0, own = VisualTreeHelper.GetDpi(this).DpiScaleX;
        int width = (int)Math.Ceiling(ActualWidth * own);
        const double shadow = 20;
        int x = info.Right - width - (int)((settings.Right - shadow * settings.Scale) * k), y = info.Top + (int)((settings.Top - shadow * settings.Scale) * k);
        SetWindowPos(h, -1, x, y, 0, 0, NoSize | NoActivateFlag);
    }

    void Raise()
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h != 0) SetWindowPos(h, -1, 0, 0, 0, 0, NoSize | NoMove | NoActivateFlag);
    }

    const uint NoSize = 1, NoMove = 2, NoActivateFlag = 0x10;
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size, Left, Top, Right, Bottom, WLeft, WTop, WRight, WBottom, Flags; }
    [DllImport("user32")] static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int hgt, uint flags);
    [DllImport("user32", EntryPoint = "GetWindowLongPtrW")] static extern nint GetWindowLongPtr(nint h, int i);
    [DllImport("user32", EntryPoint = "SetWindowLongPtrW")] static extern nint SetWindowLongPtr(nint h, int i, nint v);
    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern nint MonitorFromWindow(nint h, int flags);
    [DllImport("user32", EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(nint m, ref MonitorInfo i);
    [DllImport("shcore")] static extern int GetDpiForMonitor(nint m, int type, out uint x, out uint y);
}
