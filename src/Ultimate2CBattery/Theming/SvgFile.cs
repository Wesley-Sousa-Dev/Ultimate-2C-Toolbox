using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Ultimate2CBattery;

/// <summary>
/// An SVG is a web page in disguise: it can carry programs and fetch things from the internet. This keeps only the drawing and
/// its animations. What comes out still goes through a locked browser (see SvgPainter) and is stored as plain images, so an SVG
/// never ends up inside a theme.
/// </summary>
public sealed class SvgFile
{
    public const int MaxBytes = 8 << 20;
    const int MaxElements = 20_000, MaxDepth = 100;
    const double MaxSeconds = 10;

    public required string Markup { get; init; }
    public double Width { get; init; }
    public double Height { get; init; }
    /// <summary>How long until the animation repeats; 0 for a still drawing.</summary>
    public double Seconds { get; init; }
    /// <summary>Animations that repeat are captured from the second round on, when all of them have started.</summary>
    public bool Loops { get; init; }
    /// <summary>There were programs or links to other places inside. They are not in Markup.</summary>
    public bool Unsafe { get; init; }

    static readonly HashSet<string> Forbidden = new(StringComparer.OrdinalIgnoreCase) { "script", "foreignObject", "iframe", "object", "embed", "audio", "video", "canvas", "link", "meta", "base", "handler", "listener" };

    public static SvgFile Read(Stream stream)
    {
        XDocument xml;
        try
        {
            // No external files and no entities: those are how an XML reads files from the PC or grows without end.
            using var reader = XmlReader.Create(stream, new() { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = MaxBytes, MaxCharactersFromEntities = 1024, IgnoreComments = true, IgnoreProcessingInstructions = true });
            var depth = new DepthGuard(reader);
            depth.Check();
            stream.Position = 0;
            using var again = XmlReader.Create(stream, reader.Settings);
            xml = XDocument.Load(again);
        }
        catch (XmlException) { throw Bad(); }
        if (xml.Root is not { } root || root.Name.LocalName != "svg") throw Bad();

        bool found = root.Descendants().Any(e => e.Name.LocalName.ToLowerInvariant() is "script" or "handler" or "listener" or "iframe" or "object" or "embed");
        root.Descendants().Where(e => Forbidden.Contains(e.Name.LocalName)).ToList().ForEach(e => { if (e.Parent != null) e.Remove(); });
        foreach (var e in root.DescendantsAndSelf().ToList())
        {
            foreach (var a in e.Attributes().ToList())
            {
                string name = a.Name.LocalName, value = a.Value.Trim();
                if (name.StartsWith("on", StringComparison.OrdinalIgnoreCase)) { a.Remove(); found = true; }
                else if (name is "href" or "src") { if (!value.StartsWith('#') && !Regex.IsMatch(value, "^data:image/(png|jpeg|jpg|gif|webp);base64,", RegexOptions.IgnoreCase)) { a.Remove(); found |= e.Name.LocalName != "a" || value.StartsWith("javascript", StringComparison.OrdinalIgnoreCase); } }
                else if (name == "attributeName" && value.EndsWith("href", StringComparison.OrdinalIgnoreCase)) { a.Value = "none"; }
                else if (!a.IsNamespaceDeclaration && (value.Contains('\\') || value.Contains("url(", StringComparison.OrdinalIgnoreCase))) a.Value = Style(a.Value, ref found);
            }
            if (e.Name.LocalName == "style") e.Value = Style(e.Value, ref found);
        }

        var (w, h) = Size(root);
        root.SetAttributeValue("viewBox", root.Attribute("viewBox")?.Value ?? FormattableString.Invariant($"0 0 {w} {h}"));
        root.SetAttributeValue("width", "100%"); root.SetAttributeValue("height", "100%");
        string markup = root.ToString(SaveOptions.DisableFormatting);
        return new() { Markup = markup, Width = w, Height = h, Seconds = Period(root, markup), Loops = Regex.IsMatch(markup, @"indefinite|\binfinite\b"), Unsafe = found };
    }

