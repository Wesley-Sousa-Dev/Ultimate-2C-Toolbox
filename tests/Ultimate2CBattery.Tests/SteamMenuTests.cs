using Ultimate2CBattery;

static class SteamMenuTests
{
    /// <summary>Lines in the format of the real logs.</summary>
    public static void Run()
    {
        var m = new SteamMenuState();
        m.Renderer("Thu Jan 01 12:00:00 2026 UTC - Showing overlay and saving cursor show count: 0"); Check.Equal("overlay opens", m.Open, true);
        m.Renderer("Thu Jan 01 12:00:08 2026 UTC - Hiding overlay and restoring cursor show count: 0"); Check.Equal("overlay closes", m.Open, false);
        m.WebHelper("[2026-01-01 12:00:00] MainMenu_uid36-'MainMenu_u': WasHidden 0: (0, 0) 341x1081"); Check.Equal("Big Picture menu opens", m.Open, true);
        m.WebHelper("[2026-01-01 12:00:02] MainMenu_uid36-'MainMenu_u': WasHidden 1: (0, 0) 341x1081"); Check.Equal("Big Picture menu closes", m.Open, false);
    }

    /// <summary>Replays real logs: prints the timeline and checks that nothing ends up stuck open.</summary>
    public static void Replay(string folder)
    {
        foreach (var (file, web) in new[] { ("gameoverlay_renderer.txt", false), ("webhelper.txt", true) })
        {
            using var f = new StreamReader(new FileStream(Path.Combine(folder, file), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            var s = new SteamMenuState();
            bool was = false; int opens = 0;
            while (f.ReadLine() is { } line)
            {
                if (web) s.WebHelper(line); else s.Renderer(line);
                if (s.Open == was) continue;
                was = s.Open;
                if (was) opens++;
                Console.WriteLine($"  {(web ? "web " : "game")} {(was ? "OPENED" : "closed")} {line[..Math.Min(95, line.Length)]}");
            }
            Check.Equal($"{file} ends closed ({opens} openings)", s.Open, false);
        }
    }
}
