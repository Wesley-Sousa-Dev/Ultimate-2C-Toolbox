using System.Globalization;

namespace Ultimate2CBattery;

/// <summary>
/// Two-language texts, kept side by side where they are used. Portuguese if Windows is in Portuguese, English otherwise;
/// "--lang en" or "--lang pt" overrides it for that run.
/// </summary>
public static class Loc
{
    public static bool Portuguese { get; private set; } = IsPortuguese(CultureInfo.CurrentUICulture);

    public static string T(string english, string portuguese) => Portuguese ? portuguese : english;

    /// <summary>Call once at startup, before any text is created.</summary>
    public static void Initialize(string[] args) => Use(Choose(args, CultureInfo.CurrentUICulture));

    public static void Use(bool portuguese)
    {
        Portuguese = portuguese;
        // .NET error messages follow the same language.
        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo(portuguese ? "pt-BR" : "en-US");
    }

    /// <summary>True for Portuguese. Accepts "--lang pt" and "--lang=pt"; an unknown language falls back to the one Windows uses.</summary>
    public static bool Choose(string[] args, CultureInfo windows)
    {
        string? asked = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].StartsWith("--lang=", StringComparison.OrdinalIgnoreCase)) asked = args[i][7..];
            else if (args[i].Equals("--lang", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) asked = args[i + 1];
        }
        return asked?.ToLowerInvariant() switch
        {
            "pt" or "pt-br" => true,
            "en" or "en-us" => false,
            _ => IsPortuguese(windows),
        };
    }

    static bool IsPortuguese(CultureInfo culture) => culture.TwoLetterISOLanguageName == "pt";
}
