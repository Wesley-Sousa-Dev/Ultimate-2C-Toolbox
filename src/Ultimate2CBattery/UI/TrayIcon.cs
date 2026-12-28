using System.Runtime.InteropServices;
using System.Windows;
using D = System.Drawing;
using F = System.Windows.Forms;

namespace Ultimate2CBattery;

/// <summary>The icon next to the clock: its menu, the battery drawing, and the wiring between monitor, engine and notices.</summary>
public sealed class TrayIcon : IDisposable
{
    readonly Application app;
    readonly AppSettings settings = AppSettings.Load();
    readonly NotificationEngine engine = new();
    readonly ToastWindow toast;
    readonly BatteryMonitor? monitor;
    readonly SteamMenuWatcher steam = new();
    readonly F.NotifyIcon icon;
    readonly F.ToolStripMenuItem status = new(Loc.T("Looking for the controller…", "Procurando o controle…")) { Enabled = false };
    Snapshot current;
    bool steamMenuOpen;
    PaddleWindow? paddles;
    D.Icon? drawn;

    public TrayIcon(Application app, bool simulate)
    {
        this.app = app;
        toast = new ToastWindow(settings);
        if (!settings.FirstRunDone && !simulate) { Autostart.Enabled = true; settings.FirstRunDone = true; settings.Save(); }

        icon = new F.NotifyIcon { ContextMenuStrip = BuildMenu(), Text = "Ultimate 2C", Visible = true };
        icon.MouseClick += (_, e) => { if (e.Button == F.MouseButtons.Left) ShowBattery(); };
        Paint();

        steam.Changed += open => app.Dispatcher.BeginInvoke(() => { steamMenuOpen = open; UpdatePin(); });
        if (simulate) new SimulatorWindow(s => Update(s, Loc.T("Simulation", "Simulação"))).Show();
        else
        {
            monitor = new BatteryMonitor(settings.PollSeconds);
            monitor.Reading += s => app.Dispatcher.BeginInvoke(() => Update(s, monitor.Detail));
        }
    }

    // ------------------------------------------------------------ menu

    F.ContextMenuStrip BuildMenu()
    {
        var menu = new F.ContextMenuStrip();
        menu.Items.Add(status);
        menu.Items.Add(new F.ToolStripSeparator());
        Add(menu.Items, Loc.T("Show battery", "Ver bateria"), ShowBattery);
        Add(menu.Items, Loc.T("Test notification", "Testar aviso"), () => toast.Push(new Notice(Loc.T("Connected · 82%", "Conectado · 82%"), 82, Tone.Normal, false)));
        Add(menu.Items, Loc.T("Set up L4 and R4…", "Configurar L4 e R4…"), OpenPaddles);

        var position = new F.ToolStripMenuItem(Loc.T("Adjust position", "Ajustar posição"));
        Add(position.DropDownItems, Loc.T("Move down", "Mais para baixo"), () => Move(20, 0, 0));
        Add(position.DropDownItems, Loc.T("Move up", "Mais para cima"), () => Move(-20, 0, 0));
        Add(position.DropDownItems, Loc.T("Move left", "Mais para a esquerda"), () => Move(0, 20, 0));
        Add(position.DropDownItems, Loc.T("Move right", "Mais para a direita"), () => Move(0, -20, 0));
        Add(position.DropDownItems, Loc.T("Bigger", "Maior"), () => Move(0, 0, 0.15));
        Add(position.DropDownItems, Loc.T("Smaller", "Menor"), () => Move(0, 0, -0.15));
        Add(position.DropDownItems, Loc.T("Reset to default", "Restaurar padrão"), () =>
        {
            var d = new AppSettings();
            (settings.Top, settings.Right, settings.Scale) = (d.Top, d.Right, d.Scale);
            Move(0, 0, 0);
        });
        menu.Items.Add(position);

        var inSteam = Add(menu.Items, Loc.T("Show in the Steam menu", "Mostrar no menu da Steam"), null);
        inSteam.Checked = settings.ShowInSteamMenu; inSteam.Enabled = steam.Available;
        inSteam.Click += (_, _) => { inSteam.Checked = settings.ShowInSteamMenu = !settings.ShowInSteamMenu; settings.Save(); UpdatePin(); };
        var auto = Add(menu.Items, Loc.T("Start with Windows", "Iniciar com o Windows"), null);
        auto.Checked = Autostart.Enabled;
        auto.Click += (_, _) => auto.Checked = Autostart.Enabled = !Autostart.Enabled;
        menu.Items.Add(new F.ToolStripSeparator());
        Add(menu.Items, Loc.T("Exit", "Sair"), app.Shutdown);
        return menu;
    }

