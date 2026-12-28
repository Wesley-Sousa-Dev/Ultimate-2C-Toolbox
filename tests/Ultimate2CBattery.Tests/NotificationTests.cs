using Ultimate2CBattery;

static class NotificationTests
{
    const Link D = Link.Dongle, N = Link.None, B = Link.Bluetooth, C = Link.Cable;
    static DateTime clock = new(2026, 1, 1);

    /// <summary>Feeds the engine once per second and joins the notices.</summary>
    static string Feed(NotificationEngine e, params (Link L, int? P, bool C, int Secs)[] steps)
    {
        var texts = new List<string>();
        foreach (var s in steps)
            for (int i = 0; i < s.Secs; i++)
            {
                clock = clock.AddSeconds(1);
                if (e.Feed(new(s.L, s.P, s.C), clock) is { } n) texts.Add(n.Text);
            }
        return string.Join(" | ", texts);
    }

    public static void Run()
    {
        Check.Equal("connect and disconnect", Feed(new(), (N, null, false, 3), (D, 82, false, 3), (D, 64, false, 3), (N, null, false, 10)), "Connected · 82% | Disconnected · 64%");
        Check.Equal("no reading", Feed(new(), (D, null, false, 20), (N, null, false, 10)), "Connected | Disconnected");
        Check.Equal("late reading", Feed(new(), (D, null, false, 3), (D, 70, false, 3)), "Connected · 70%");

        var e = new NotificationEngine();
        Feed(e, (D, 100, false, 2));
        var falls = new List<string>();
        for (int p = 100; p >= 0; p--) { var s = Feed(e, (D, p, false, 3)); if (s != "") falls.Add(s); }
        Check.Equal("full discharge", string.Join(" | ", falls), "Battery 50% | Battery 25% | Battery 15% | Battery 10% | Battery 5%");

        Check.Equal("jump over several thresholds", Feed(new(), (D, 80, false, 2), (D, 12, false, 5)), "Connected · 80% | Battery 12%");
        Check.Equal("wobble at a threshold", Feed(new(), (D, 30, false, 2), (D, 25, false, 2), (D, 26, false, 2), (D, 25, false, 2), (D, 27, false, 2), (D, 24, false, 2)), "Connected · 30% | Battery 25%");
        Check.Equal("re-arm after going up", Feed(new(), (D, 30, false, 2), (D, 25, false, 2), (D, 40, false, 2), (D, 25, false, 2)), "Connected · 30% | Battery 25% | Battery 25%");
        Check.Equal("connect already below a threshold", Feed(new(), (D, 14, false, 5), (D, 10, false, 3)), "Connected · 14% | Battery 10%");
        Check.Equal("short drop", Feed(new(), (D, 80, false, 2), (N, null, false, 4), (D, 80, false, 5)), "Connected · 80%");
        Check.Equal("quick switch from 2.4 GHz to Bluetooth", Feed(new(), (D, 80, false, 2), (N, null, false, 3), (B, 80, false, 5)), "Connected · 80%");
        Check.Equal("charging", Feed(new(), (B, 40, false, 2), (B, 40, true, 3), (B, 50, true, 2), (B, 60, true, 2), (B, 76, true, 2), (B, 100, true, 5)), "Connected · 40% | Charging · 40% | Charging · 50% | Charging · 76% | Fully charged");
        Check.Equal("cable without percentage", Feed(new(), (D, 40, false, 2), (N, null, false, 2), (C, null, true, 10), (D, 60, false, 3)), "Connected · 40% | Charging | Connected · 60%");
        Check.Equal("cable, then turned off", Feed(new(), (D, 40, false, 2), (C, null, true, 10), (N, null, false, 10)), "Connected · 40% | Charging | Disconnected");
        Check.Equal("turned on already on the cable", Feed(new(), (C, null, true, 10), (N, null, false, 10)), "Charging | Disconnected");
        Check.Equal("levels", string.Join(" ", new (int?, bool)[] { (50, false), (25, false), (15, false), (10, false), (5, false), (null, false), (5, true), (100, true), (null, true) }.Select(l => NotificationEngine.LevelOf(l.Item1, l.Item2))),
            "Battery LowBattery LowBattery CriticalBattery CriticalBattery Battery Charging Charged Charging");

        Loc.Use(portuguese: true);
        Check.Equal("notices in Portuguese", Feed(new(), (D, 60, false, 2), (D, 50, false, 2), (D, 50, true, 2), (N, null, false, 10)), "Conectado · 60% | Bateria 50% | Carregando · 50% | Desconectado · 50%");
        Loc.Use(portuguese: false);
    }
}
