using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Ultimate2CBattery;

/// <summary>
/// Checks a theme that came from someone else before anything in it is used. Nothing is extracted: the files are read in memory,
/// with limits, and anything that is not part of a theme makes the whole file be refused.
/// </summary>
public static class ThemePackage
{
    public const int MaxFile = 64 << 20, MaxEntries = 200, MaxIndex = 256 << 10;
    const string Json = "theme.json";
    static readonly HashSet<string> Ignored = new(StringComparer.OrdinalIgnoreCase) { ".txt", ".md", ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp" };
    static readonly HashSet<string> Leftovers = new(StringComparer.OrdinalIgnoreCase) { ".DS_Store", "Thumbs.db", "desktop.ini" };

    public static (string Json, Dictionary<string, byte[]> Images) Read(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > MaxFile) throw Bomb();
        CheckIndex(file);
        try
        {
            using var zip = new ZipArchive(file, ZipArchiveMode.Read);
            var entries = zip.Entries;
            if (entries.Count > MaxEntries) throw Bomb();
            long declared = 0;
            foreach (var e in entries)
            {
                if (e.IsEncrypted) throw new ThemeException(Loc.T("This theme is locked with a password, which also hides it from the antivirus. It was not imported.", "Este tema está trancado com senha, o que também o esconde do antivírus. Ele não foi importado."));
                if ((declared += e.Length) > ThemeStore.MaxTotal + ThemeStore.MaxJson) throw Bomb();
                string name = Full(e);
                if (name.StartsWith('/') || name.Contains(':') || name.Split('/').Contains("..")) throw new ThemeException(Loc.T($"\"{Show(name)}\" tries to leave the folder of the theme. This file may be a trap and was not imported.", $"\"{Show(name)}\" tenta sair da pasta do tema. Este arquivo pode ser uma armadilha e não foi importado."));
            }

            var useful = entries.Where(e => e.Name != "" && !Full(e).StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase) && !Leftovers.Contains(e.Name)).ToList();
            var json = useful.Where(e => e.Name.Equals(Json, StringComparison.OrdinalIgnoreCase)).MinBy(e => e.FullName.Length)
                ?? throw new ThemeException(Loc.T("This file is not a theme: there is no theme.json inside.", "Este arquivo não é um tema: não há um theme.json dentro dele."));
            string assets = Full(json)[..^json.Name.Length] + "assets/";
            var images = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            long total = 0;
            foreach (var e in useful)
            {
                if (e == json) continue;
                string name = Full(e), extension = Path.GetExtension(e.Name);
                if (extension.Equals(".svg", StringComparison.OrdinalIgnoreCase) || extension.Equals(".svgz", StringComparison.OrdinalIgnoreCase))
                    throw new ThemeException(Loc.T($"\"{Show(e.Name)}\" is an SVG, which can carry programs. A theme only has finished images, so this one was not imported. Whoever made it can add the SVG in the app and export the theme again.", $"\"{Show(e.Name)}\" é um SVG, que pode carregar programas. Um tema só tem imagens prontas, então este não foi importado. Quem fez pode adicionar o SVG pelo programa e exportar o tema de novo."));
                if (!name.StartsWith(assets, StringComparison.OrdinalIgnoreCase) || name.Length != assets.Length + e.Name.Length)
                {
                    if (Ignored.Contains(extension)) continue; // a note or a picture of the theme: not read
                    throw Strange(e.Name);
                }
                using var stream = e.Open();
                byte[] data = ThemeStore.ReadLimited(stream, ThemeStore.MaxImage, Show(e.Name));
                if ((total += data.Length) > ThemeStore.MaxTotal) throw Bomb();
                if (!ThemeStore.IsImage(data)) throw Strange(e.Name);
                images.TryAdd(e.Name, data);
            }
            if (images.Values.Count(ThemeStore.Moves) > ThemeStore.MaxAnimated) throw ThemeStore.TooManyAnimations();
            using var text = json.Open();
            return (Encoding.UTF8.GetString(ThemeStore.ReadLimited(text, ThemeStore.MaxJson, Json)).TrimStart('\uFEFF'), images);
        }
        catch (Exception e) when (e is InvalidDataException or NotSupportedException or EndOfStreamException) { throw Invalid(); }
    }

    static string Full(ZipArchiveEntry e) => e.FullName.Replace('\\', '/');

    static ThemeException Invalid() => new(Loc.T("This file is not a valid theme.", "Este arquivo não é um tema válido."));

    static ThemeException Bomb() => new(Loc.T("This file unpacks to far more than a theme needs. It may be a zip bomb, made to freeze the PC, and was not imported.", "Este arquivo descompacta muito mais do que um tema precisa. Pode ser uma zip bomb, feita para travar o PC, e não foi importado."));

    static ThemeException Strange(string name) => new(Loc.T($"\"{Show(name)}\" is not an image and is not part of a theme. This file may be a trap and was not imported.", $"\"{Show(name)}\" não é uma imagem e não faz parte de um tema. Este arquivo pode ser uma armadilha e não foi importado."));

    /// <summary>For messages: short, and without invisible characters that could disguise the name.</summary>
    static string Show(string name)
    {
        string clean = string.Concat(name.Where(c => char.GetUnicodeCategory(c) is not (UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)));
        return clean.Length > 60 ? "…" + clean[^60..] : clean;
    }

    /// <summary>
    /// The list of files at the end of a zip, checked before the zip is opened: a small file can list millions of names. Real
    /// themes never need the large format (Zip64), so it is refused.
    /// </summary>
    static void CheckIndex(Stream file)
    {
        const int Size = 22;
        var tail = new byte[Math.Min(file.Length, Size + ushort.MaxValue)];
        file.Position = file.Length - tail.Length;
        file.ReadExactly(tail);
        file.Position = 0;
        int at = tail.AsSpan().LastIndexOf("PK\u0005\u0006"u8);
        if (at < 0 || at + Size > tail.Length) throw Invalid();
        ushort count = BinaryPrimitives.ReadUInt16LittleEndian(tail.AsSpan(at + 10));
        uint start = BinaryPrimitives.ReadUInt32LittleEndian(tail.AsSpan(at + 16));
        long end = file.Length - tail.Length + at;
        if (count > MaxEntries || start > end || end - start > MaxIndex) throw Bomb();
    }
}
