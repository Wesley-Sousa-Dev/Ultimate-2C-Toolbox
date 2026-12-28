using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace Ultimate2CBattery;

/// <summary>Reports when the Steam menu opens and closes. Finds Steam through the registry; without Steam, Available is false and nothing runs.</summary>
public sealed class SteamMenuWatcher : IDisposable
{
    readonly CancellationTokenSource stop = new();
    public event Action<bool>? Changed;
    public bool Available { get; }

    public SteamMenuWatcher()
    {
        string? steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        string logs = Path.Combine(steam ?? "", "logs");
        Available = steam != null && Directory.Exists(logs);
        if (Available) Task.Factory.StartNew(() => Loop(logs), TaskCreationOptions.LongRunning);
    }

    void Loop(string logs)
    {
        var state = new SteamMenuState();
        var tails = new[]
        {
            new LogTail(Path.Combine(logs, "gameoverlay_renderer.txt"), state.Renderer, state.ResetOverlay),
            new LogTail(Path.Combine(logs, "webhelper.txt"), state.WebHelper, state.ResetViews),
        };
        bool shown = false;
        int tick = 0;
        while (!stop.Token.WaitHandle.WaitOne(150))
        {
            foreach (var t in tails) t.Poll();
            // A game or Steam killed by force logs no closing: check the processes so the notice does not get stuck.
            if (state.Open && ++tick % 10 == 0)
            {
                if (!Running("gameoverlayui64") && !Running("gameoverlayui")) state.ResetOverlay();
                if (!Running("steamwebhelper")) state.ResetViews();
            }
            if (state.Open != shown) Changed?.Invoke(shown = state.Open);
        }
    }

    static bool Running(string name)
    {
        var found = Process.GetProcessesByName(name);
        foreach (var p in found) p.Dispose();
        return found.Length > 0;
    }

    public void Dispose() => stop.Cancel();
}
