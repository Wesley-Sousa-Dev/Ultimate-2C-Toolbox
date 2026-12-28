using System.IO;
using System.Security.Principal;
using System.Windows;

namespace Ultimate2CBattery;

/// <summary>
/// Entry point. The same code builds the light app and, with -p:Setup=true (SETUP), the installer, which carries the
/// setup wizard and becomes the app once it is copied to its installation folder.
/// </summary>
public static class Program
{
    /// <summary>Names the mutex and the quit event. Other versions look for it, so never change it.</summary>
    public const string Id = "Ultimate2CBattery-5b1c";
    const string Name = "Ultimate 2C";

    [STAThread]
    public static int Main(string[] args)
    {
        Loc.Initialize(args);
        bool simulate = args.Contains("--simulate");
        using var quit = new EventWaitHandle(false, EventResetMode.ManualReset, Id + "-quit");

        if (args.Contains("--uninstall"))
        {
            quit.Set();
            Uninstall(quiet: args.Contains("--quiet"));
            return 0;
        }

        if (IsAdministrator())
        {
            MessageBox.Show(Loc.T("This program must not run as administrator.\nOpen it normally.", "Este programa não deve ser executado como administrador.\nAbra-o normalmente."), Name);
            return 1;
        }

#if SETUP
        // "--demo" walks through the wizard without touching network, devices or this PC.
        string? demo = args.FirstOrDefault(a => a == "--demo" || a.StartsWith("--demo="));
        if (demo != null) return RunSetup(demo.Length > 7 ? demo[7..] : "ok");
        if (args.Contains("--install-only")) { Installation.Install(); Installation.Launch(); return 0; } // just the app, no firmware
        if (!Installation.RunningInstalled && !simulate) return RunSetup(null);
#endif
        return RunTray(quit, simulate, args.Contains("--assistant"), args.Contains("--customize"));
    }

    static int RunTray(EventWaitHandle quit, bool simulate, bool openPaddles, bool openCustomize)
    {
        using var single = new Mutex(true, Id, out bool first);
        if (!first) return 0;
        quit.Reset();

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        using var tray = new TrayIcon(app, simulate);
        ThreadPool.RegisterWaitForSingleObject(quit, (_, _) => app.Dispatcher.BeginInvoke(() => app.Shutdown()), null, -1, true);
        if (openPaddles) app.Dispatcher.BeginInvoke(() => tray.OpenPaddles());
        if (openCustomize) app.Dispatcher.BeginInvoke(() => tray.OpenCustomize());
        return app.Run();
    }

    static bool IsAdministrator()
    {
        using var me = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(me).IsInRole(WindowsBuiltInRole.Administrator);
    }

    static void Uninstall(bool quiet)
    {
        Autostart.Enabled = false;
        Thread.Sleep(1200); // gives the running copy time to close
#if SETUP
        Installation.RemoveFiles();
        string next = Loc.T(
            $"\n\nThe controller and dongle firmware was not changed. To go back to the original, open the installer and choose Restore original firmware.\nThe backups are still in:\n{Installation.Firmware}",
            $"\n\nO firmware do controle e do dongle não foi alterado. Para voltar ao original, abra o instalador e escolha Restaurar firmware original.\nOs backups continuam em:\n{Installation.Firmware}");
#else
        string next = Loc.T("\nNow just delete the program folder.", "\nAgora basta apagar a pasta do programa.");
#endif
        // Themes are the person's own work: they stay, and the message says where.
        try
        {
            if (Directory.Exists(AppSettings.Themes) && Directory.EnumerateDirectories(AppSettings.Themes).Any())
            {
                foreach (string file in Directory.GetFiles(AppSettings.Folder)) File.Delete(file);
                next += Loc.T($"\n\nYour themes are still in:\n{AppSettings.Themes}", $"\n\nSeus temas continuam em:\n{AppSettings.Themes}");
            }
            else if (Directory.Exists(AppSettings.Folder)) Directory.Delete(AppSettings.Folder, true);
        }
        catch (IOException) { }
        if (!quiet) MessageBox.Show(Loc.T("Automatic start and settings removed.", "Início automático e configurações removidos.") + next, Name);
    }

#if SETUP
    static int RunSetup(string? demo)
    {
        using var single = new Mutex(true, Id + "-setup", out bool first);
        if (!first) return 0;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        new SetupWindow(demo).Show();
        return app.Run();
    }
#endif
}