    static F.ToolStripMenuItem Add(F.ToolStripItemCollection items, string text, Action? click)
    {
        var i = new F.ToolStripMenuItem(text);
        if (click != null) i.Click += (_, _) => click();
        items.Add(i);
        return i;
    }

    void Move(double down, double left, double scale)
    {
        settings.Top = Math.Clamp(settings.Top + down, 0, 900);
        settings.Right = Math.Clamp(settings.Right + left, 0, 1500);
        settings.Scale = Math.Clamp(settings.Scale + scale, 0.7, 2.5);
        settings.Save();
        toast.Push(new Notice(Loc.T("Battery 82%", "Bateria 82%"), 82, Tone.Normal, false));
    }

    public void OpenPaddles()
    {
        if (paddles is { IsLoaded: true }) { paddles.Activate(); return; }
        paddles = new PaddleWindow(settings);
        paddles.Show();
        paddles.Activate();
    }

    // ------------------------------------------------------------ readings

    void Update(Snapshot s, string detail)
    {
        bool changed = s != current;
        current = s;
        status.Text = detail;
        icon.Text = ("Ultimate 2C · " + detail) is { Length: > 120 } t ? t[..120] : "Ultimate 2C · " + detail;
        if (engine.Feed(s, DateTime.UtcNow) is { } n)
        {
            toast.Push(n);
            if (engine.JustConnected) TurboReminder();
        }
        if (changed) { Paint(); UpdatePin(); }
    }

    /// <summary>According to the manual, turbo is lost when the controller turns off or disconnects.</summary>
    void TurboReminder()
    {
        static bool Lost(PaddleConfig? c) => c is { Mode: MapMode.Turbo or MapMode.AutoTurbo, TurboLost: false };
        bool l = Lost(settings.L4), r = Lost(settings.R4);
        if (!l && !r) return;
        if (l) settings.L4 = settings.L4! with { TurboLost = true };
        if (r) settings.R4 = settings.R4! with { TurboLost = true };
        settings.Save();
        string which = l && r ? Loc.T("L4 and R4", "L4 e R4") : l ? "L4" : "R4";
        toast.Push(new Notice(Loc.T($"{which} turbo is off", $"Turbo do {which} desligado"), null, Tone.Warn, false));
    }

    Notice Describe()
    {
        if (current.Link == Link.None) return new Notice(Loc.T("Disconnected", "Desconectado"), null, Tone.Normal, false, false);
        string charging = Loc.T("Charging", "Carregando");
        if (current.Charging) return new Notice(current.Percent is int c ? $"{charging} · {c}%" : charging, current.Percent, Tone.Good, true);
        string text = current.Percent is int p ? Loc.T($"Battery {p}%", $"Bateria {p}%") : Loc.T("Connected", "Conectado");
        return new Notice(text, current.Percent, NotificationEngine.ToneOf(current.Percent, false), false);
    }

    void ShowBattery() => toast.Push(Describe());
    void UpdatePin() => toast.Pin(steamMenuOpen && settings.ShowInSteamMenu && current.Link != Link.None ? Describe() : null);

    // ------------------------------------------------------------ drawing

    void Paint()
    {
        using var bmp = new D.Bitmap(32, 32);
        using (var g = D.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = D.Drawing2D.SmoothingMode.AntiAlias;
            var tone = current.Link == Link.None ? Theme.Muted : Theme.Of(NotificationEngine.ToneOf(current.Percent, current.Charging));
            var c = ((System.Windows.Media.SolidColorBrush)tone).Color;
            using var pen = new D.Pen(D.Color.White, 2.5f);
            using var brush = new D.SolidBrush(D.Color.FromArgb(c.R, c.G, c.B));
            g.DrawRectangle(pen, 2, 8, 25, 16);
            g.FillRectangle(D.Brushes.White, 28, 13, 3, 6);
            float w = current.Link == Link.None ? 0 : current.Percent is int p ? 20f * p / 100 : 20;
            if (w > 0) g.FillRectangle(brush, 5, 11, w, 10);
        }
        nint h = bmp.GetHicon();
        var old = drawn;
        icon.Icon = drawn = (D.Icon)D.Icon.FromHandle(h).Clone();
        DestroyIcon(h);
        old?.Dispose();
    }
    [DllImport("user32")] static extern bool DestroyIcon(nint h);

    public void Dispose() { icon.Visible = false; icon.Dispose(); steam.Dispose(); monitor?.Dispose(); }
}
