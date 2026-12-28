using System.Text.RegularExpressions;

namespace Ultimate2CBattery;

/// <summary>
/// Real state of the Steam menu inside a game, taken from the logs Steam itself writes (read-only, no injection):
///  - gameoverlay_renderer.txt: "Showing overlay" / "Hiding overlay" (the Shift+Tab overlay);
///  - webhelper.txt: every Steam view, when it is created and when it is shown or hidden (Big Picture).
///
/// Big Picture has two menus with the same name, MainMenu_uidN: its own side menu and the one opened over a game. What tells
/// them apart is the parent window. The one in the game belongs to gamepadoverlay_uidPID, which only exists while a game is
/// running (PID is the overlay process of that game); the other one belongs to "SP BPM". So Home used to move around Big
/// Picture is ignored. The size is not a safe clue: the side menu can be as wide as the screen.
///
/// This is not an official API: if Steam changes the texts the feature stops showing up, but nothing gets stuck on screen.
/// Because it reads the state, it works with whatever shortcut is configured in Steam.
/// </summary>
public sealed class SteamMenuState
{
    static readonly Regex Overlay = new(@"\] gamepadoverlay_uid(\d+)\S*: AfterCreated handle:(\d+)", RegexOptions.Compiled);
    static readonly Regex Child = new(@"CreatingViewPopup \d+ name:((?:MainMenu|QuickAccess)_uid\d+) .*?\bpopup:(\d+)", RegexOptions.Compiled);
    static readonly Regex View = new(@"\] ((?:MainMenu|QuickAccess)_uid\d+)\S*: WasHidden ([01]): \(\S+ \S+\) (\d+)x(\d+)", RegexOptions.Compiled);

    readonly Dictionary<string, int> overlays = []; // window handle of each game overlay -> PID
    readonly Dictionary<string, int> gameMenus = []; // menu that belongs to a game overlay -> PID
    readonly HashSet<string> visible = [];
    bool overlay;

    public bool Open => overlay || visible.Count > 0;

    /// <summary>Overlay processes of the games whose Big Picture menu is open.</summary>
    public IEnumerable<int> OpenGames => visible.Select(v => gameMenus[v]).Distinct().ToList();

    public void Renderer(string line)
    {
        if (line.Contains("Showing overlay")) overlay = true;
        else if (line.Contains("Hiding overlay") || line.Contains("GameOverlayRenderer.dll detaching") || line.Contains("dll attach")) overlay = false;
    }

    public void WebHelper(string line)
    {
        if (line.Contains("WasHidden"))
        {
            if (View.Match(line) is not { Success: true } m) return;
            string name = m.Groups[1].Value;
            if (m.Groups[2].Value == "0" && m.Groups[3].Value != "0" && gameMenus.ContainsKey(name)) visible.Add(name);
            else visible.Remove(name);
        }
        else if (line.Contains("CreatingViewPopup"))
        {
            if (Child.Match(line) is not { Success: true } m) return;
            string name = m.Groups[1].Value;
            visible.Remove(name);
            if (overlays.TryGetValue(m.Groups[2].Value, out int pid)) gameMenus[name] = pid;
            else gameMenus.Remove(name);
        }
        else if (line.Contains("AfterCreated"))
        {
            if (Overlay.Match(line) is { Success: true } m && int.TryParse(m.Groups[1].Value, out int pid)) overlays[m.Groups[2].Value] = pid;
        }
        else if (line.Contains("Startup - webhelper launched")) // Steam restarted: names and handles start over
        {
            overlays.Clear(); gameMenus.Clear(); visible.Clear();
        }
    }

    public void ResetOverlay() => overlay = false;

    /// <summary>The game is gone and may not have logged that its menu closed.</summary>
    public void CloseGame(int pid) => visible.RemoveWhere(v => gameMenus[v] == pid);
}
