using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace Ultimate2CBattery;

/// <summary>Reports when the Steam menu opens and closes inside a game. Finds Steam through the registry; without Steam, Available is false and nothing runs.</summary>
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
        // The whole log is read once, so a game that was already open when this app started is known too.
        // Steam renames the log when it gets big, and the start of the session may be in the previous one.
        new LogTail(Path.Combine(logs, "webhelper.previous.txt"), state.WebHelper, () => { }).CatchUp();
        var tails = new[]
        {
            new LogTail(Path.Combine(logs, "gameoverlay_renderer.txt"), state.Renderer, state.ResetOverlay),
            new LogTail(Path.Combine(logs, "webhelper.txt"), state.WebHelper, () => { }), // a new log is not a new Steam session
        };
        foreach (var t in tails) t.CatchUp();
        DropClosedGames(state);

        bool shown = false;
        int tick = 0;
        do
        {
            foreach (var t in tails) t.Poll();
            // A game or Steam killed by force logs no closing: check the processes so the notice does not get stuck.
            if (state.Open && ++tick % 10 == 0) DropClosedGames(state);
            if (state.Open != shown) Changed?.Invoke(shown = state.Open);
        } while (!stop.Token.WaitHandle.WaitOne(150));
    }

    static void DropClosedGames(SteamMenuState state)
    {
        if (!state.Open) return;
        var running = OverlayProcesses();
        if (running.Count == 0) state.ResetOverlay();
        foreach (int pid in state.OpenGames) if (!running.Contains(pid)) state.CloseGame(pid);
    }

    /// <summary>Steam runs one of these for each open game.</summary>
    static HashSet<int> OverlayProcesses()
    {
        var pids = new HashSet<int>();
        foreach (string name in new[] { "gameoverlayui64", "gameoverlayui" })
            foreach (var p in Process.GetProcessesByName(name)) { pids.Add(p.Id); p.Dispose(); }
        return pids;
    }

    public void Dispose() => stop.Cancel();
}
