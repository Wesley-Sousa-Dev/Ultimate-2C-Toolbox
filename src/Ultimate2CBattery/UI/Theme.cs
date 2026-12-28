using System.Windows.Media;

namespace Ultimate2CBattery;

/// <summary>Colors, font and controller outline shared by every window.</summary>
public static class Theme
{
    static SolidColorBrush B(string hex) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; }
    public static readonly Brush Dark = B("#171A21"), Panel = B("#1B2838"), Line = B("#2A475E"), Blue = B("#66C0F4"), Text = B("#F2F5F8"),
        Muted = B("#9DB2C4"), Green = B("#7FD13B"), Yellow = B("#F5C542"), Red = B("#FF5A4F");
    // Motiva Sans is only used if it is installed; otherwise Segoe UI.
    public static readonly FontFamily Font = new("Motiva Sans, Segoe UI");
    public static Brush Of(Tone t) => t switch { Tone.Good => Green, Tone.Warn => Yellow, Tone.Critical => Red, _ => Blue };

    public const string PadShape = "M7,3 C4,3 2.6,5 1.8,8.5 C1,12 0.4,15.5 1,17.6 C1.6,19.6 4,19.6 5.4,17.8 L7.6,15 L16.4,15 L18.6,17.8 C20,19.6 22.4,19.6 23,17.6 C23.6,15.5 23,12 22.2,8.5 C21.4,5 20,3 17,3 C15.8,3 15.4,4 14.4,4 L9.6,4 C8.6,4 8.2,3 7,3 Z";
}
