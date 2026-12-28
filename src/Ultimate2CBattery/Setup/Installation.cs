using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace Ultimate2CBattery;

/// <summary>Installs for the current user only, without administrator rights.</summary>
public static class Installation
{
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static readonly string Folder = Path.Combine(Local, "Programs", "Ultimate2CBattery");
    public static readonly string Exe = Path.Combine(Folder, "Ultimate2CBattery.exe");
    /// <summary>Patch tool, backups and logs. Kept out of Documents (often synced to the cloud) and never deleted by the uninstaller.</summary>
    public static readonly string Firmware = Path.Combine(Local, "Ultimate2CBattery-Firmware");
    public static readonly string Backups = Path.Combine(Firmware, "backups");
    public static readonly string Tool = Path.Combine(Firmware, "8bitdo-2c-battery-patch.exe");
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Ultimate2CBattery";
    static string Shortcut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Ultimate 2C Battery.lnk");

    public static bool RunningInstalled => string.Equals(Environment.ProcessPath, Exe, StringComparison.OrdinalIgnoreCase);

    /// <summary>Puts the verified patch tool and its license in the firmware folder.</summary>
    public static void SavePatchTool(PatchTool tool)
    {
        Directory.CreateDirectory(Path.Combine(Firmware, "logs"));
        tool.SaveTo(Tool);
        using var license = Assembly.GetExecutingAssembly().GetManifestResourceStream("patch-license.txt")!;
        using var file = File.Create(Path.Combine(Firmware, "LICENSE-8bitdo-2c-battery-patch.txt"));
        license.CopyTo(file);
    }

    /// <summary>Closes the notification app if it is open, so it does not compete for the controller.</summary>
    public static void CloseApp()
    {
        using var quit = new EventWaitHandle(false, EventResetMode.ManualReset, Program.Id + "-quit");
        quit.Set();
        for (int i = 0; i < 25 && Mutex.TryOpenExisting(Program.Id, out var m); i++) { m.Dispose(); Thread.Sleep(200); }
        quit.Reset();
    }

    public static void Install()
    {
        CloseApp();
        Directory.CreateDirectory(Folder);
        using (var from = File.OpenRead(Environment.ProcessPath!)) using (var to = File.Create(Exe)) from.CopyTo(to);
        using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            k.SetValue("DisplayName", "Ultimate 2C Battery");
            k.SetValue("DisplayVersion", Assembly.GetExecutingAssembly().GetName().Version!.ToString(3));
            k.SetValue("DisplayIcon", Exe);
            k.SetValue("InstallLocation", Folder);
            k.SetValue("UninstallString", $"\"{Exe}\" --uninstall");
            k.SetValue("QuietUninstallString", $"\"{Exe}\" --uninstall --quiet");
            k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024), RegistryValueKind.DWord);
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        Autostart.Set(Exe);
        var settings = AppSettings.Load(); settings.FirstRunDone = true; settings.Save();
        try
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
            dynamic link = shell.CreateShortcut(Shortcut);
            link.TargetPath = Exe; link.Save();
        }
        catch (Exception) { } // the shortcut is just a convenience
    }

    public static void Launch() => Process.Start(new ProcessStartInfo(Exe) { UseShellExecute = false, WorkingDirectory = Folder })?.Dispose();

    public static void RemoveFiles()
    {
        Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
        try { File.Delete(Shortcut); } catch (IOException) { }
        if (!RunningInstalled) return;
        // The exe cannot delete itself while running: a cmd waits and removes only these two items.
        string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        Process.Start(new ProcessStartInfo(cmd, $"/d /c timeout /t 3 /nobreak >nul & del \"{Exe}\" & rmdir \"{Folder}\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() })?.Dispose();
    }
}
