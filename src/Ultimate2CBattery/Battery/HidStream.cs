using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Ultimate2CBattery;

/// <summary>An open HID collection, with time-limited reads and writes.</summary>
public sealed class HidStream : IDisposable
{
    readonly SafeFileHandle h;
    HidStream(SafeFileHandle h) => this.h = h;

    public static HidStream? Open(string path, bool write)
    {
        var h = NativeMethods.CreateFile(path, 0x80000000 | (write ? 0x40000000u : 0), 3, 0, 3, 0x40000000, 0);
        if (h.IsInvalid) { h.Dispose(); return null; }
        return new HidStream(h);
    }

    /// <summary>Sends the read-only identification request and returns its reply.</summary>
    public byte[]? Identify()
    {
        var request = new byte[64];
        request[0] = 0x81; request[1] = 0x05; request[3] = 0x21; request[4] = 0x01;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            NativeMethods.HidD_FlushQueue(h);
            if (Transfer(true, request, 300) != 64) continue;
            long end = Environment.TickCount64 + 600;
            while (Environment.TickCount64 < end)
            {
                var b = new byte[64];
                int n = Read(b, (int)Math.Max(1, end - Environment.TickCount64));
                if (n < 0) break;
                if (n >= 10 && b[0] == 0x02 && b[1] == 0x22) return b;
            }
        }
        return null;
    }

    /// <summary>Bytes read; 0 = nothing in time; -1 = error.</summary>
    public int Read(byte[] buffer, int timeoutMs) => Transfer(false, buffer, timeoutMs);

    unsafe int Transfer(bool write, byte[] buffer, int timeoutMs)
    {
        using var done = new ManualResetEvent(false);
        var ov = new NativeOverlapped { EventHandle = done.SafeWaitHandle.DangerousGetHandle() };
        fixed (byte* p = buffer)
        {
            bool ok = write ? NativeMethods.WriteFile(h, p, buffer.Length, 0, &ov) : NativeMethods.ReadFile(h, p, buffer.Length, 0, &ov);
            if (!ok && Marshal.GetLastWin32Error() != 997) return -1;
            if (!done.WaitOne(timeoutMs))
            {
                NativeMethods.CancelIoEx(h, &ov);
                // Wait for the cancellation to finish; if the read completed in the meantime, it counts.
                return NativeMethods.GetOverlappedResult(h, &ov, out int late, true) ? late : 0;
            }
            return NativeMethods.GetOverlappedResult(h, &ov, out int n, false) ? n : -1;
        }
    }

    public void Dispose() => h.Dispose();
}
