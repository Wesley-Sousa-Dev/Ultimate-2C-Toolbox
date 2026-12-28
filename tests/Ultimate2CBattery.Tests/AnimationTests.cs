using System.Text;
using Ultimate2CBattery;

static class AnimationTests
{
    public static void Run() { Webp(); Canvas(); Svg(); OldTheme(); }

    static byte[] Still(byte fill, int size) => [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8, .. "VP8L"u8, (byte)size, 0, 0, 0, .. Enumerable.Repeat(fill, size + size % 2)];

    static void Webp()
    {
        byte[] file = WebP.Join(300, 60, [Still(1, 40), Still(2, 33)], 50);
        var (w, h, frames) = WebP.Split(file);
        Check.Equal("animated WebP: size and frames", (WebP.IsAnimated(file), ThemeStore.IsImage(file), w, h, frames.Count, frames[1].Milliseconds, frames[1].Blend), (true, true, 300, 60, 2, 50, false));
        Check.Equal("animated WebP: every frame is a complete file", (WebP.IsAnimated(frames[1].Still), ThemeStore.IsImage(frames[1].Still), frames[1].Still.Count(b => b == 2) >= 33), (false, true, true));
        int ok = 0;
        for (int cut = 31; cut < file.Length; cut++) { WebP.Split(file[..cut]); ok++; }
        var random = new Random(3);
        for (int i = 0; i < 3000; i++)
        {
            var broken = (byte[])file.Clone();
            for (int k = 0; k < 4; k++) broken[random.Next(12, broken.Length)] = (byte)random.Next(256);
            foreach (var f in WebP.Split(broken).Frames) if (f.Width < 1 || f.X + f.Width > 1 << 24 || f.Height < 1) ok = -1;
        }
        Check.Equal("animated WebP: cut or damaged files do not crash", ok, file.Length - 31);
    }

    static void Canvas()
    {
        static byte[] Fill(int n, byte v, byte a) => Enumerable.Range(0, n * 4).Select(i => i % 4 == 3 ? a : v).ToArray();
        var c = new FrameCanvas(4, 1);
        c.Next(Fill(4, 100, 255), 0, 0, 4, 1, true, AfterFrame.Keep);
        Check.Equal("frame over the previous one", string.Join(",", c.Next(Fill(1, 50, 255), 2, 0, 1, 1, true, AfterFrame.Restore).Where((_, i) => i % 4 == 0)), "100,100,50,100");
        Check.Equal("previous frame comes back", string.Join(",", c.Next(Fill(1, 9, 255), 0, 0, 1, 1, true, AfterFrame.Clear).Where((_, i) => i % 4 == 0)), "9,100,100,100");
        Check.Equal("area is cleared after its frame", string.Join(",", c.Next(Fill(1, 0, 0), 3, 0, 1, 1, true, AfterFrame.Keep).Where((_, i) => i % 4 == 3)), "0,255,255,255");
        Check.Equal("half transparent", c.Next(Fill(1, 64, 128), 1, 0, 1, 1, true, AfterFrame.Keep)[4], (byte)114);
        c.Next(Fill(9, 1, 255), -1, -1, 3, 3, true, AfterFrame.Clear); c.Next(Fill(9, 1, 255), 3, 0, 3, 3, false, AfterFrame.Clear);
        Check.Equal("frame outside the canvas", c.Next(Fill(1, 7, 255), 50, 50, 1, 1, true, AfterFrame.Keep).Length, 16);
    }

    static SvgFile Read(string svg) => SvgFile.Read(new MemoryStream(Encoding.UTF8.GetBytes(svg)));
    static string Fails(string svg) { try { Read(svg); return "accepted"; } catch (ThemeException) { return "refused"; } }

