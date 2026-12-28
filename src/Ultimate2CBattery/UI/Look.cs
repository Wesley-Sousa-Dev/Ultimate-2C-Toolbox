using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ultimate2CBattery;

/// <summary>Building blocks of the customization windows.</summary>
public static class Look
{
    /// <summary>Dark standard controls (WPF's own Fluent theme) over the Steam-like colors.</summary>
    public static void Dark(Window w)
    {
#pragma warning disable WPF0001 // still marked as experimental in .NET 10
        w.ThemeMode = ThemeMode.Dark;
#pragma warning restore WPF0001
        // Fluent uses the accent color of Windows, which could be anything: every brush made from it becomes our blue.
        var accents = new[] { SystemColors.AccentColor, SystemColors.AccentColorLight1, SystemColors.AccentColorLight2, SystemColors.AccentColorLight3, SystemColors.AccentColorDark1, SystemColors.AccentColorDark2, SystemColors.AccentColorDark3 }
            .Select(c => (c.R, c.G, c.B)).ToHashSet();
        foreach (var (key, brush) in Brushes(w.Resources).ToList())
            if (accents.Contains((brush.Color.R, brush.Color.G, brush.Color.B))) w.Resources[key] = key.ToString()!.StartsWith("ListBoxItem") ? Theme.Line : Theme.Blue;
        w.Background = Theme.Dark; w.Foreground = Theme.Text; w.FontFamily = Theme.Font; w.FontSize = 14;
    }

    static IEnumerable<(object Key, SolidColorBrush Brush)> Brushes(ResourceDictionary d)
    {
        foreach (var inner in d.MergedDictionaries) foreach (var b in Brushes(inner)) yield return b;
        foreach (object key in d.Keys) if (d[key] is SolidColorBrush brush) yield return (key, brush);
    }

    public static TextBlock Text(string text, double size = 14, Brush? color = null, Thickness margin = default, bool bold = false) => new()
    { Text = text, FontSize = size, Foreground = color ?? Theme.Text, Margin = margin, TextWrapping = TextWrapping.Wrap, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };

    public static Button Button(string text, Action click, bool main = false)
    {
        var b = FlatButton.Create(text, click);
        b.FontSize = 14; b.Padding = new(12, 6, 12, 6); b.Margin = new(0); b.BorderThickness = new(1);
        if (main) { b.Background = Theme.Blue; b.Foreground = Theme.Dark; b.FontWeight = FontWeights.SemiBold; }
        return b;
    }
}
