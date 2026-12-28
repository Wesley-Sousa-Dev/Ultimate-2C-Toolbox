using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace Ultimate2CBattery;

/// <summary>
/// Themes on disk. Each one is a folder with theme.json and an "assets" folder with its images; the exported file is a zip of
/// that same folder. Themes come from other people, so names, types and sizes are checked, and no path from a file is used.
/// </summary>
public sealed class ThemeStore(string root)
{
    public const int MaxImage = 15 << 20, MaxTotal = 60 << 20, MaxJson = 1 << 20;
    const string Json = "theme.json", Assets = "assets";

    public string Root => root;

    /// <summary>Id and name of every theme: the built-in ones first.</summary>
    public List<(string Id, string Name, bool BuiltIn)> List()
    {
        var all = ThemePresets.All.Select(p => (p.Id, p.Name, true)).ToList();
        if (!Directory.Exists(root)) return all;
        var mine = new List<(string, string, bool)>();
        foreach (string folder in Directory.GetDirectories(root))
        {
            string file = Path.Combine(folder, Json);
            if (Path.GetFileName(folder).StartsWith('.') || !File.Exists(file)) continue;
            try { mine.Add((Path.GetFileName(folder), AppTheme.FromJson(ReadJson(file)).Name, false)); }
            catch (Exception e) when (e is ThemeException or IOException or UnauthorizedAccessException) { } // not a theme this version can read
        }
        return [.. all, .. mine.OrderBy(m => m.Item2, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>Never fails: a theme that is gone or damaged becomes the default one.</summary>
    public AppTheme Load(string? id)
    {
        if (ThemePresets.Create(id) is { } preset) return preset;
        try
        {
            if (id != null && id == Path.GetFileName(id) && File.Exists(Path.Combine(root, id, Json))) return Read(id);
        }
        catch (Exception e) when (e is ThemeException or IOException or UnauthorizedAccessException) { }
        return ThemePresets.Create(ThemePresets.Default)!;
    }

    AppTheme Read(string id)
    {
        string folder = Path.Combine(root, id), assets = Path.Combine(folder, Assets);
        var files = Directory.Exists(assets) ? Directory.GetFiles(assets).ToDictionary(f => Path.GetFileName(f), f => (Func<Stream>)(() => File.OpenRead(f)), StringComparer.OrdinalIgnoreCase) : [];
        return Build(ReadJson(Path.Combine(folder, Json)), files, id);
    }

    static string ReadJson(string file)
    {
        using var f = File.OpenRead(file);
        return Encoding.UTF8.GetString(ReadLimited(f, MaxJson, Json)).TrimStart('\uFEFF');
    }

    static AppTheme Build(string json, Dictionary<string, Func<Stream>> available, string id)
    {
        var theme = AppTheme.FromJson(json);
        theme.Id = id;
        int total = 0;
        foreach (var layer in theme.Images)
        {
            if (layer.Image is not { } name) continue;
            if (theme.Files.ContainsKey(name)) continue;
            if (!available.TryGetValue(name, out var open)) { layer.Image = null; continue; }
            using var stream = open();
            byte[] data = ReadLimited(stream, MaxImage, name);
            if (!IsImage(data)) { layer.Image = null; continue; }
            if ((total += data.Length) > MaxTotal) throw new ThemeException(Loc.T("The images of this theme are too large.", "As imagens deste tema são grandes demais."));
            theme.Files[name] = data;
        }
        return theme;
    }

    /// <summary>Counts what is really read: the size declared inside a zip can lie.</summary>
    static byte[] ReadLimited(Stream stream, int limit, string name)
    {
        using var memory = new MemoryStream();
        var buffer = new byte[81920];
        for (int n; (n = stream.Read(buffer)) > 0;)
        {
            if (memory.Length + n > limit) throw new ThemeException(Loc.T($"{name} is too large (the limit is {limit >> 20} MB).", $"{name} é grande demais (o limite é {limit >> 20} MB)."));
            memory.Write(buffer, 0, n);
        }
        return memory.ToArray();
    }

    /// <summary>Recognized by content, not by the name: PNG, JPEG, GIF, BMP and WebP.</summary>
    public static bool IsImage(byte[] d)
    {
        bool Has(int at, string text) => d.Length >= at + text.Length && Encoding.Latin1.GetString(d, at, text.Length) == text;
        return Has(0, "\u0089PNG") || Has(0, "\u00FF\u00D8\u00FF") || Has(0, "GIF8") || Has(0, "BM") || (Has(0, "RIFF") && Has(8, "WEBP"));
    }

    /// <summary>Adds an image from disk to the theme and returns the name it got.</summary>
    public static string AddImage(AppTheme theme, string path)
    {
        using var stream = File.OpenRead(path);
        return AddImage(theme, Path.GetFileName(path), ReadLimited(stream, MaxImage, Path.GetFileName(path)));
    }

    public static string AddImage(AppTheme theme, string path, byte[] data)
    {
        if (!IsImage(data)) throw new ThemeException(Loc.T("This file is not a supported image. Use PNG, JPG, WebP, GIF, BMP or SVG.", "Este arquivo não é uma imagem aceita. Use PNG, JPG, WebP, GIF, BMP ou SVG."));
        if (data.Length > MaxImage) throw new ThemeException(Loc.T("This image is too large.", "Esta imagem é grande demais."));
        foreach (var (known, bytes) in theme.Files) if (bytes.AsSpan().SequenceEqual(data)) return known;
        if (theme.Files.Values.Sum(f => (long)f.Length) + data.Length > MaxTotal) throw new ThemeException(Loc.T("The images of this theme are too large.", "As imagens deste tema são grandes demais."));
        string stem = Slug(Path.GetFileNameWithoutExtension(path)), extension = Slug(Path.GetExtension(path)), name = $"{stem}.{extension}";
        for (int i = 2; theme.Files.ContainsKey(name); i++) name = $"{stem}-{i}.{extension}";
        theme.Files[name] = data;
        return name;
    }

    /// <summary>Writes to a separate folder and then swaps, so a failure never damages the theme that was there.</summary>
    public void Save(AppTheme theme)
    {
        theme.Normalize();
        if (theme.BuiltIn || theme.Id == "") { theme.Id = FreeId(theme.Name); theme.BuiltIn = false; }
        DropUnused(theme);
        string target = Path.Combine(root, theme.Id), fresh = Path.Combine(root, ".new-" + theme.Id), old = Path.Combine(root, ".old-" + theme.Id);
        foreach (string leftover in new[] { fresh, old }) if (Directory.Exists(leftover)) Directory.Delete(leftover, true);
        Directory.CreateDirectory(Path.Combine(fresh, Assets));
        foreach (var (name, data) in theme.Files) File.WriteAllBytes(Path.Combine(fresh, Assets, name), data);
        File.WriteAllText(Path.Combine(fresh, Json), theme.ToJson());
        if (Directory.Exists(target)) Directory.Move(target, old);
        try { Directory.Move(fresh, target); }
        catch (IOException) { if (Directory.Exists(old)) Directory.Move(old, target); throw; }
        if (Directory.Exists(old)) Directory.Delete(old, true);
    }

    static void DropUnused(AppTheme theme)
    {
        var used = theme.Images.Select(i => i.Image).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string name in theme.Files.Keys.Where(k => !used.Contains(k)).ToList()) theme.Files.Remove(name);
    }

    public void Delete(string id)
    {
        if (ThemePresets.Create(id) != null || id != Path.GetFileName(id) || id == "") return;
        string folder = Path.Combine(root, id);
        if (File.Exists(Path.Combine(folder, Json))) Directory.Delete(folder, true);
    }

    public static void Export(AppTheme theme, string path)
    {
        var copy = theme.Clone();
        DropUnused(copy);
        string fresh = path + ".new";
        using (var zip = ZipFile.Open(File.Exists(fresh) ? Remove(fresh) : fresh, ZipArchiveMode.Create))
        {
            void Add(string name, byte[] data) { using var s = zip.CreateEntry(name).Open(); s.Write(data); }
            Add(Json, Encoding.UTF8.GetBytes(copy.ToJson()));
            foreach (var (name, data) in copy.Files) Add($"{Assets}/{name}", data);
        }
        File.Move(fresh, path, overwrite: true);
        static string Remove(string f) { File.Delete(f); return f; }
    }

    /// <summary>Reads an exported theme and saves it here. Accepts a zip with the files at the root or inside one folder.</summary>
    public AppTheme Import(string path)
    {
        AppTheme theme;
        try
        {
            using var zip = ZipFile.OpenRead(path);
            var json = zip.Entries.Where(e => e.Name.Equals(Json, StringComparison.OrdinalIgnoreCase)).MinBy(e => e.FullName.Length)
                ?? throw new ThemeException(Loc.T("This file is not a theme: there is no theme.json inside.", "Este arquivo não é um tema: não há um theme.json dentro dele."));
            string prefix = json.FullName[..^json.Name.Length].Replace('\\', '/') + Assets + "/";
            var images = new Dictionary<string, Func<Stream>>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in zip.Entries)
                if (e.Name != "" && e.FullName.Replace('\\', '/') is { } full && full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && full.Length == prefix.Length + e.Name.Length)
                    images.TryAdd(e.Name, e.Open);
            using var stream = json.Open();
            theme = Build(Encoding.UTF8.GetString(ReadLimited(stream, MaxJson, Json)).TrimStart('\uFEFF'), images, "");
        }
        catch (InvalidDataException) { throw new ThemeException(Loc.T("This file is not a valid theme.", "Este arquivo não é um tema válido.")); }

        // The names inside are only labels until here: on disk every image gets a safe name.
        var renamed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, data) in theme.Files)
        {
            string stem = Slug(Path.GetFileNameWithoutExtension(name)), extension = Slug(Path.GetExtension(name)), safe = $"{stem}.{extension}";
            for (int i = 2; files.ContainsKey(safe); i++) safe = $"{stem}-{i}.{extension}";
            renamed[name] = safe; files[safe] = data;
        }
        foreach (var layer in theme.Images) if (layer.Image is { } n) layer.Image = renamed[n];
        theme.Files = files;
        theme.Name = FreeName(theme.Name);
        Save(theme);
        return theme;
    }

    public string FreeName(string name)
    {
        var taken = List().Select(t => t.Name).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        string free = name;
        for (int i = 2; taken.Contains(free); i++) free = $"{name} ({i})";
        return free;
    }

    string FreeId(string name)
    {
        string slug = Slug(name), id = slug;
        for (int i = 2; Directory.Exists(Path.Combine(root, id)) || ThemePresets.Create(id) != null; i++) id = $"{slug}-{i}";
        return id;
    }

    /// <summary>Plain lowercase letters, digits and dashes: safe as a file name anywhere.</summary>
    public static string Slug(string text)
    {
        string plain = string.Concat(text.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)).ToLowerInvariant();
        string slug = Regex.Replace(plain, "[^a-z0-9]+", "-").Trim('-');
        if (slug.Length > 40) slug = slug[..40].Trim('-');
        return slug == "" || Regex.IsMatch(slug, @"^(con|prn|aux|nul|com\d|lpt\d)$") ? ("theme-" + slug).TrimEnd('-') : slug;
    }
}
