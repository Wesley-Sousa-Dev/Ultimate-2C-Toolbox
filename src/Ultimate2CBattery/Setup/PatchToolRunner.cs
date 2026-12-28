using System.Diagnostics;
using System.IO;
using System.Text;

namespace Ultimate2CBattery;

/// <summary>
/// Runs the patch tool. Its output goes to a file instead of a pipe: if this window is killed during a write, the tool
/// still runs to the end.
/// </summary>
sealed class PatchToolRunner
{
    public string LastLog { get; private set; } = "";

    public async Task<(int Exit, string Output)> Run(string args, Action<string>? progress = null)
    {
        LastLog = Path.Combine(Installation.Firmware, "logs", args.StartsWith("status") ? "status.txt" : $"{DateTime.Now:yyyyMMdd-HHmmss}-{args.Split(' ')[0]}.txt");
        string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        using var p = Process.Start(new ProcessStartInfo(cmd, $"/d /s /c \"\"{Installation.Tool}\" {args} < nul > \"{LastLog}\" 2>&1\"")
            { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Installation.Firmware })!;
        var exit = p.WaitForExitAsync();
        while (await Task.WhenAny(exit, Task.Delay(300)) != exit) progress?.Invoke(ReadLog());
        string output = ReadLog();
        progress?.Invoke(output);
        return (p.ExitCode, output);
    }

    string ReadLog()
    {
        try
        {
            using var r = new StreamReader(new FileStream(LastLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8);
            return r.ReadToEnd();
        }
        catch (IOException) { return ""; }
    }
}
