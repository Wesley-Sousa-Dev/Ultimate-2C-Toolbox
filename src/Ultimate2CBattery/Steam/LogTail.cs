using System.IO;
using System.Text;

namespace Ultimate2CBattery;

/// <summary>Follows the end of a log file, including when it is recreated.</summary>
public sealed class LogTail(string path, Action<string> onLine, Action onReset)
{
    long position;
    DateTime created;
    readonly StringBuilder partial = new();

    /// <summary>Reads everything already in the file.</summary>
    public void CatchUp()
    {
        long before;
        do { before = position; Poll(); } while (position != before);
    }

    public void Poll()
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists) return;
            if (created == default) created = info.CreationTimeUtc;
            if (info.Length < position || info.CreationTimeUtc != created) { position = 0; created = info.CreationTimeUtc; partial.Clear(); onReset(); }
            if (info.Length == position) return;
            using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            f.Position = position;
            var buffer = new byte[Math.Min(f.Length - position, 1 << 20)];
            int n = f.Read(buffer, 0, buffer.Length);
            position += n;
            foreach (char c in Encoding.UTF8.GetString(buffer, 0, n))
            {
                if (c == '\n') { onLine(partial.ToString()); partial.Clear(); }
                else if (c != '\0' && c != '\r') partial.Append(c);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
