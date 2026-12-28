namespace Ultimate2CBattery;

/// <summary>
/// Reads the battery. The only thing ever sent to the device is the identification request (81 05 00 21 01), and only
/// to the FF7A collection of 2DC8:310A. In every other mode the app just listens, or asks Windows.
/// </summary>
public sealed class BatteryMonitor : IDisposable
{
    const int DongleProduct = 0x301C, PadProduct = 0x301B;
    readonly CancellationTokenSource stop = new();
    readonly TimeSpan poll;
    public event Action<Snapshot>? Reading;
    /// <summary>Short status text for the tray menu.</summary>
    public string Detail { get; private set; } = Loc.T("Looking for the controller…", "Procurando o controle…");

    // Last signed reading from the dongle.
    int? donglePercent; DateTime dongleNext, settling; int product, unsigned; string? donglePath;
    // D-input reports (dongle in D-input mode, or Bluetooth): listened to, never written.
    Listener? listener;

    public BatteryMonitor(int pollSeconds)
    {
        poll = TimeSpan.FromSeconds(Math.Clamp(pollSeconds, 20, 60));
        Task.Factory.StartNew(Loop, TaskCreationOptions.LongRunning);
    }

    void Loop()
    {
        do
        {
            Snapshot s;
            try { s = Read(); }
            catch (Exception e) { Detail = Loc.T("Reading failed: ", "Falha na leitura: ") + e.Message; s = default; }
            Reading?.Invoke(s);
        } while (!stop.Token.WaitHandle.WaitOne(1500));
        listener?.Dispose();
    }

    /// <summary>The patch tool uses the same channel: stay out of the way of its backup and writes.</summary>
    static bool Patching()
    {
        var found = System.Diagnostics.Process.GetProcessesByName("8bitdo-2c-battery-patch");
        foreach (var p in found) p.Dispose();
        return found.Length > 0;
    }

    Snapshot Read()
    {
        var paths = NativeMethods.HidPaths().Where(p => p.Contains("2dc8", StringComparison.OrdinalIgnoreCase)).ToList();

        string? config = paths.FirstOrDefault(p => Has(p, "vid_2dc8&pid_310a&mi_02"));
        if (config != null) { Listen(null); return ReadConfigChannel(config); }
        donglePath = null; donglePercent = null;

        // Bluetooth: the HID collection only exists while the controller is connected.
        string? ble = paths.FirstOrDefault(p => Has(p, "vid&022dc8_pid&301b") || Has(p, "vid&022dc8_pid&301a"));
        if (ble != null)
        {
            Listen(ble);
            int? percent = NativeMethods.BluetoothBattery();
            // The charging bit only counts if the level in the same byte confirms the expected format.
            bool charging = listener?.Level is (int level, bool c) && c && percent is int w && Math.Abs(level - w) <= 5;
            Detail = percent is null ? Loc.T("Bluetooth, no battery reading", "Bluetooth, sem leitura de bateria") : $"Bluetooth · {percent}%";
            return new Snapshot(Link.Bluetooth, percent, charging);
        }

        // Dongle in D-input mode: shows up as gamepad 301C even without the controller, so it only counts as connected if reports arrive.
        string? dinput = paths.FirstOrDefault(p => Has(p, "vid_2dc8&pid_301c"));
        if (dinput != null)
        {
            Listen(dinput);
            if (listener is { Active: true } l)
            {
                Detail = l.Level is (int v, _) ? $"2.4 GHz (D-input) · {v}%" : Loc.T("2.4 GHz (D-input), no battery reading", "2.4 GHz (D-input), sem leitura de bateria");
                return new Snapshot(Link.DInput, l.Level?.Percent, l.Level?.Charging ?? false);
            }
            Detail = Loc.T("Dongle present, no contact with the controller", "Dongle presente, controle sem comunicação");
            return default;
        }

        Listen(null);
        Detail = Loc.T("Controller disconnected", "Controle desconectado");
        return default;
    }

    static bool Has(string path, string part) => path.Contains(part, StringComparison.OrdinalIgnoreCase);

    Snapshot ReadConfigChannel(string path)
    {
        var now = DateTime.UtcNow;
        if (path != donglePath) { donglePath = path; donglePercent = null; product = 0; dongleNext = now; settling = now.AddMinutes(1); }
        // Only here is anything sent to the device, so checking here is enough (listing processes on every pass costs CPU).
        if (now >= dongleNext && Patching()) dongleNext = now.AddSeconds(5);
        if (now >= dongleNext)
        {
            using var dev = HidStream.Open(path, write: true);
            byte[]? a = dev?.Identify(), b = a == null ? null : dev!.Identify();
            if (b != null) product = b[6] | b[7] << 8;
            // Only valid with the 0xBA signature in two replies in a row.
            donglePercent = product == DongleProduct ? Signed(a!, b!) : null;
            dongleNext = now + (b == null || (product == DongleProduct && donglePercent == null) ? TimeSpan.FromSeconds(5) : now < settling ? TimeSpan.FromSeconds(10) : poll); // the level is still settling right after connecting
            if (b != null && donglePercent == null && ++unsigned > 5) dongleNext = now + poll; // not patched: stop insisting
            if (donglePercent != null) unsigned = 0;
        }
        if (product == PadProduct) { Detail = Loc.T("USB cable, no battery reading", "Cabo USB, sem leitura de bateria"); return new Snapshot(Link.Cable, null, true); }
        Detail = donglePercent is int p ? $"2.4 GHz · {p}%" : Loc.T("2.4 GHz, no reading (dongle or controller not patched)", "2.4 GHz, sem leitura (dongle ou controle sem patch)");
        return new Snapshot(Link.Dongle, donglePercent, false);
    }

    public static int? Signed(byte[] a, byte[] b) =>
        a[9] == 0xBA && b[9] == 0xBA && a[8] <= 100 && b[8] <= 100 && Math.Abs(a[8] - b[8]) <= 2 ? b[8] : null;

    void Listen(string? path)
    {
        if (listener?.Path == path) return;
        listener?.Dispose();
        listener = path == null ? null : new Listener(path);
    }

    public void Dispose() => stop.Cancel();

    /// <summary>Listens to the gamepad reports. Byte 14: level (bits 0-6) and charging (bit 7).</summary>
    sealed class Listener : IDisposable
    {
        public readonly string Path;
        volatile bool closed;
        long lastReport;
        public (int Percent, bool Charging)? Level { get; private set; }
        /// <summary>The controller turns itself off after 15 idle minutes; with no reports for longer than that, it is gone.</summary>
        public bool Active => lastReport != 0 && Environment.TickCount64 - lastReport < 16 * 60_000;

        public Listener(string path)
        {
            Path = path;
            Task.Factory.StartNew(() =>
            {
                using var dev = HidStream.Open(path, write: false);
                if (dev == null) return;
                var b = new byte[64];
                while (!closed)
                {
                    int n = dev.Read(b, 500);
                    if (n < 0) { Thread.Sleep(500); continue; }
                    if (n == 0) continue;
                    lastReport = Environment.TickCount64;
                    if (Parse(b, n) is { } v) Level = v;
                }
            }, TaskCreationOptions.LongRunning);
        }
        public void Dispose() => closed = true;
    }

    public static (int Percent, bool Charging)? Parse(byte[] r, int n)
    {
        if (n < 15 || r[0] is not (0x01 or 0x04)) return null;
        int level = r[14] & 0x7F;
        return level is >= 1 and <= 100 ? (level, (r[14] & 0x80) != 0) : null;
    }
}
