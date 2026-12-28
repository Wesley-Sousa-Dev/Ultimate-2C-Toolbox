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
        Check.Equal("the extension comes from the content", ThemeStore.AddImage(t.Clone(), "x.exe", [.. "GIF89a"u8]), "x.gif");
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
        var imported = store.Import(ThemeStore.Open(zip));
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

        AppTheme Import(string path) => store.Import(ThemeStore.Open(path));
        string Refused(params (string Name, byte[] Data)[] files) => Fails(() => Import(Zip([("theme.json", Json("a.png")), .. files])));

        Check.Equal("path that leaves the theme", (Refused(("assets/../../../evil.png", Png)), Refused(("../evil.png", Png)), Refused(("/evil.png", Png)), Refused(("C:\\evil.png", Png)), Refused(("a\\..\\..\\evil.png", Png))), ("refused", "refused", "refused", "refused", "refused"));
        var t = Import(Zip(("theme.json", Json("../../../evil.png")), ("assets/a.png", Png)));
        Check.Equal("path in theme.json is not followed", (t.Id, t.Files.Count, t.Notification.Layers.Back.Image, Directory.GetFiles(folder, "evil*", SearchOption.AllDirectories).Length), ("evil", 0, (string?)null, 0));
        t = Import(Zip(("My theme/theme.json", Json("CON.png")), ("My theme/assets/CON.png", Png)));
        Check.Equal("theme inside a folder, image with a reserved name", (t.Id, t.Notification.Layers.Back.Image), ("evil-2", "theme-con.png"));
        t = Import(Zip(("theme.json", Json("a.hta")), ("assets/a.hta", [.. "GIF89a<script>"u8]), ("read me.txt", "hi"u8.ToArray()), ("preview.png", "MZ"u8.ToArray()), ("__MACOSX/._x", Png), ("assets/", [])));
        Check.Equal("program that starts like an image gets the extension of an image", (t.Notification.Layers.Back.Image, string.Join(",", Directory.GetFiles(Path.Combine(store.Root, t.Id), "*", SearchOption.AllDirectories).Select(Path.GetFileName).Order())), ("a.gif", "a.gif,theme.json"));
        int before = store.List().Count;
        Check.Equal("programs inside a theme", (Refused(("assets/a.png", "MZ"u8.ToArray())), Refused(("install.exe", "MZ"u8.ToArray())), Refused(("assets/x/run.bat", [1])), Refused(("more.zip", [1]))), ("refused", "refused", "refused", "refused"));
        Check.Equal("svg inside a theme", (Refused(("assets/a.svg", "<svg/>"u8.ToArray())), Refused(("a.SVG", "<svg/>"u8.ToArray())), Refused(("assets/a.png", "<svg onload='x'/>"u8.ToArray()))), ("refused", "refused", "refused"));
        Check.Equal("too many animations", Refused([.. Enumerable.Range(0, ThemeStore.MaxAnimated + 1).Select(i => ($"assets/{i}.gif", "GIF89a"u8.ToArray()))]), "refused");
        Check.Equal("no theme.json", Fails(() => Import(Zip(("a.txt", Png)))), "refused");

        // Zip bombs: one large image, many large ones, thousands of names, and a zip that lies about what it holds.
        byte[] large = [.. Png, .. new byte[ThemeStore.MaxImage]];
        Check.Equal("bomb: huge image", Refused(("assets/a.png", large)), "refused");
        Check.Equal("bomb: many large images", Refused([.. Enumerable.Range(0, 6).Select(i => ($"assets/{i}.png", large[..^100]))]), "refused");
        Check.Equal("bomb: outside the images too", Refused([.. Enumerable.Range(0, 5).Select(i => ($"{i}.txt", large))]), "refused");
        Check.Equal("bomb: thousands of files", Refused([.. Enumerable.Range(0, 5000).Select(i => ($"{i}.txt", Array.Empty<byte>()))]), "refused");
        void Patch(string path, byte[] signature, int offset, byte[] value) { var b = File.ReadAllBytes(path); for (int at = 0; (at = b.AsSpan(at).IndexOf(signature) is var n and >= 0 ? at + n : -1) >= 0; at++) value.CopyTo(b, at + offset); File.WriteAllBytes(path, b); }
        byte[] index = [.. "PK"u8, 1, 2], end = [.. "PK"u8, 5, 6];
        string lies = Zip([("theme.json", Json("0.png")), .. Enumerable.Range(0, 5000).Select(i => ($"{i}.txt", Array.Empty<byte>()))]);
        Patch(lies, end, 10, [2, 0]);
        Check.Equal("bomb: lies about how many files there are", Fails(() => Import(lies)), "refused");
        lies = Zip(("theme.json", Json("a.png")), ("assets/a.png", large));
        Patch(lies, index, 24, [9, 0, 0, 0]);
        Check.Equal("bomb: lies about the size", Fails(() => { var opened = ThemeStore.Open(lies); if (opened.Files.Values.Sum(f => f.Length) < 100) throw new ThemeException("cut at the size it declared"); }), "refused");
        string locked = Zip(("theme.json", Json("a.png"))); Patch(locked, index, 8, [1, 0]);
        Check.Equal("locked with a password", Fails(() => Import(locked)), "refused");
        var random = new Random(5); byte[] good = File.ReadAllBytes(Zip(("theme.json", Json("a.png")), ("assets/a.png", Png))); string damaged = Path.Combine(folder, "damaged.zip"); int calm = 0;
        for (int i = 0; i < 2000; i++)
        {
            var b = (byte[])good.Clone(); for (int k = 0; k < 3; k++) b[random.Next(b.Length)] = (byte)random.Next(256);
            File.WriteAllBytes(damaged, i % 2 == 0 ? b : b[..random.Next(b.Length)]);
            try { ThemeStore.Open(damaged); calm++; } catch (ThemeException) { calm++; }
        }
        Check.Equal("damaged files are refused without crashing", calm, 2000);
        Check.Equal("nothing refused was saved", store.List().Count, before);
        string junk = Path.Combine(folder, "junk.zip"); File.WriteAllText(junk, "junk");
        Check.Equal("not a zip", Fails(() => Import(junk)), "refused");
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
