using System.Globalization;
using Ultimate2CBattery;

static class LocalizationTests
{
    public static void Run()
    {
        static bool Portuguese(string windows, params string[] args) => Loc.Choose(args, new CultureInfo(windows));
        Check.Equal("Windows in Brazilian or European Portuguese", (Portuguese("pt-BR"), Portuguese("pt-PT")), (true, true));
        Check.Equal("Windows in any other language", (Portuguese("en-US"), Portuguese("de-DE")), (false, false));
        Check.Equal("--lang overrides Windows", (Portuguese("pt-BR", "--lang", "en"), Portuguese("en-US", "--demo=ok", "--lang", "pt"), Portuguese("en-US", "--lang=pt")), (false, true, true));
        Check.Equal("unknown or missing language", (Portuguese("pt-BR", "--lang", "xx"), Portuguese("en-US", "--lang")), (true, false));
    }
}
