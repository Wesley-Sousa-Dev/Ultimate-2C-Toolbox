using System.Text.RegularExpressions;

namespace Ultimate2CBattery;

/// <summary>
/// Real state of the Steam menu, taken from the logs Steam itself writes (read-only, no injection):
///  - gameoverlay_renderer.txt: "Showing overlay" / "Hiding overlay" (inside games);
///  - webhelper.txt: "MainMenu_uidN … WasHidden 0/1" and "QuickAccess_uidN …" (Big Picture).
/// This is not an official API: if Steam changes the texts the feature stops showing up, but nothing gets stuck on screen.
/// Because it reads the state, it works with whatever shortcut is configured in Steam.
/// </summary>
public sealed class SteamMenuState
{
    static readonly Regex View = new(@"\b((?:MainMenu|QuickAccess)_uid\d+)\S*: WasHidden ([01]): \(\S+ \S+\) (\d+)x(\d+)", RegexOptions.Compiled);
    readonly HashSet<string> visible = [];
    bool overlay;

    public bool Open => overlay || visible.Count > 0;

    public void Renderer(string line)
    {
        if (line.Contains("Showing overlay")) overlay = true;
        else if (line.Contains("Hiding overlay") || line.Contains("GameOverlayRenderer.dll detaching") || line.Contains("dll attach")) overlay = false;
    }

    public void WebHelper(string line)
    {
        var m = View.Match(line);
        if (!m.Success) return;
        if (m.Groups[2].Value == "0" && m.Groups[3].Value != "0") visible.Add(m.Groups[1].Value);
        else visible.Remove(m.Groups[1].Value);
    }

    public void ResetOverlay() => overlay = false;
    public void ResetViews() => visible.Clear();
}
