namespace Ultimate2CBattery;

/// <summary>Decides when to notify. Pure logic: takes readings and the clock, returns notices.</summary>
public sealed class NotificationEngine
{
    static readonly int[] Falling = [50, 25, 15, 10, 5];
    static readonly int[] Rising = [50, 75, 100];

    /// <summary>Margin to re-arm a threshold: without it, a reading going 25/26/25 would notify again.</summary>
    public const int Rearm = 3;
    public static readonly TimeSpan DropGrace = TimeSpan.FromSeconds(6);
    public static readonly TimeSpan FirstReading = TimeSpan.FromSeconds(6);

    readonly HashSet<int> fallingDone = [], risingDone = [];
    bool announced, charging;
    Link lastLink;
    DateTime? connectedAt, lostAt;
    int? last;

    /// <summary>True during the call that announced a new connection.</summary>
    public bool JustConnected { get; private set; }

    /// <summary>What the level alone means: gives the battery its color even in notices about something else.</summary>
    public static NoticeKind LevelOf(int? p, bool charging) =>
        charging ? p >= 100 ? NoticeKind.Charged : NoticeKind.Charging : p <= 10 ? NoticeKind.CriticalBattery : p <= 25 ? NoticeKind.LowBattery : NoticeKind.Battery;

    static string With(string text, int? p) => p is int v ? $"{text} · {v}%" : text;

    public Notice? Feed(Snapshot s, DateTime now)
    {
        JustConnected = false;

        if (s.Link == Link.None)
        {
            connectedAt = null;
            if (!announced) return null;
            lostAt ??= now;
            if (now - lostAt < DropGrace) return null;
            var bye = new Notice(NoticeKind.Disconnected, With(Loc.T("Disconnected", "Desconectado"), last), last);
            announced = charging = false;
            lostAt = null; last = null;
            return bye;
        }

        lostAt = null;
        // Off the cable and back to wireless counts as a new connection, even if the switch was quick.
        if (announced && lastLink == Link.Cable && s.Link != Link.Cable) announced = false;
        // There is no reading over the cable, so the value from before charging is stale.
        if (s.Link == Link.Cable) last = null;
        lastLink = s.Link;
        if (s.Percent is int valid) last = valid;

        if (!announced)
        {
            connectedAt ??= now;
            // Wait a little for the first reading so the notice already carries the percentage.
            if (s.Percent is null && !s.Charging && now - connectedAt < FirstReading) return null;
            announced = JustConnected = true;
            connectedAt = null;
            charging = s.Charging;
            Settle(s.Percent);
            return s.Charging
                ? new Notice(NoticeKind.Charging, With(Loc.T("Charging", "Carregando"), s.Percent), s.Percent)
                : new Notice(NoticeKind.Connected, With(Loc.T("Connected", "Conectado"), s.Percent), s.Percent);
        }

        if (s.Charging != charging)
        {
            charging = s.Charging;
            Settle(s.Percent);
            return charging ? new Notice(NoticeKind.Charging, With(Loc.T("Charging", "Carregando"), s.Percent), s.Percent) : null;
        }

        if (s.Percent is not int p) return null;

        if (charging)
        {
            risingDone.RemoveWhere(t => p <= t - Rearm);
            var hit = Rising.Where(t => p >= t && !risingDone.Contains(t)).ToList();
            if (hit.Count == 0) return null;
            risingDone.UnionWith(hit);
            return new Notice(LevelOf(p, true), p >= 100 ? Loc.T("Fully charged", "Carga completa") : Loc.T($"Charging · {p}%", $"Carregando · {p}%"), p);
        }
        else
        {
            fallingDone.RemoveWhere(t => p >= t + Rearm);
            var hit = Falling.Where(t => p <= t && !fallingDone.Contains(t)).ToList();
            if (hit.Count == 0) return null;
            fallingDone.UnionWith(hit);
            return new Notice(LevelOf(p, false), Loc.T($"Battery {p}%", $"Bateria {p}%"), p);
        }
    }

    /// <summary>The notice just shown already carries the value: thresholds already crossed do not notify again.</summary>
    void Settle(int? p)
    {
        fallingDone.Clear(); risingDone.Clear();
        if (p is not int v) return;
        fallingDone.UnionWith(Falling.Where(t => v <= t));
        risingDone.UnionWith(Rising.Where(t => v >= t));
    }
}
