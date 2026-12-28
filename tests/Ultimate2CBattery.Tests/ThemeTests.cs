using System.IO.Compression;
using System.Text;
using Ultimate2CBattery;

static class ThemeTests
{
    static readonly byte[] Png = [0x89, .. "PNG"u8, 1, 2, 3];

    public static void Run()
    {
        var folder = Directory.CreateTempSubdirectory("u2c-");
        try { Model(); Store(new(Path.Combine(folder.FullName, "themes")), folder.FullName); Hostile(new(Path.Combine(folder.FullName, "hostile")), folder.FullName); }
        finally { folder.Delete(true); }
        Colors(); Pixels();
    }

    static string Fails(Action action) { try { action(); return "no error"; } catch (ThemeException e) { return e.Message.Length > 0 ? "refused" : "empty"; } }

    static void Model()
    {
        foreach (var (id, name) in ThemePresets.All)
        {
            var p = ThemePresets.Create(id)!;
            Check.Equal($"preset {id}", (p.Name, p.BuiltIn, p.Colors.Count, p.Images.All(i => i.Image == null || p.Files.ContainsKey(i.Image))), (name, true, 8, true));
        }
        var t = new AppTheme { Name = "Test" };
        t.Normalize();
        t.Colors[NoticeKind.LowBattery] = "#123456";
        t.Individual[NoticeKind.Charging] = new() { Top = "#ABCDEF", Layers = new() { Middle = new() { Image = "a.png", Transparency = 0.4, Fit = ImageFit.Contain } } };
        var back = AppTheme.FromJson(t.ToJson());
        Check.Equal("theme.json keeps everything", back.ToJson(), t.ToJson());
        Check.Equal("individual look", (back.StyleOf(NoticeKind.Charging).Top, back.StyleOf(NoticeKind.Battery).Top, back.ColorOf(NoticeKind.LowBattery)), ("#ABCDEF", "#1B2838", "#123456"));
        Check.Equal("readable names in the file", t.ToJson().Contains("\"lowBattery\"") && t.ToJson().Contains("\"transparency\": 0.4") && t.ToJson().Contains("\"contain\""), true);

        var fixedUp = AppTheme.FromJson("""{ "name": "  ", "colors": { "charging": "red" }, "notification": { "top": null, "corners": 900, "transparency": -3, "layers": { "back": null, "front": { "zoom": 99, "x": -7 } } }, "app": null }""");
        Check.Equal("invalid values become valid", (fixedUp.Name, fixedUp.ColorOf(NoticeKind.Charging), fixedUp.Notification.Top, fixedUp.Notification.Corners, fixedUp.Notification.Transparency, fixedUp.Notification.Layers.Front.Zoom, fixedUp.Notification.Layers.Front.X),
            ("My theme", "#7FD13B", "#1B2838", 30.0, 0.0, 5.0, -1.0));
        Check.Equal("not json", Fails(() => AppTheme.FromJson("hello")), "refused");
        Check.Equal("made in a newer version", Fails(() => AppTheme.FromJson("""{ "format": 2 }""")), "refused");
    }

    static void Store(ThemeStore store, string folder)
    {
        string photo = Path.Combine(folder, "Minha Foto Ção.png"), text = Path.Combine(folder, "fake.png");
        File.WriteAllBytes(photo, Png); File.WriteAllText(text, "not an image");
        var t = store.Load("red-night");
        t.Name = store.FreeName("Meu Céu");
        string name = ThemeStore.AddImage(t, photo);
        Check.Equal("image gets a safe name", name, "minha-foto-cao.png");
        Check.Equal("same image twice is kept once", (ThemeStore.AddImage(t, photo), t.Files.Count), (name, 1));
        Check.Equal("text renamed to png", Fails(() => ThemeStore.AddImage(t, text)), "refused");
        t.Notification.Layers.Back.Image = name;
        t.Files["unused.png"] = Png;
        store.Save(t);
        Check.Equal("editing a built-in theme creates a copy", (t.Id, t.BuiltIn, store.Load("red-night").Name), ("meu-ceu", false, "Red Night"));
        Check.Equal("only images in use are saved", string.Join(",", Directory.GetFiles(Path.Combine(store.Root, t.Id, "assets")).Select(Path.GetFileName)), name);

        var loaded = store.Load(t.Id);
        Check.Equal("loads what was saved", (loaded.ToJson(), loaded.Files[name].Length), (t.ToJson(), Png.Length));
        loaded.App.Accent = "#00FF00"; store.Save(loaded);
        Check.Equal("saving again replaces it", (store.Load(t.Id).App.Accent, store.List().Count, Directory.GetDirectories(store.Root).Length), ("#00FF00", 5, 1));

        string zip = Path.Combine(folder, "theme.zip");
        ThemeStore.Export(loaded, zip); ThemeStore.Export(loaded, zip);
        using (var z = ZipFile.OpenRead(zip)) Check.Equal("exported file", string.Join(",", z.Entries.Select(e => e.FullName)), "theme.json,assets/" + name);
        var imported = store.Import(zip);
        Check.Equal("import does not overwrite", (imported.Id, imported.Name, imported.Files.Count, imported.App.Accent), ("meu-ceu-2", "Meu Céu (2)", 1, "#00FF00"));

        store.Delete(imported.Id); store.Delete("steam"); store.Delete(".."); store.Delete("");
        Check.Equal("delete", (store.List().Count, Directory.Exists(store.Root)), (5, true));
        File.WriteAllText(Path.Combine(store.Root, t.Id, "theme.json"), "broken");
        Check.Equal("a damaged theme falls back to the default", (store.Load(t.Id).Id, store.List().Count), ("steam", 4));
        Check.Equal("a missing theme falls back to the default", (store.Load("gone").Id, store.Load(null).Id, store.Load("..").Id), ("steam", "steam", "steam"));
        Check.Equal("file names", (ThemeStore.Slug("CON"), ThemeStore.Slug("???"), ThemeStore.Slug("../../x")), ("theme-con", "theme", "x"));
    }

