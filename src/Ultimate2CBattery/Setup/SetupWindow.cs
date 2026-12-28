using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Ultimate2CBattery;

/// <summary>The setup wizard. This file holds the window and its building blocks; the pages are in SetupWindow.Pages.cs.</summary>
public sealed partial class SetupWindow : Window
{
    readonly string? scenario;
    readonly bool demo;
    readonly PatchToolRunner? tool;
    readonly Func<string, Action<string>?, Task<(int Exit, string Output)>> run;
    readonly TextBlock step = new() { FontSize = 14, Foreground = Theme.Blue, FontWeight = FontWeights.SemiBold };
    readonly TextBlock title = new() { FontSize = 28, FontWeight = FontWeights.Bold, Margin = new(0, 4, 0, 14), TextWrapping = TextWrapping.Wrap };
    readonly StackPanel body = new();
    readonly StackPanel footer = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
    bool busy;
    int page;

    /// <param name="scenario">Null for a real installation; otherwise a demo scenario (see <see cref="DemoPatchTool"/>).</param>
    public SetupWindow(string? scenario)
    {
        this.scenario = scenario;
        demo = scenario != null;
        if (demo) run = DemoPatchTool.Runner(scenario!);
        else { tool = new PatchToolRunner(); run = tool.Run; }

        Title = Loc.T("Ultimate 2C Battery · Setup", "Ultimate 2C Battery · Instalação")
            + (demo ? Loc.T(" · DEMO (nothing is written or installed)", " · DEMONSTRAÇÃO (nada é gravado nem instalado)") : "");
        Width = 820; Height = 620; ResizeMode = ResizeMode.CanMinimize; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Theme.Dark; Foreground = Theme.Text; FontFamily = Theme.Font;

        var top = new StackPanel(); top.Children.Add(step); top.Children.Add(title);
        var dock = new DockPanel { Margin = new(40, 30, 40, 24) };
        DockPanel.SetDock(footer, Dock.Bottom);
        DockPanel.SetDock(top, Dock.Top);
        dock.Children.Add(footer); dock.Children.Add(top);
        dock.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        Content = dock;

        Closing += (_, e) =>
        {
            if (!busy) return;
            e.Cancel = true;
            MessageBox.Show(this, Loc.T("The controller or the dongle is being checked or written. Wait for it to finish before closing.", "O controle ou o dongle está sendo verificado ou gravado. Espere terminar para fechar."),
                "Ultimate 2C Battery", MessageBoxButton.OK, MessageBoxImage.Warning);
        };
        Closed += (_, _) => Application.Current.Shutdown();
        Welcome();
    }

    /// <summary>Starts a new page and returns its number, so a page in the background can tell it was left.</summary>
    int Page(string where, string heading)
    {
        step.Text = where; title.Text = heading; body.Children.Clear(); footer.Children.Clear();
        return ++page;
    }

    TextBlock Say(string text, Brush? color = null, double size = 17)
    {
        var t = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = size, Foreground = color ?? Theme.Text, Margin = new(0, 0, 0, 12) };
        body.Children.Add(t);
        return t;
    }

    Button Foot(string text, Action click, bool main = false)
    {
        var b = FlatButton.Create(text, click);
        b.Margin = new(12, 12, 0, 0);
        if (main) { b.Background = Theme.Line; Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => b.Focus()); }
        footer.Children.Add(b);
        return b;
    }

    /// <summary>One task at a time, with a progress bar, keeping the PC awake and the window open.</summary>
    async Task<T> Work<T>(Func<Action<string>, Action<string>, Task<T>> job, bool dryRun)
    {
        var text = Say(Loc.T("Preparing…", "Preparando…"), Theme.Blue);
        var bar = new ProgressBar { Height = 10, Maximum = 100, Foreground = Theme.Blue, Background = Theme.Panel, BorderThickness = new(0), Margin = new(0, 0, 0, 16) };
        body.Children.Add(bar);
        Say(Loc.T("Do not unplug the cable or the dongle, and do not turn off the PC. It is normal for Windows to say the device was disconnected and came back.",
            "Não desconecte o cabo nem o dongle, e não desligue o PC. É normal o Windows avisar que o aparelho saiu e voltou."), Theme.Yellow);
        busy = true;
        SetThreadExecutionState(0x80000001);
        try
        {
            return await job(s => text.Text = s, output =>
            {
                double p = FirmwareWriter.Progress(output, dryRun);
                bar.Value = p;
                if (p > 0) text.Text = output.Contains("writing") ? Loc.T("Writing and verifying…", "Gravando e conferindo…")
                    : output.Contains("read 2/2") ? Loc.T("Backup: second read, to compare…", "Backup: segunda leitura, para comparar…")
                    : Loc.T("Backup: first read…", "Backup: primeira leitura…");
            });
        }
        finally { busy = false; SetThreadExecutionState(0x80000000); }
    }
    [DllImport("kernel32")] static extern uint SetThreadExecutionState(uint flags);

    void Failure(string heading, string text, Action retry)
    {
        Page(Loc.T("Stopped", "Interrompido"), heading);
        Say(text, Theme.Yellow);
        if (tool != null) Say(Loc.T("Log: ", "Registro: ") + tool.LastLog, Theme.Muted, 13);
        Foot(OnlyAppText, InstallOnly);
        Foot(RetryText, retry, true);
    }

    static string OnlyAppText => Loc.T("Install notifications only", "Só instalar os avisos");
    static string RetryText => Loc.T("Try again", "Tentar de novo");
    static string CancelText => Loc.T("Cancel", "Cancelar");
}
