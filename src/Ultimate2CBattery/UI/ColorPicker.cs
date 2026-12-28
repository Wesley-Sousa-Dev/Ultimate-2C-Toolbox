using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Ultimate2CBattery;

/// <summary>Any color: a square for saturation and brightness, a bar for the hue, the hex code, and the eyedropper.</summary>
public sealed class ColorPicker : Window
{
    const double Side = 260, High = 200;
    readonly Rectangle hueFill = new();
    readonly Ellipse knob = new() { Width = 16, Height = 16, Stroke = Brushes.White, StrokeThickness = 2.5, IsHitTestVisible = false, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 3, ShadowDepth = 0 } };
    readonly Rectangle mark = new() { Width = 6, Height = 26, RadiusX = 3, RadiusY = 3, Stroke = Brushes.White, StrokeThickness = 2, IsHitTestVisible = false, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 3, ShadowDepth = 0 } };
    readonly TextBox hex = new() { FontSize = 17, Width = 110, MaxLength = 9, VerticalContentAlignment = VerticalAlignment.Center };
    readonly Border now = new() { Height = 38, CornerRadius = new(0, 4, 4, 0) };
    readonly Action<string> live;
    double h, s, v;
    bool typing;
    public string Value { get; private set; }

    /// <summary>Returns the chosen color, or null if cancelled. "live" is called while the person tries colors.</summary>
    public static string? Pick(Window owner, string title, string current, IEnumerable<string> themeColors, Action<string> live)
    {
        var w = new ColorPicker(title, current, themeColors, live) { Owner = owner };
        if (w.ShowDialog() == true) return w.Value;
        live(current);
        return null;
    }

    public ColorPicker(string title, string current, IEnumerable<string> themeColors, Action<string> live)
    {
        this.live = live; Value = current;
        Title = title; Look.Dark(this);
        SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;

        var square = new Canvas { Width = Side, Height = High, ClipToBounds = true, Cursor = Cursors.Cross, Background = Brushes.Black };
        foreach (var fill in new Brush?[] { null, new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), 0), new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90) })
        {
            var r = fill == null ? hueFill : new Rectangle { Fill = fill };
            r.Width = Side; r.Height = High; square.Children.Add(r);
        }
        square.Children.Add(knob);
        Drag(square, p => { s = Math.Clamp(p.X / Side, 0, 1); v = 1 - Math.Clamp(p.Y / High, 0, 1); Changed(); });

        var rainbow = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 0) };
        for (int i = 0; i <= 6; i++) rainbow.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(ColorMath.FromHsv(i * 60 % 360, 1, 1)), i / 6.0));
        var bar = new Canvas { Width = Side, Height = 26, Margin = new(0, 12, 0, 12), Background = Brushes.Transparent, Cursor = Cursors.SizeWE };
        var strip = new Rectangle { Width = Side, Height = 16, RadiusX = 4, RadiusY = 4, Fill = rainbow }; Canvas.SetTop(strip, 5);
        bar.Children.Add(strip); bar.Children.Add(mark);
        Drag(bar, p => { h = Math.Clamp(p.X / Side, 0, 1) * 359.99; Changed(); });

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(hex);
        var dropper = Look.Button(Loc.T("Eyedropper", "Conta-gotas"), () => { if (Eyedropper.Pick(Owner is { } o ? [this, o] : [this]) is { } c) Set(c); Activate(); });
        dropper.Margin = new(8, 0, 0, 0); dropper.ToolTip = Loc.T("Pick the color of anything on the screen", "Pega a cor de qualquer coisa na tela");
        row.Children.Add(dropper);
        System.Windows.Automation.AutomationProperties.SetName(hex, Loc.T("Color code", "Código da cor"));
        hex.TextChanged += (_, _) => { if (typing || ColorMath.Parse(hex.Text) is not { } c) return; typing = true; Set(c); typing = false; };
        hex.LostKeyboardFocus += (_, _) => hex.Text = Value;

        var before = new Border { Height = 38, CornerRadius = new(4, 0, 0, 4), Background = Theme.B(current), Cursor = Cursors.Hand, ToolTip = Loc.T("Previous color: click to go back", "Cor anterior: clique para voltar") };
        before.MouseLeftButtonUp += (_, _) => Set(current);
        var compare = new Grid { Margin = new(0, 12, 0, 0) };
        compare.ColumnDefinitions.Add(new()); compare.ColumnDefinitions.Add(new());
        Grid.SetColumn(now, 1); compare.Children.Add(before); compare.Children.Add(now);

        var used = new WrapPanel { Width = Side, Margin = new(0, 6, 0, 0) };
        foreach (string c in themeColors.Distinct().Take(22))
        {
            var chip = new Border { Width = 20, Height = 20, CornerRadius = new(3), Margin = new(0, 0, 6, 6), Background = Theme.B(c), BorderBrush = Theme.Line, BorderThickness = new(1), Cursor = Cursors.Hand, ToolTip = c };
            chip.MouseLeftButtonUp += (_, _) => Set(c);
            used.Children.Add(chip);
        }

        var ok = Look.Button("OK", () => DialogResult = true, true); ok.IsDefault = true;
        var cancel = Look.Button(Loc.T("Cancel", "Cancelar"), () => DialogResult = false); cancel.IsCancel = true;
        var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 12, 0, 0) };
        cancel.Margin = new(0, 0, 8, 0); foot.Children.Add(cancel); foot.Children.Add(ok);

        var all = new StackPanel { Margin = new(18) };
        foreach (UIElement e in new UIElement[] { square, bar, row, compare, Look.Text(Loc.T("Colors of this theme", "Cores deste tema"), 13, Theme.Muted, new(0, 12, 0, 0)), used, foot }) all.Children.Add(e);
        Content = all;
        Set(current);
    }

    static void Drag(Canvas area, Action<Point> move)
    {
        area.MouseLeftButtonDown += (_, e) => { area.CaptureMouse(); move(e.GetPosition(area)); };
        area.MouseMove += (_, e) => { if (area.IsMouseCaptured) move(e.GetPosition(area)); };
        area.MouseLeftButtonUp += (_, _) => area.ReleaseMouseCapture();
    }

    void Set(string color)
    {
        var (nh, ns, nv) = ColorMath.ToHsv(color);
        if (ns > 0 && nv > 0) h = nh; // gray and black have no hue: keep the one on the bar
        (s, v) = (ns, nv);
        Changed(color);
    }

    void Changed(string? exact = null)
    {
        Value = exact ?? ColorMath.FromHsv(h, s, v);
        hueFill.Fill = Theme.B(ColorMath.FromHsv(h, 1, 1));
        Canvas.SetLeft(knob, s * Side - 8); Canvas.SetTop(knob, (1 - v) * High - 8);
        Canvas.SetLeft(mark, h / 360 * Side - 3);
        now.Background = Theme.B(Value);
        if (!typing) { typing = true; hex.Text = Value; typing = false; }
        live(Value);
    }
}