    static void Svg()
    {
        const string Ns = "xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink'";
        var s = Read($"""
            <?xml version='1.0'?><!DOCTYPE svg PUBLIC 'x' 'http://evil.test/a.dtd'><svg {Ns} viewBox='0 0 200 100' onload='evil()'>
            <script>evil()</script><style>@import url(http://evil.test/a.css); .a{'{'}fill:url(#g);background:url(http://evil.test/b.png);mask:u\72l(http://evil.test/m){'}'}</style>
            <foreignObject><iframe src='http://evil.test'/></foreignObject><image href='http://evil.test/c.png'/><image xlink:href='file:///C:/x.png'/><image href='data:image/png;base64,AAAA'/>
            <a xlink:href='javascript:evil()'><rect class='a' OnClick='evil()' style='fill:url("//evil.test/d")' width='5' height='5'/></a><use href='#g'/>
            <rect><animate attributeName='x' dur='2s' repeatCount='indefinite'/><animate attributeName='xlink:href' to='javascript:evil()' dur='300ms'/></rect></svg>
            """);
        Check.Equal("svg: programs and the internet are removed", s.Markup.Contains("evil") && s.Markup.Replace("to=\"javascript:evil()\"", "").Contains("evil"), false);
        Check.Equal("svg: says when something was removed", (s.Unsafe, Read($"<svg {Ns}><rect onclick='x()'/></svg>").Unsafe, Read($"<svg {Ns}><image href='https://x.test/a.png'/></svg>").Unsafe, Read($"<svg {Ns}><style>.a{{fill:url(#g)}}</style><a href='https://x.test'><use href='#g' fill='url(#g)'/></a></svg>").Unsafe), (true, true, true, false));
        Check.Equal("svg: the drawing stays", (s.Markup.Contains("url(#g)"), s.Markup.Contains("href=\"#g\""), s.Markup.Contains("data:image/png")), (true, true, true));
        Check.Equal("svg: size and period", (s.Width, s.Height, s.Seconds, s.Loops), (200.0, 100.0, 6.0, true));
        Check.Equal("svg: css animation", Read($"<svg {Ns} width='30px' height='10'><style>@keyframes a{{to{{opacity:0}}}} .b{{animation:a 1.5s infinite}}</style></svg>").Seconds, 1.5);
        Check.Equal("svg: periods that never match use the longest", Read($"<svg {Ns}><set dur='7s'/><set dur='3.1s'/></svg>").Seconds, 7.0);
        Check.Equal("svg: still drawing", Read($"<svg {Ns}><rect/></svg>").Seconds, 0.0);
        Check.Equal("svg: entities that multiply", Fails("<!DOCTYPE svg [<!ENTITY a 'aaaaaaaaaa'><!ENTITY b '&a;&a;&a;&a;&a;&a;&a;&a;'>]><svg xmlns='http://www.w3.org/2000/svg'>&b;</svg>"), "refused");
        Check.Equal("svg: too deep", Fails($"<svg {Ns}>{string.Concat(Enumerable.Repeat("<g>", 5000))}{string.Concat(Enumerable.Repeat("</g>", 5000))}</svg>"), "refused");
        Check.Equal("svg: too many elements", Fails($"<svg {Ns}>{string.Concat(Enumerable.Repeat("<g/>", 30000))}</svg>"), "refused");
        Check.Equal("svg: another kind of file", (Fails("<html/>"), Fails("not xml"), Fails("")), ("refused", "refused", "refused"));
        Check.Equal("svg: not accepted inside a theme", ThemeStore.IsImage(Encoding.UTF8.GetBytes(s.Markup)), false);
    }

    static void OldTheme()
    {
        var t = AppTheme.FromJson("""{ "format": 1, "name": "Old", "app": { "background": "#111111", "border": "#222222", "accent": "#333333" } }""");
        Check.Equal("a theme from 2.0 keeps its menu", (t.Menu.Background, t.Menu.Selected, t.Menu.Accent, t.App.Corners), ("#111111", "#222222", "#333333", 14.0));
    }
}
