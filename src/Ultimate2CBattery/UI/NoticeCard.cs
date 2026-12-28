using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Ultimate2CBattery;

/// <summary>The drawing of a notification, the same on screen and in the preview.</summary>
public sealed class NoticeCard : Border
{
    readonly TextBlock label = new() { FontSize = 21, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new(12, 0, 0, 1) };
    readonly System.Windows.Shapes.Path pad = new() { Data = Geometry.Parse(Theme.PadShape), Width = 32, Height = 24, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center };
    readonly Rectangle fill = new() { HorizontalAlignment = HorizontalAlignment.Left, RadiusX = 1.5, RadiusY = 1.5, Margin = new(3) };
    readonly System.Windows.Shapes.Path bolt = new() { Data = Geometry.Parse("M9,0 L2,9 L7,9 L5,16 L13,6 L8,6 Z"), StrokeThickness = 1, Height = 17, Width = 13, Stretch = Stretch.Uniform };
    readonly StackPanel battery = new() { Orientation = Orientation.Horizontal, Margin = new(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
    readonly Border accent = new() { Width = 4, HorizontalAlignment = HorizontalAlignment.Left }, cell = new() { BorderThickness = new(1.8), CornerRadius = new(3.5) };
    readonly Rectangle tip = new() { Width = 3, Height = 8, RadiusX = 1, RadiusY = 1, Margin = new(1, 0, 0, 0) };
    readonly LayerStack layers = new();
    readonly Grid inside = new();

    public NoticeCard()
    {
        var level = new Grid { Width = 40, Height = 20 };
        level.Children.Add(cell); level.Children.Add(fill); level.Children.Add(bolt);
        battery.Children.Add(level); battery.Children.Add(tip);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(20, 14, 20, 14) };
        row.Children.Add(pad); row.Children.Add(label); row.Children.Add(battery);
        inside.Children.Add(layers); inside.Children.Add(accent); inside.Children.Add(row);
        Child = inside;
        BorderThickness = new(1);
        Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Opacity = 0.55 };
        inside.SizeChanged += (_, _) => Round();
    }

    public void Show(AppTheme theme, Notice n)
    {
        var style = theme.StyleOf(n.Kind);
        static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);
        Brush text = new SolidColorBrush(C(style.Text)), color = new SolidColorBrush(C(theme.ColorOf(n.Kind))), level = new SolidColorBrush(C(theme.ColorOf(NotificationEngine.LevelOf(n.Percent, n.Charging))));
        Background = new LinearGradientBrush(C(style.Top), C(style.Bottom), 90) { Opacity = 1 - style.Transparency };
        BorderBrush = new SolidColorBrush(C(style.Border));
        CornerRadius = new(style.Corners);
        layers.Apply(theme, style.Layers);

        label.Text = n.Text; label.Foreground = text;
        accent.Background = pad.Fill = color;
        cell.BorderBrush = tip.Fill = bolt.Fill = text;
        bolt.Stroke = new SolidColorBrush(C(style.Bottom));
        fill.Fill = level;
        fill.Width = 34 * Math.Clamp(n.Percent ?? 0, 0, 100) / 100.0;
        battery.Visibility = n.Percent is null && !n.Charging ? Visibility.Collapsed : Visibility.Visible;
        bolt.Visibility = n.Charging ? Visibility.Visible : Visibility.Collapsed;
        Round();
    }

    /// <summary>A rounded border does not cut what is inside it.</summary>
    void Round()
    {
        double r = Math.Max(0, CornerRadius.TopLeft - 1);
        inside.Clip = new RectangleGeometry(new Rect(inside.RenderSize), r, r);
    }
}
