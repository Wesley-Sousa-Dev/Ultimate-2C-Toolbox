using System.Diagnostics;
using System.IO;

namespace Ultimate2CBattery;

public static class FileSwap
{
    /// <summary>
    /// Copies next to the target and then swaps, so a failure never leaves half a file. Windows only releases the exe a moment
    /// after the app closes (and an antivirus may hold it a little longer), so the swap is tried again for a while.
    /// </summary>
    public static void Replace(string source, string target, TimeSpan patience)
    {
        string fresh = target + ".new";
        using (var from = File.OpenRead(source)) using (var to = File.Create(fresh)) from.CopyTo(to);
        for (var clock = Stopwatch.StartNew(); ; Thread.Sleep(200))
        {
            try { File.Move(fresh, target, overwrite: true); return; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (clock.Elapsed < patience) continue;
                File.Delete(fresh);
                throw;
            }
        }
    }
}
