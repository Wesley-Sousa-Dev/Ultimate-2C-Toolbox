namespace Ultimate2CBattery;

/// <summary>Conversions between #RRGGBB and hue (0 to 360), saturation and value (0 to 1).</summary>
public static class ColorMath
{
    /// <summary>Accepts what people type: with or without #, and the short form (#F0A).</summary>
    public static string? Parse(string? text)
    {
        string s = (text ?? "").Trim().TrimStart('#');
        if (s.Length == 3) s = string.Concat(s.Select(c => $"{c}{c}"));
        return s.Length == 6 && s.All(char.IsAsciiHexDigit) ? "#" + s.ToUpperInvariant() : null;
    }

    public static (byte R, byte G, byte B) Rgb(string hex) { int v = Convert.ToInt32(hex[1..], 16); return ((byte)(v >> 16), (byte)(v >> 8), (byte)v); }
    public static string Hex(byte r, byte g, byte b) => $"#{r:X2}{g:X2}{b:X2}";

    public static (double H, double S, double V) ToHsv(string hex)
    {
        var (r8, g8, b8) = Rgb(hex);
        double r = r8 / 255.0, g = g8 / 255.0, b = b8 / 255.0, max = Math.Max(r, Math.Max(g, b)), d = max - Math.Min(r, Math.Min(g, b));
        double h = d == 0 ? 0 : max == r ? (g - b) / d % 6 : max == g ? (b - r) / d + 2 : (r - g) / d + 4;
        return ((h * 60 + 360) % 360, max == 0 ? 0 : d / max, max);
    }

    public static string FromHsv(double h, double s, double v)
    {
        byte Channel(double n) { double k = (n + h / 60) % 6; return (byte)Math.Round(255 * (v - v * s * Math.Clamp(Math.Min(k, 4 - k), 0, 1))); }
        return Hex(Channel(5), Channel(3), Channel(1));
    }
}
