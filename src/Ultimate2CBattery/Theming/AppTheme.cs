using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Ultimate2CBattery;

/// <summary>Cover: fills everything, cropping. Contain: shows the whole image. Stretch: fills by distorting.</summary>
public enum ImageFit { Cover, Contain, Stretch }

/// <summary>One of the three images. Transparency and blur go from 0 to 1; vividness from 0 (gray) to 2; X and Y from -1 to 1.</summary>
public sealed class ImageLayer
{
    /// <summary>File name inside the "assets" folder of the theme.</summary>
    public string? Image { get; set; }
    public double Transparency { get; set; }
    public double Blur { get; set; }
    public double Vividness { get; set; } = 1;
    public double Zoom { get; set; } = 1;
    public double X { get; set; }
    public double Y { get; set; }
    public ImageFit Fit { get; set; }
}

public sealed class LayerSet
{
    public ImageLayer Back { get; set; } = new();
    public ImageLayer Middle { get; set; } = new();
    public ImageLayer Front { get; set; } = new();
    [JsonIgnore] public ImageLayer[] All => [Back, Middle, Front];
}

/// <summary>The look of a notification. The color that depends on the situation is in <see cref="AppTheme.Colors"/>.</summary>
public sealed class NoticeStyle
{
    public string Top { get; set; } = "#1B2838";
    public string Bottom { get; set; } = "#171A21";
    public string Text { get; set; } = "#F2F5F8";
    public string Border { get; set; } = "#2A475E";
    public double Transparency { get; set; }
    public double Corners { get; set; } = 4;
    public LayerSet Layers { get; set; } = new();
}

/// <summary>The look of the L4 and R4 window.</summary>
public sealed class AppStyle
{
    public string Background { get; set; } = "#171A21";
    public string Panel { get; set; } = "#1B2838";
    public string Border { get; set; } = "#2A475E";
    public string Accent { get; set; } = "#66C0F4";
    public string Text { get; set; } = "#F2F5F8";
    public string Muted { get; set; } = "#9DB2C4";
    public string Highlight { get; set; } = "#F5C542";
    public string Success { get; set; } = "#7FD13B";
    /// <summary>Of the background only; the images have their own.</summary>
    public double Transparency { get; set; } = 0.12;
    public double Corners { get; set; } = 14;
    public LayerSet Layers { get; set; } = new();
}

/// <summary>The look of the menu that opens from the icon next to the clock.</summary>
public sealed class MenuStyle
{
    public string Background { get; set; } = "#171A21";
    public string Text { get; set; } = "#F2F5F8";
    public string Muted { get; set; } = "#9DB2C4";
    public string Selected { get; set; } = "#2A475E";
    public string Border { get; set; } = "#2A475E";
    public string Accent { get; set; } = "#66C0F4";
}

/// <summary>A theme: what is written in theme.json, plus its images, kept in memory.</summary>
public sealed class AppTheme
{
    public const int CurrentFormat = 1;

    public int Format { get; set; } = CurrentFormat;
    public string Name { get; set; } = "Steam";
    /// <summary>Color of each situation: side bar, controller and battery level.</summary>
    public Dictionary<NoticeKind, string> Colors { get; set; } = [];
    /// <summary>The look shared by every notification.</summary>
    public NoticeStyle Notification { get; set; } = new();
    /// <summary>Notifications with a look of their own.</summary>
    public Dictionary<NoticeKind, NoticeStyle> Individual { get; set; } = [];
    public AppStyle App { get; set; } = new();
    /// <summary>Missing in themes made before version 2.1, whose menu followed the app colors.</summary>
    public MenuStyle Menu { get; set; } = null!;

