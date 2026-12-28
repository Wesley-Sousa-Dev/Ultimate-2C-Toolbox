using Ultimate2CBattery;

/// <summary>Dongle signature and D-input report.</summary>
static class BatteryReadingTests
{
    static byte[] Reply(byte level, byte signature) { var r = new byte[64]; r[0] = 2; r[1] = 0x22; r[8] = level; r[9] = signature; return r; }

    public static void Run()
    {
        Check.Equal("signed", BatteryMonitor.Signed(Reply(82, 0xBA), Reply(82, 0xBA)), 82);
        Check.Equal("only one signature", BatteryMonitor.Signed(Reply(82, 0xBA), Reply(82, 0x11)), null);
        Check.Equal("inconsistent values", BatteryMonitor.Signed(Reply(12, 0xBA), Reply(82, 0xBA)), null);
        Check.Equal("above 100", BatteryMonitor.Signed(Reply(200, 0xBA), Reply(200, 0xBA)), null);
        var d = new byte[64]; d[0] = 1; d[14] = 0x80 | 55;
        Check.Equal("D-input charging", BatteryMonitor.Parse(d, 34), (55, true));
        d[14] = 0;
        Check.Equal("D-input without level", BatteryMonitor.Parse(d, 34), null);
    }
}
