using System.Windows.Media;

namespace Ultimate2CBattery;

/// <summary>The colors of the app's own windows. The brushes stay the same and only change color, so an open window follows the theme at once.</summary>
public sealed class Palette
{
    public static readonly Palette Steam = new(new AppStyle());

    public SolidColorBrush Dark { get; } = new();
    public SolidColorBrush Panel { get; } = new();
    public SolidColorBrush Line { get; } = new();
    public SolidColorBrush Accent { get; } = new();
    public SolidColorBrush Text { get; } = new();
    public SolidColorBrush Muted { get; } = new();
    public SolidColorBrush Highlight { get; } = new();
    public SolidColorBrush Success { get; } = new();

    public Palette(AppStyle style) => Load(style);

    public void Load(AppStyle s)
    {
        foreach (var (brush, hex) in new[] { (Dark, s.Background), (Panel, s.Panel), (Line, s.Border), (Accent, s.Accent), (Text, s.Text), (Muted, s.Muted), (Highlight, s.Highlight), (Success, s.Success) })
            brush.Color = (Color)ColorConverter.ConvertFromString(hex);
    }
}