    static ThemeException Bad() => new(Loc.T("This SVG could not be read.", "Não foi possível ler este SVG."));

    /// <summary>Goes through the file once without keeping it, to refuse the ones made to exhaust the PC.</summary>
    sealed class DepthGuard(XmlReader reader)
    {
        public void Check()
        {
            int elements = 0;
            while (reader.Read())
                if (reader.Depth > MaxDepth || (reader.NodeType == XmlNodeType.Element && ++elements > MaxElements))
                    throw new ThemeException(Loc.T("This SVG is too complex.", "Este SVG é complexo demais."));
        }
    }

    static string Style(string css, ref bool found)
    {
        // Escapes could hide what comes next: u\72l( is url(
        css = Regex.Replace(css, @"\\([0-9a-fA-F]{1,6})\s?", m => Convert.ToInt32(m.Groups[1].Value, 16) is var c and >= 32 and < 127 ? ((char)c).ToString() : "").Replace("\\", "");
        string safe = Regex.Replace(css, @"@import[^;]*(;|$)", "", RegexOptions.IgnoreCase);
        safe = Regex.Replace(safe, @"url\(\s*(?!['""]?\s*(#|data:image/(png|jpeg|jpg|gif|webp);))[^)]*\)?", "none", RegexOptions.IgnoreCase);
        found |= safe != css;
        return safe;
    }

    static (double, double) Size(XElement root)
    {
        static double Number(string? s) => double.TryParse(Regex.Match(s ?? "", @"^\s*[\d.]+(?!\s*%)\s*(px)?\s*$").Value.Replace("px", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0;
        double w = Number(root.Attribute("width")?.Value), h = Number(root.Attribute("height")?.Value);
        var box = Regex.Split(root.Attribute("viewBox")?.Value.Trim() ?? "", @"[\s,]+");
        if ((w <= 0 || h <= 0) && box.Length == 4) (w, h) = (Number(box[2]), Number(box[3]));
        if (w <= 0 || h <= 0) (w, h) = (300, 150); // what browsers do
        double ratio = Math.Clamp(w / h, 0.05, 20);
        return (h * ratio, h);
    }

    /// <summary>The smallest time in which every animation comes back to its start, up to a limit.</summary>
    static double Period(XElement root, string markup)
    {
        static double Seconds(string number, string unit) => double.Parse(number, CultureInfo.InvariantCulture) * (unit == "ms" ? 0.001 : unit == "min" ? 60 : 1);
        var times = new List<double>();
        foreach (var e in root.Descendants().Where(e => e.Name.LocalName is "animate" or "animateTransform" or "animateMotion" or "set" or "animateColor"))
        {
            string text = (e.Attribute("dur")?.Value ?? "").Trim();
            if (Regex.Match(text, @"^(\d+\.?\d*|\.\d+)(ms|s|min)?$") is { Success: true } m) times.Add(Seconds(m.Groups[1].Value, m.Groups[2].Value));
            else if (Regex.Match(text, @"^(?:(\d+):)?(\d+):(\d+\.?\d*)$") is { Success: true } c) times.Add(Seconds(c.Groups[3].Value, "s") + 60 * Seconds(c.Groups[2].Value, "s"));
        }
        if (markup.Contains("@keyframes"))
            foreach (Match m in Regex.Matches(markup, @"animation(?:-duration)?\s*:[^;}""']*?(\d+\.?\d*|\.\d+)(ms|s)\b")) times.Add(Seconds(m.Groups[1].Value, m.Groups[2].Value));
        var tenths = times.Select(t => (int)Math.Round(t * 10)).Where(t => t > 0).Distinct().ToList();
        if (tenths.Count == 0) return 0;
        static long Gcd(long a, long b) => b == 0 ? a : Gcd(b, a % b);
        long all = 1;
        foreach (int t in tenths) { all = all / Gcd(all, t) * t; if (all > MaxSeconds * 10) return Math.Min(MaxSeconds, tenths.Max() / 10.0); }
        return all / 10.0;
    }
}