    [JsonIgnore] public string Id { get; set; } = "";
    [JsonIgnore] public bool BuiltIn { get; set; }
    [JsonIgnore] public Dictionary<string, byte[]> Files { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public static string DefaultColor(NoticeKind kind) => kind switch
    {
        NoticeKind.Disconnected => "#9DB2C4",
        NoticeKind.LowBattery or NoticeKind.Turbo => "#F5C542",
        NoticeKind.CriticalBattery => "#FF5A4F",
        NoticeKind.Charging or NoticeKind.Charged => "#7FD13B",
        _ => "#66C0F4",
    };

    public string ColorOf(NoticeKind kind) => Colors.TryGetValue(kind, out var c) ? c : DefaultColor(kind);
    public NoticeStyle StyleOf(NoticeKind kind) => Individual.TryGetValue(kind, out var s) ? s : Notification;

    // ------------------------------------------------------------ json

    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DictionaryKeyPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>Reads a theme that may have been written by hand or by someone else: anything missing or invalid becomes the default.</summary>
    public static AppTheme FromJson(string json)
    {
        AppTheme theme;
        try { theme = JsonSerializer.Deserialize<AppTheme>(json, Options) ?? throw new JsonException(); }
        catch (JsonException e) { throw new ThemeException(Loc.T("theme.json is not valid: ", "O theme.json não é válido: ") + e.Message); }
        if (theme.Format > CurrentFormat) throw new ThemeException(Loc.T("This theme was made in a newer version of the app. Update the app to use it.", "Este tema foi feito em uma versão mais nova do programa. Atualize o programa para usá-lo."));
        theme.Normalize();
        return theme;
    }

    public AppTheme Clone()
    {
        var copy = FromJson(ToJson());
        copy.Id = Id; copy.BuiltIn = BuiltIn; copy.Files = new(Files, StringComparer.OrdinalIgnoreCase);
        return copy;
    }

    /// <summary>An independent copy, to give one notification its own look.</summary>
    public static NoticeStyle Copy(NoticeStyle style) => JsonSerializer.Deserialize<NoticeStyle>(JsonSerializer.Serialize(style, Options), Options)!;

    // ------------------------------------------------------------ validation

    [JsonIgnore] public IEnumerable<ImageLayer> Images => new[] { Notification.Layers, App.Layers }.Concat(Individual.Values.Select(s => s.Layers)).SelectMany(l => l.All);

    public void Normalize()
    {
        Format = CurrentFormat;
        Name = CleanName(Name);
        Colors = (Colors ?? []).Where(c => Enum.IsDefined(c.Key)).ToDictionary(c => c.Key, c => Color(c.Value, DefaultColor(c.Key)));
        foreach (var kind in Enum.GetValues<NoticeKind>()) Colors.TryAdd(kind, DefaultColor(kind));
        Notification = Fix(Notification);
        Individual = (Individual ?? []).Where(s => Enum.IsDefined(s.Key) && s.Value != null).ToDictionary(s => s.Key, s => Fix(s.Value));

        var a = App ??= new(); var d = new AppStyle();
        a.Background = Color(a.Background, d.Background); a.Panel = Color(a.Panel, d.Panel); a.Border = Color(a.Border, d.Border); a.Accent = Color(a.Accent, d.Accent);
        a.Text = Color(a.Text, d.Text); a.Muted = Color(a.Muted, d.Muted); a.Highlight = Color(a.Highlight, d.Highlight); a.Success = Color(a.Success, d.Success);
        a.Transparency = Math.Clamp(a.Transparency, 0, 0.95); a.Corners = Math.Clamp(a.Corners, 0, 40);
        a.Layers = Fix(a.Layers);

        var m = Menu ??= new() { Background = a.Background, Text = a.Text, Muted = a.Muted, Selected = a.Border, Border = a.Border, Accent = a.Accent };
        var e = new MenuStyle();
        m.Background = Color(m.Background, e.Background); m.Text = Color(m.Text, e.Text); m.Muted = Color(m.Muted, e.Muted);
        m.Selected = Color(m.Selected, e.Selected); m.Border = Color(m.Border, e.Border); m.Accent = Color(m.Accent, e.Accent);
    }

    static NoticeStyle Fix(NoticeStyle? s)
    {
        s ??= new(); var d = new NoticeStyle();
        s.Top = Color(s.Top, d.Top); s.Bottom = Color(s.Bottom, d.Bottom); s.Text = Color(s.Text, d.Text); s.Border = Color(s.Border, d.Border);
        s.Transparency = Math.Clamp(s.Transparency, 0, 1); s.Corners = Math.Clamp(s.Corners, 0, 30);
        s.Layers = Fix(s.Layers);
        return s;
    }

    static LayerSet Fix(LayerSet? l)
    {
        l ??= new(); l.Back ??= new(); l.Middle ??= new(); l.Front ??= new();
        foreach (var i in l.All)
        {
            i.Transparency = Math.Clamp(i.Transparency, 0, 1); i.Blur = Math.Clamp(i.Blur, 0, 1); i.Vividness = Math.Clamp(i.Vividness, 0, 2);
            i.Zoom = Math.Clamp(i.Zoom, 0.1, 5); i.X = Math.Clamp(i.X, -1, 1); i.Y = Math.Clamp(i.Y, -1, 1);
            if (!Enum.IsDefined(i.Fit)) i.Fit = ImageFit.Cover;
        }
        return l;
    }

    static string Color(string? value, string otherwise) => value != null && Regex.IsMatch(value, "^#[0-9A-Fa-f]{6}$") ? value.ToUpperInvariant() : otherwise;

    public static string CleanName(string? name)
    {
        name = Regex.Replace(name ?? "", @"[\p{C}]+", "").Trim();
        return name.Length == 0 ? Loc.T("My theme", "Meu tema") : name.Length > 40 ? name[..40].Trim() : name;
    }
}

/// <summary>A problem with a theme, with a message ready to be shown.</summary>
public sealed class ThemeException(string message) : Exception(message);
