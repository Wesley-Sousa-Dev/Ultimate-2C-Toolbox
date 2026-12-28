using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ultimate2CBattery;

/// <summary>The rounded, see-through sheet with the images that is the L4 and R4 window.</summary>
public sealed class AppFrame : Grid
{
    readonly Border background = new(), outline = new() { BorderThickness = new(1), IsHitTestVisible = false };
    readonly LayerStack layers = new();

    public AppFrame(Palette look, UIElement content)
    {
        background.Background = look.Dark; outline.BorderBrush = look.Line;
        foreach (var e in new[] { background, layers, content, outline }) Children.Add(e);
        SizeChanged += (_, _) => Round();
    }

    public void Use(AppTheme theme)
    {
        background.Opacity = 1 - theme.App.Transparency;
        outline.CornerRadius = new(theme.App.Corners);
        layers.Apply(theme, theme.App.Layers);
        Round();
    }

    void Round() => Clip = new RectangleGeometry(new Rect(RenderSize), outline.CornerRadius.TopLeft, outline.CornerRadius.TopLeft);
}
