using Ultimate2CBattery;

static class SteamMenuTests
{
    /// <summary>Lines in the format of the real logs.</summary>
    public static void Run()
    {
        var m = new SteamMenuState();
        m.Renderer("Thu Jan 01 12:00:00 2026 UTC - Showing overlay and saving cursor show count: 0"); Check.Equal("overlay opens", m.Open, true);
        m.Renderer("Thu Jan 01 12:00:08 2026 UTC - Hiding overlay and restoring cursor show count: 0"); Check.Equal("overlay closes", m.Open, false);
        BigPicture();
        Tail();
    }

    static void BigPicture()
    {
        const string Now = "[2026-01-01 12:00:00] ", Shared = Now + "SP Shared JS Context-'SharedJSCo': ";
        var m = new SteamMenuState();
        void Show(string menu, int width, bool shown) => m.WebHelper($"{Now}{menu}-'MainMenu_u': WasHidden {(shown ? 0 : 1)}: (0, 0) {width}x1081");

        // Big Picture itself, with no game.
        m.WebHelper(Now + "SP BPM_uid0: AfterCreated handle:5570569 type:3: (0, 0) 1600x1000");
        m.WebHelper(Shared + "CreatingViewPopup 9 name:MainMenu_uid85 browser:65536 popup:5570569 type:6: url:about:blank?browserviewpopup=1&requestid=9&parentpopup=85");
        Show("MainMenu_uid85", 341, true); Check.Equal("Home in Big Picture, no game: ignored", m.Open, false);
        Show("MainMenu_uid85", 341, false);
        Show("MainMenu_uid85", 1922, true); Check.Equal("Big Picture menu as wide as the screen: still ignored", m.Open, false);
        Show("MainMenu_uid85", 1922, false);

        // A game starts: Steam creates its overlay and the menus inside it.
        m.WebHelper(Now + "gamepadoverlay_uid21668: AfterCreated handle:5898246 type:0: (0, 0) 0x0");
        m.WebHelper(Shared + "CreatingViewPopup 13 name:MainMenu_uid90 browser:5832709 popup:5898246 type:0: url:about:blank?browserviewpopup=1&requestid=13&parentpopup=90");
        m.WebHelper(Shared + "CreatingViewPopup 14 name:QuickAccess_uid90 browser:5832709 popup:5898246 type:0: url:about:blank?browserviewpopup=1&requestid=14&parentpopup=90");
        m.WebHelper(Now + "MainMenu_uid90: WasHidden 1: (0, 0) 0x0"); Check.Equal("game started, menu still closed", m.Open, false);
        m.WebHelper(Now + "gamepadoverlay_uid21668-'SP Overlay': WasHidden 0: (0, 0) 1920x1081"); Check.Equal("overlay drawn without the menu (a Steam notification): ignored", m.Open, false);
        Show("MainMenu_uid90", 1920, true); Check.Equal("Home in a game: opens", m.Open, true);
        Check.Equal("knows which game", string.Join(",", m.OpenGames), "21668");
        Show("MainMenu_uid85", 341, true); Show("MainMenu_uid85", 341, false); Check.Equal("Big Picture menu does not close the one in the game", m.Open, true);
        Show("MainMenu_uid90", 1920, false); Check.Equal("menu in the game closes", m.Open, false);
        m.WebHelper(Now + "QuickAccess_uid90-'QuickAcces': WasHidden 0: (0, 0) 1920x1081"); Check.Equal("quick access in a game: opens", m.Open, true);
        m.CloseGame(1); Check.Equal("another game closed: stays", m.Open, true);
        m.CloseGame(21668); Check.Equal("game killed with the menu open: closes", m.Open, false);

        // After Steam restarts the same names can belong to something else.
        m.WebHelper(Now + "Startup - webhelper launched pid: 1 commandline: x");
        Show("MainMenu_uid90", 1920, true); Check.Equal("nothing is carried over a Steam restart", m.Open, false);
    }

    static void Tail()
    {
        string file = Path.Combine(Path.GetTempPath(), $"u2c-{Guid.NewGuid():N}.txt");
        try
        {
            var lines = new List<string>();
            int resets = 0;
            File.WriteAllText(file, "one\r\ntwo\r\n");
            var tail = new LogTail(file, lines.Add, () => resets++);
            tail.CatchUp(); Check.Equal("log: reads what was already there", string.Join(",", lines), "one,two");
            File.AppendAllText(file, "thr"); tail.Poll(); File.AppendAllText(file, "ee\r\n"); tail.Poll();
            Check.Equal("log: joins a line written in two parts", string.Join(",", lines), "one,two,three");
            File.WriteAllText(file, "new\r\n"); tail.Poll();
            Check.Equal("log: starts over when recreated", $"{lines[^1]} {resets}", "new 1");
        }
        finally { File.Delete(file); }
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
            // A game closed with the menu open logs no closing: like the app, look at the processes.
            if (s.Open && System.Diagnostics.Process.GetProcessesByName("gameoverlayui64").Length == 0) { s.ResetOverlay(); foreach (int pid in s.OpenGames) s.CloseGame(pid); }
            Check.Equal($"{file} ends closed ({opens} openings)", s.Open, false);
        }
    }
}
