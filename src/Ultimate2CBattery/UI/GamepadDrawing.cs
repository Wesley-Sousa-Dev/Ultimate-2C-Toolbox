using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Ultimate2CBattery;

/// <summary>Front view of the controller. L4 and R4 are on top, next to L1 and R1.</summary>
public sealed class GamepadDrawing : Canvas
{
    readonly Border l4, r4, map, star;

    public GamepadDrawing()
    {
        Width = 340; Height = 270;
        // Top buttons first: the body covers their base.
        Shoulder("L1", 40, 62); l4 = Shoulder("L4", 106, 46);
        r4 = Shoulder("R4", 188, 46); Shoulder("R1", 238, 62);
        Put(new Path { Data = Geometry.Parse(Theme.PadShape), Stretch = Stretch.Fill, Width = 320, Height = 220, Fill = Theme.Panel, Stroke = Theme.Blue, StrokeThickness = 2 }, 10, 42);
        Round("", 70, 84, 46);                                              // left stick
        Round("", 190, 138, 46);                                            // right stick
        Put(new Rectangle { Width = 14, Height = 42, RadiusX = 3, RadiusY = 3, Fill = Theme.Line }, 131, 140);
        Put(new Rectangle { Width = 42, Height = 14, RadiusX = 3, RadiusY = 3, Fill = Theme.Line }, 117, 154);
        Round("Y", 246, 74, 25); Round("X", 221, 98, 25); Round("B", 271, 98, 25); Round("A", 246, 122, 25);
        Round("", 159, 62, 22);                                             // Home
        map = Round("■", 137, 98, 23); star = Round("★", 180, 98, 23);
    }

    void Put(UIElement e, double x, double y) { SetLeft(e, x); SetTop(e, y); Children.Add(e); }

    static TextBlock Label(string t, double size) => new() { Text = t, FontSize = size, FontWeight = FontWeights.Bold, Foreground = Theme.Muted, HorizontalAlignment = HorizontalAlignment.Center };

    Border Shoulder(string text, double x, double width)
    {
        var label = Label(text, 15); label.Margin = new(0, 5, 0, 0);
        var b = new Border { Width = width, Height = 48, CornerRadius = new(10, 10, 0, 0), BorderThickness = new(2), BorderBrush = Theme.Line, Background = Theme.Dark, Child = label };
        Put(b, x, 10);
        return b;
    }

    Border Round(string text, double x, double y, double size)
    {
        var label = Label(text, 12); label.VerticalAlignment = VerticalAlignment.Center;
        var b = new Border { Width = size, Height = size, CornerRadius = new(size / 2), BorderThickness = new(1.5), BorderBrush = Theme.Line, Background = Theme.Dark, Child = label };
        Put(b, x, y);
        return b;
    }

    static void Paint(Border b, bool on, Brush color)
    {
        b.Background = on ? color : Theme.Dark;
        ((TextBlock)b.Child).Foreground = on ? Theme.Dark : Theme.Muted;
    }

    /// <summary>Highlights L4 and/or R4 and, during the step-by-step, the square and the star.</summary>
    public void Highlight(bool left, bool right, bool mapping = false, bool turbo = false)
    {
        Paint(l4, left, Theme.Blue); Paint(r4, right, Theme.Blue);
        Paint(map, mapping, Theme.Yellow); Paint(star, turbo, Theme.Yellow);
    }
}
