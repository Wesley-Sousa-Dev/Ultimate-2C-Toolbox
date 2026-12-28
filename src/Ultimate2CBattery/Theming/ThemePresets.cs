using System.IO;
using System.Reflection;

namespace Ultimate2CBattery;

/// <summary>The themes that come with the app. They cannot be changed; editing one creates a copy.</summary>
public static class ThemePresets
{
    public const string Default = "steam";

    public static IEnumerable<(string Id, string Name)> All =>
    [
        (Default, "Steam"),
        ("ocean", Loc.T("Ocean", "Oceano")),
        ("red-night", Loc.T("Red Night", "Noite Vermelha")),
        ("hot-pink", Loc.T("Hot Pink", "Rosa Choque")),
    ];

    public static AppTheme? Create(string? id)
    {
        AppTheme? theme = id switch { Default => new(), "ocean" => Ocean(), "red-night" => RedNight(), "hot-pink" => HotPink(), _ => null };
        if (theme == null) return null;
        theme.Id = id!; theme.BuiltIn = true; theme.Name = All.First(p => p.Id == id).Name;
        theme.Normalize();
        return theme;
    }

    static Dictionary<NoticeKind, string> Colors(string connected, string disconnected, string low, string critical, string charging, string charged) => new()
    {
        [NoticeKind.Connected] = connected, [NoticeKind.Battery] = connected, [NoticeKind.Disconnected] = disconnected, [NoticeKind.LowBattery] = low,
        [NoticeKind.Turbo] = low, [NoticeKind.CriticalBattery] = critical, [NoticeKind.Charging] = charging, [NoticeKind.Charged] = charged,
    };

    static AppTheme RedNight() => new()
    {
        Colors = Colors("#E5383B", "#8D7577", "#FF8C42", "#FF1F3D", "#FF6B6B", "#A4133C"),
        Notification = new() { Top = "#2B0D12", Bottom = "#0D0607", Text = "#F8ECEC", Border = "#641220", Corners = 6 },
        App = new() { Background = "#0F0708", Panel = "#230C10", Border = "#641220", Accent = "#E5383B", Text = "#F8ECEC", Muted = "#B79496", Highlight = "#FF8C42", Success = "#FF6B6B" },
    };

    static AppTheme HotPink() => new()
    {
        Colors = Colors("#E0116F", "#A97C93", "#C2570A", "#C1121F", "#8E2DE2", "#B5179E"),
        Notification = new() { Top = "#FFF0F7", Bottom = "#FFC2DD", Text = "#5C1138", Border = "#FF7AB6", Corners = 18 },
        App = new() { Background = "#FFE3F0", Panel = "#FFF5FA", Border = "#FF8FC2", Accent = "#D6106A", Text = "#5C1138", Muted = "#8A4A6C", Highlight = "#C2570A", Success = "#8E2DE2" },
    };

    static AppTheme Ocean()
    {
        static LayerSet Layers(double more) => new()
        {
            Back = new() { Image = "sea.png", Transparency = more },
            Middle = new() { Image = "waves.png", Transparency = 0.25 + more / 2 },
            Front = new() { Image = "fish.webp", Transparency = 0.4 + more / 2 },
        };
        var theme = new AppTheme
        {
            Colors = Colors("#7DE2FF", "#9CC3D5", "#FFD166", "#FF6B6B", "#7CFFCB", "#C8FF8C"),
            Notification = new() { Top = "#0B6E99", Bottom = "#05324A", Text = "#FFFFFF", Border = "#3FB8DE", Corners = 12, Layers = Layers(0) },
            App = new() { Background = "#04283C", Panel = "#083F5C", Border = "#1E7FA6", Accent = "#7DE2FF", Text = "#FFFFFF", Muted = "#B5DDEC", Highlight = "#FFD166", Success = "#7CFFCB", Layers = Layers(0.55) },
        };
        foreach (string name in new[] { "sea.png", "waves.png", "fish.webp" })
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("theme.ocean." + name);
            if (stream == null) continue;
            using var memory = new MemoryStream(); stream.CopyTo(memory);
            theme.Files[name] = memory.ToArray();
        }
        return theme;
    }
}