    /// <summary>Files made to cause harm: nothing may leave the themes folder or exhaust the memory.</summary>
    static void Hostile(ThemeStore store, string folder)
    {
        string Zip(params (string Name, byte[] Data)[] files)
        {
            string path = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".zip");
            using var z = ZipFile.Open(path, ZipArchiveMode.Create);
            foreach (var (n, d) in files) { using var s = z.CreateEntry(n).Open(); s.Write(d); }
            return path;
        }
        static byte[] Json(string image) => Encoding.UTF8.GetBytes($$"""{ "name": "../../evil", "notification": { "layers": { "back": { "image": "{{image}}" } } } }""");

        var t = store.Import(Zip(("theme.json", Json("../../../evil.png")), ("assets/../../../evil.png", Png), ("../evil.png", Png)));
        Check.Equal("paths inside a theme are not followed", (t.Id, t.Files.Count, t.Notification.Layers.Back.Image, Directory.GetFiles(folder, "evil*", SearchOption.AllDirectories).Length), ("evil", 0, (string?)null, 0));
        t = store.Import(Zip(("My theme/theme.json", Json("CON.png")), ("My theme/assets/CON.png", Png)));
        Check.Equal("theme inside a folder, image with a reserved name", (t.Id, t.Notification.Layers.Back.Image), ("evil-2", "theme-con.png"));
        Check.Equal("image that is not one", store.Import(Zip(("theme.json", Json("a.png")), ("assets/a.png", "MZ"u8.ToArray()))).Files.Count, 0);
        Check.Equal("huge image", Fails(() => store.Import(Zip(("theme.json", Json("a.png")), ("assets/a.png", new byte[ThemeStore.MaxImage + 1])))), "refused");
        Check.Equal("no theme.json", Fails(() => store.Import(Zip(("a.txt", Png)))), "refused");
        string junk = Path.Combine(folder, "junk.zip"); File.WriteAllText(junk, "junk");
        Check.Equal("not a zip", Fails(() => store.Import(junk)), "refused");
    }

    static void Colors()
    {
        Check.Equal("colors typed by hand", (ColorMath.Parse("ff00aa"), ColorMath.Parse(" #F0A "), ColorMath.Parse("#12"), ColorMath.Parse("zzzzzz")), ("#FF00AA", "#FF00AA", (string?)null, (string?)null));
        Check.Equal("known colors", (ColorMath.FromHsv(0, 1, 1), ColorMath.FromHsv(120, 1, 1), ColorMath.FromHsv(240, 1, 1), ColorMath.FromHsv(0, 0, 1), ColorMath.FromHsv(60, 1, 0.5)), ("#FF0000", "#00FF00", "#0000FF", "#FFFFFF", "#808000"));
        var random = new Random(1);
        int wrong = 0;
        for (int i = 0; i < 20000; i++)
        {
            string hex = $"#{random.Next(1 << 24):X6}"; var (h, s, v) = ColorMath.ToHsv(hex);
            if (ColorMath.FromHsv(h, s, v) != hex) wrong++;
        }
        Check.Equal("color to hue and back", wrong, 0);
    }

    static void Pixels()
    {
        byte[] p = [10, 100, 200, 255, 10, 20, 40, 50];
        var gray = (byte[])p.Clone(); PixelEffects.Vividness(gray, 0);
        Check.Equal("no vividness is gray", (gray[0] == gray[1] && gray[1] == gray[2], gray[3], gray[7]), (true, (byte)255, (byte)50));
        var strong = (byte[])p.Clone(); PixelEffects.Vividness(strong, 2);
        Check.Equal("more vividness stays within alpha", (strong[2], strong[6] <= 50), ((byte)255, true));
        var flat = Enumerable.Repeat((byte)77, 40 * 20 * 4).ToArray();
        Check.Equal("blur keeps a flat color, up to the edges", PixelEffects.Blur(flat, 40, 20, 6).All(b => b == 77), true);
        var dot = new byte[41 * 41 * 4]; dot[(20 * 41 + 20) * 4] = 255;
        var spread = PixelEffects.Blur(dot, 41, 41, 1);
        Check.Equal("blur spreads evenly and keeps the original", (spread[(20 * 41 + 19) * 4] == spread[(20 * 41 + 21) * 4], spread[(19 * 41 + 20) * 4] == spread[(20 * 41 + 19) * 4], spread[(20 * 41 + 19) * 4] > 0, dot[(20 * 41 + 20) * 4]), (true, true, true, (byte)255));
    }
}
