using System.Runtime.InteropServices;
using System.Windows;
using D = System.Drawing;
using F = System.Windows.Forms;

namespace Ultimate2CBattery;

/// <summary>The icon next to the clock: its menu, the battery drawing, and the wiring between monitor, engine and notices.</summary>
public sealed class TrayIcon : ICustomizable, IDisposable
{
    readonly Application app;
    readonly AppSettings settings = AppSettings.Load();
    readonly NotificationEngine engine = new();
    readonly ThemeStore themes = new(AppSettings.Themes);
    readonly Palette look;
    readonly TrayMenuLook menuLook;
    readonly ToastWindow toast;
    AppTheme theme;
    CustomizeWindow? customize;
    Notice? held;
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
        theme = themes.Load(settings.Theme);
        look = new Palette(theme.App);
        menuLook = new TrayMenuLook(theme.Menu);
        toast = new ToastWindow(settings, theme);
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
        var menu = new F.ContextMenuStrip { Renderer = menuLook };
        menu.Items.Add(status);
        menu.Items.Add(new F.ToolStripSeparator());
        Add(menu.Items, Loc.T("Show battery", "Ver bateria"), ShowBattery);
        Add(menu.Items, Loc.T("Test notification", "Testar aviso"), () => toast.Push(new Notice(NoticeKind.Connected, Loc.T("Connected · 82%", "Conectado · 82%"), 82)));
        Add(menu.Items, Loc.T("Set up L4 and R4…", "Configurar L4 e R4…"), OpenPaddles);

        Add(menu.Items, Loc.T("Customize interface…", "Customizar interface…"), OpenCustomize);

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

    public void OpenCustomize()
    {
        if (customize is { IsLoaded: true }) { customize.Activate(); return; }
        customize = new CustomizeWindow(settings, themes, this);
        customize.Show();
        customize.Activate();
    }

    void ICustomizable.Wear(AppTheme worn)
    {
        theme = worn;
        look.Load(theme.App);
        menuLook.Style = theme.Menu;
        toast.Use(theme);
        if (paddles is { IsLoaded: true }) paddles.Use(theme);
        Paint();
    }
    void ICustomizable.Hold(Notice? notice) { held = notice; UpdatePin(); }
    void ICustomizable.Moved() => toast.Refresh();
    public event Action? AppWindowChanged;
    bool ICustomizable.AppWindow
    {
        get => paddles is { IsLoaded: true };
        set { if (value) OpenPaddles(); else paddles?.Close(); }
    }

    public void OpenPaddles()
    {
        if (paddles is { IsLoaded: true }) { paddles.Activate(); return; }
        paddles = new PaddleWindow(settings, look, theme);
        paddles.Closed += (_, _) => app.Dispatcher.BeginInvoke(() => AppWindowChanged?.Invoke());
        paddles.Show();
        paddles.Activate();
        AppWindowChanged?.Invoke();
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
        toast.Push(new Notice(NoticeKind.Turbo, Loc.T($"{which} turbo is off", $"Turbo do {which} desligado"), null));
    }

    Notice Describe()
    {
        int? p = current.Percent;
        if (current.Link == Link.None) return new Notice(NoticeKind.Disconnected, Loc.T("Disconnected", "Desconectado"), null);
        string charging = Loc.T("Charging", "Carregando");
        if (current.Charging) return new Notice(NotificationEngine.LevelOf(p, true), p >= 100 ? Loc.T("Fully charged", "Carga completa") : p is null ? charging : $"{charging} · {p}%", p);
        return p is null ? new Notice(NoticeKind.Connected, Loc.T("Connected", "Conectado"), null) : new Notice(NotificationEngine.LevelOf(p, false), Loc.T($"Battery {p}%", $"Bateria {p}%"), p);
    }

    void ShowBattery() => toast.Push(Describe());
    void UpdatePin() => toast.Pin(held ?? (steamMenuOpen && settings.ShowInSteamMenu && current.Link != Link.None ? Describe() : null));

    // ------------------------------------------------------------ drawing

    void Paint()
    {
        using var bmp = new D.Bitmap(32, 32);
        using (var g = D.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = D.Drawing2D.SmoothingMode.AntiAlias;
            string hex = theme.ColorOf(current.Link == Link.None ? NoticeKind.Disconnected : NotificationEngine.LevelOf(current.Percent, current.Charging));
            var (cr, cg, cb) = ColorMath.Rgb(hex);
            using var pen = new D.Pen(D.Color.White, 2.5f);
            using var brush = new D.SolidBrush(D.Color.FromArgb(cr, cg, cb));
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
