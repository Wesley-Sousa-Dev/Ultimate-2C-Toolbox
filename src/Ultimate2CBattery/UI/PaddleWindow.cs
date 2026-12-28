using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Ultimate2CBattery;

/// <summary>
/// L4 and R4 assistant. The controller itself stores the mapping, through a button combination: this window explains the
/// steps and checks the result over XInput. No command is sent to the controller.
/// </summary>
public sealed class PaddleWindow : Window
{
    readonly AppSettings settings;
    readonly StackPanel body = new();
    readonly TextBlock title = new() { FontSize = 28, FontWeight = FontWeights.Bold, Margin = new(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap };
    readonly TextBlock hint = new() { FontSize = 14, Margin = new(0, 16, 0, 0), TextWrapping = TextWrapping.Wrap };
    readonly DispatcherTimer nav = new() { Interval = TimeSpan.FromMilliseconds(30) };
    readonly Palette look;
    readonly AppFrame frame;
    readonly GamepadDrawing drawing;
    Btn before = (Btn)uint.MaxValue;
    long navQuietUntil;
    Action? back;
    CancellationTokenSource? test;
    string paddle = "R4";
    MapMode mode;
    Btn chosen;

    public PaddleWindow(AppSettings settings, Palette look, AppTheme theme)
    {
        this.settings = settings; this.look = look;
        drawing = new(look); hint.Foreground = look.Muted;
        Title = Loc.T("Ultimate 2C · L4 and R4", "Ultimate 2C · L4 e R4");
        Width = 980; Height = 640; MinWidth = 860; MinHeight = 600; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        // A single sheet, without the Windows title bar: drag it from anywhere, resize it from the edges.
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        System.Windows.Shell.WindowChrome.SetWindowChrome(this, new() { CaptionHeight = 0, ResizeBorderThickness = new(8), GlassFrameThickness = new(0), CornerRadius = new(0) });
        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        Foreground = look.Text; FontFamily = Theme.Font;

        var caption = new TextBlock { Text = Loc.T("L4 and R4 are on top, next to L1 and R1", "L4 e R4 ficam em cima, ao lado do L1 e do R1"), Foreground = look.Muted, HorizontalAlignment = HorizontalAlignment.Center };
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 36, 0) };
        left.Children.Add(drawing); left.Children.Add(caption);

        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(title); right.Children.Add(body); right.Children.Add(hint);
        var grid = new Grid { Margin = new(36) };
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); grid.ColumnDefinitions.Add(new());
        var scroll = new ScrollViewer { Content = right, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        Grid.SetColumn(scroll, 1);
        grid.Children.Add(left); grid.Children.Add(scroll);
        var stack = new Grid();
        stack.Children.Add(grid); stack.Children.Add(TitleButtons());
        Content = frame = new AppFrame(look, stack);
        Use(theme);

        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { GoBack(); e.Handled = true; } };
        foreach (var c in new[] { settings.L4, settings.R4 }) if (c is { Mode: MapMode.AutoTurbo, TurboLost: false }) noisy |= c.Buttons;
        nav.Tick += (_, _) => Navigate();
        nav.Start();
        Closed += (_, _) => { nav.Stop(); test?.Cancel(); };
        Home();
    }

    /// <summary>The colors change through the palette; this changes the images behind.</summary>
    public void Use(AppTheme theme) => frame.Use(theme);

    StackPanel TitleButtons()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new(0, 10, 12, 0) };
        void Add(string sign, string name, Action click)
        {
            var b = FlatButton.Create(sign, click, 38, look);
            b.Focusable = false; b.FontSize = 14; b.Height = 30; b.Padding = new(0, 4, 0, 4); b.Margin = new(4, 0, 0, 0); b.Background = Brushes.Transparent; b.BorderBrush = Brushes.Transparent; b.ToolTip = name;
            b.MouseEnter += (_, _) => b.Background = look.Line; b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
            System.Windows.Automation.AutomationProperties.SetName(b, name);
            row.Children.Add(b);
        }
        Add("—", Loc.T("Minimize", "Minimizar"), () => WindowState = WindowState.Minimized);
        Add("✕", Loc.T("Close", "Fechar"), Close);
        return row;
    }

    void Highlight(string? which, bool mapping = false, bool star = false) => drawing.Highlight(which != "R4", which != "L4", mapping, star);

    // ------------------------------------------------------------ navigation with the controller

    void GoBack() { test?.Cancel(); if (back != null) back(); else Close(); }

    /// <summary>During the step-by-step the buttons are used for mapping, so they do not navigate: only Menu + View together moves on.</summary>
    bool mapping;
    /// <summary>Buttons on auto turbo: they arrive by themselves all the time and must not navigate.</summary>
    Btn noisy;
    const Btn Go = Btn.Menu | Btn.View;

    void Navigate()
    {
        if (test != null || !IsActive || Environment.TickCount64 < navQuietUntil) { before = (Btn)uint.MaxValue; return; }
        Btn now = (GamepadReader.Read() ?? 0) & ~noisy, old = before, hit = now & ~old;
        before = now;
        if (hit == 0) return;
        var focus = Keyboard.FocusedElement as UIElement;
        void Click() { if (focus is Button b) b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); else FocusFirst(); }
        if (now == Go) { if (mapping) Test(); else Click(); return; }
        if (mapping) return;
        if (hit.HasFlag(Btn.B)) { GoBack(); return; }
        if (hit.HasFlag(Btn.A)) { Click(); return; }
        FocusNavigationDirection? d = hit.HasFlag(Btn.Up) ? FocusNavigationDirection.Up : hit.HasFlag(Btn.Down) ? FocusNavigationDirection.Down
            : hit.HasFlag(Btn.Left) ? FocusNavigationDirection.Left : hit.HasFlag(Btn.Right) ? FocusNavigationDirection.Right : null;
        if (d is { } dir) { if (focus is Button) focus.MoveFocus(new TraversalRequest(dir)); else FocusFirst(); }
    }

    void FocusFirst() => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
    {
        foreach (var e in body.Children)
        {
            var b = e as Button ?? (e as Panel)?.Children.OfType<Button>().FirstOrDefault();
            if (b != null) { Keyboard.Focus(b); return; }
        }
    });

    // ------------------------------------------------------------ building blocks

    static string ChooseAndBack => Loc.T("A or Enter: choose   ·   B or Esc: back", "A ou Enter: escolher   ·   B ou Esc: voltar");

    void Page(string heading, Action? goBack, string? hints = null)
    {
        test = null; mapping = false; body.Children.Clear(); title.Text = heading; back = goBack; hint.Text = hints ?? ChooseAndBack;
        navQuietUntil = Environment.TickCount64 + 150;
        FocusFirst();
    }

    TextBlock Say(string text, Brush? color = null, double size = 17)
    {
        var t = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = size, Foreground = color ?? look.Text, Margin = new(0, 6, 0, 6) };
        body.Children.Add(t);
        return t;
    }

    void Option(string text, Action click) => body.Children.Add(FlatButton.Create(text, click, null, look));

    // ------------------------------------------------------------ pages

    static string Describe(PaddleConfig? c)
    {
        if (c == null) return Loc.T("no confirmed setting", "nenhuma configuração confirmada");
        string buttons = GamepadReader.Text(c.Buttons);
        string what = c.Mode switch
        {
            MapMode.Clear => Loc.T("cleared", "limpo"),
            MapMode.Turbo => Loc.T($"{buttons} with turbo", $"{buttons} com turbo"),
            MapMode.AutoTurbo => Loc.T($"{buttons} with auto turbo", $"{buttons} com turbo automático"),
            _ => buttons,
        };
        string lost = c.TurboLost ? Loc.T(" (turbo lost on disconnect: redo the star step)", " (turbo perdido ao desconectar: refaça a etapa da estrela)") : "";
        return what + lost + Loc.T($", on {c.ConfirmedAt.ToString("MMM d, HH:mm", CultureInfo.InvariantCulture)}", $", em {c.ConfirmedAt.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture)}");
    }

    void Home()
    {
        Page(Loc.T("Which button do you want to set up?", "Qual botão configurar?"), null, Loc.T("A or Enter: choose   ·   B or Esc: close", "A ou Enter: escolher   ·   B ou Esc: fechar"));
        Highlight(null);
        foreach (string p in new[] { "L4", "R4" }) Option(p, () => { paddle = p; Highlight(p); Modes(); });
        Say(Loc.T("Last setting confirmed here", "Última configuração confirmada aqui"), look.Accent, 15);
        Say($"L4: {Describe(settings.L4)}\nR4: {Describe(settings.R4)}", null, 15);
        Say(Loc.T("The app cannot read what is stored in the controller; it only remembers the last test that passed.", "O programa não consegue ler o que está gravado no controle; ele só lembra do último teste que deu certo."), look.Muted, 14);
    }

    void Modes()
    {
        Page(Loc.T($"{paddle}: what should it do?", $"{paddle}: o que ele deve fazer?"), Home);
        Highlight(paddle);
        void Pick(string text, MapMode m) => Option(text, () => { mode = m; chosen = 0; if (m == MapMode.Clear) Steps(); else Buttons(); });
        Pick(Loc.T("One button", "Um botão"), MapMode.Single);
        Pick(Loc.T("Button combo (e.g. A + B)", "Conjunto de botões (ex.: A + B)"), MapMode.Combo);
        Pick(Loc.T("Turbo: repeats while you hold it", "Turbo: repete enquanto você segura"), MapMode.Turbo);
        Pick(Loc.T("Auto turbo: repeats on its own", "Turbo automático: repete sozinho"), MapMode.AutoTurbo);
        Pick(Loc.T("Clear", "Limpar"), MapMode.Clear);
    }

    void Buttons()
    {
        bool combo = mode == MapMode.Combo, turbo = mode is MapMode.Turbo or MapMode.AutoTurbo;
        Page(combo ? Loc.T("Choose the buttons", "Escolha os botões") : Loc.T("Choose the button", "Escolha o botão"), Modes);
        Highlight(paddle);
        Say(Loc.T("Controller buttons only. Keyboard keys and stick movements are not supported.", "Só botões do controle. Teclas do teclado e movimentos dos analógicos não são suportados.")
            + (turbo ? Loc.T(" D-pad, View, Menu and Home do not support turbo.", " D-pad, View, Menu e Home não aceitam turbo.") : ""), look.Muted, 14);
        string atLeastTwo = Loc.T("Choose at least two", "Escolha pelo menos dois");
        var wrap = new WrapPanel();
        Button? go = null;
        foreach (var (b, name) in GamepadReader.Names)
        {
            if (turbo && GamepadReader.NoTurbo.HasFlag(b)) continue;
            Button? k = null;
            k = FlatButton.Create(name, () =>
            {
                if (!combo) { chosen = b; Steps(); return; }
                chosen ^= b;
                k!.Background = chosen.HasFlag(b) ? look.Line : look.Panel;
                go!.IsEnabled = System.Numerics.BitOperations.PopCount((uint)chosen) >= 2;
                ((TextBlock)go.Content).Text = go.IsEnabled ? Loc.T($"Continue with {GamepadReader.Text(chosen)}", $"Continuar com {GamepadReader.Text(chosen)}") : atLeastTwo;
            }, 78, look);
            wrap.Children.Add(k);
        }
        body.Children.Add(wrap);
        if (combo) { go = FlatButton.Create(atLeastTwo, Steps, null, look); go.IsEnabled = false; body.Children.Add(go); }
    }

    void Steps()
    {
        Page(Loc.T("Do this on the controller", "Faça no controle"), mode == MapMode.Clear ? Modes : Buttons,
            Loc.T("On the controller: Menu (+) and View (−) together: test   ·   Enter: choose   ·   Esc: back", "No controle: Menu (+) e View (−) juntos: testar   ·   Enter: escolher   ·   Esc: voltar"));
        mapping = true;
        Highlight(paddle, true, mode is MapMode.Turbo or MapMode.AutoTurbo);
        string b = GamepadReader.Text(chosen);
        if (mode == MapMode.Clear)
        {
            Say(Loc.T($"1.  Hold {paddle}.\n2.  Without letting go, press the mapping button (square).\n3.  Let go of everything.",
                $"1.  Segure {paddle}.\n2.  Sem soltar, aperte o botão de mapeamento (quadrado).\n3.  Solte tudo."));
            Say(Loc.T($"If it does not clear, repeat the original steps: hold {paddle} + the button that was mapped and press the square.",
                $"Se não limpar, repita o procedimento original: segure {paddle} + o botão que estava mapeado e aperte o quadrado."), look.Muted, 14);
        }
        else
        {
            Say(Loc.T($"1.  Hold {paddle} + {b}.\n2.  Without letting go, press the mapping button (square).\n3.  Let go of everything.",
                $"1.  Segure {paddle} + {b}.\n2.  Sem soltar, aperte o botão de mapeamento (quadrado).\n3.  Solte tudo."));
            Say(Loc.T($"The mapping light blinks when you use the configured {paddle}.", $"A luz de mapeamento pisca quando você usa o {paddle} configurado."), look.Muted, 14);
            if (mode is MapMode.Turbo or MapMode.AutoTurbo) TurboSteps(b, mode == MapMode.AutoTurbo);
        }
        Say(Loc.T("The controller buttons do not navigate on this screen, so you can hold any of them, including A and B.", "Nesta tela os botões do controle não navegam, para você poder segurar qualquer um, inclusive A e B."), look.Muted, 14);
        Option(Loc.T("Done, test it", "Pronto, testar"), Test);
        Option(Loc.T("Back", "Voltar"), GoBack);
    }

    void TurboSteps(string b, bool auto)
    {
        Say(auto ? Loc.T("Then turn on auto turbo", "Depois, ligue o turbo automático") : Loc.T("Then turn on turbo", "Depois, ligue o turbo"), look.Accent);
        Say(Loc.T($"4.  Hold {paddle} and press the star {(auto ? "TWICE" : "ONCE")}.", $"4.  Segure {paddle} e aperte a estrela {(auto ? "DUAS vezes" : "UMA vez")}."));
        Say(auto
            ? Loc.T($"{b} keeps repeating without you holding {paddle}.", $"O {b} fica se repetindo sem você segurar o {paddle}.")
            : Loc.T($"{b} repeats only while you hold {paddle}.", $"O {b} se repete só enquanto você segura o {paddle}."), look.Muted, 14);
        Say(Loc.T($"To turn it off: hold {paddle} and press the star. Turbo is lost when the controller turns off or disconnects.",
            $"Para desligar: segure {paddle} e aperte a estrela. O turbo se perde quando o controle desliga ou desconecta."), look.Muted, 14);
    }

    // ------------------------------------------------------------ test

    static string Received(Btn b) => Loc.T("Received: ", "Recebido: ") + GamepadReader.Text(b);

    async void Test()
    {
        Page(Loc.T("Test", "Teste"), Steps, Loc.T("Esc: cancel the test", "Esc: cancelar o teste"));
        if (GamepadReader.Read() == null)
        {
            Say(Loc.T("No XInput controller found. Turn the controller on over 2.4 GHz in X-input mode (hold X + Home when turning it on) and try again.",
                "Nenhum controle XInput encontrado. Ligue o controle em 2.4 GHz no modo X-input (segure X + Home ao ligar) e tente de novo."), look.Highlight);
            Option(Loc.T("Try again", "Tentar de novo"), Test);
            return;
        }
        var cts = test = new CancellationTokenSource();
        var order = Say(Loc.T("Let go of all buttons…", "Solte todos os botões…"), look.Accent, 22);
        var live = Say("", null, 18);
        string b = GamepadReader.Text(chosen);
        try
        {
            string? problem; string result; PressStats held = new(), released = new();
            if (mode == MapMode.Clear)
            {
                await Idle(cts.Token);
                order.Text = Loc.T($"Press {paddle} three times and then press A", $"Aperte {paddle} três vezes e, por fim, aperte A");
                // The final A proves the controller was responding while L4/R4 sent nothing.
                bool gotA = await Sample(TimeSpan.FromSeconds(20), cts.Token, s => { if (s == Btn.A) return true; held.Add(s); live.Text = Received(held.Seen); return false; });
                problem = gotA ? MappingCheck.Verify(mode, 0, held, released) : Loc.T("The test did not receive the final A.", "O teste não recebeu o A final.");
                result = Loc.T($"Received from {paddle}: ", $"Recebido do {paddle}: ") + GamepadReader.Text(held.Seen);
            }
            else
            {
                if (mode != MapMode.AutoTurbo) await Idle(cts.Token);
                order.Text = Loc.T($"Hold {paddle} and don't let go", $"Segure {paddle} e não solte");
                if (!await Sample(TimeSpan.FromSeconds(20), cts.Token, s => s != 0)) problem = Loc.T("No button reached the PC in 20 seconds.", "Nenhum botão chegou ao PC em 20 segundos.");
                else
                {
                    await Sample(TimeSpan.FromSeconds(2.5), cts.Token, s => { held.Add(s); live.Text = $"{Received(held.Seen)}   ·   {held.MaxPresses}×"; return false; });
                    order.Text = Loc.T("Now let go", "Agora solte");
                    await Task.Delay(1500, cts.Token);
                    await Sample(TimeSpan.FromSeconds(2), cts.Token, s => { released.Add(s); return false; });
                    problem = MappingCheck.Verify(mode, chosen, held, released);
                }
                result = Received(held.Seen) + Loc.T($"   ·   holding: {held.MaxPresses}×   ·   released: {released.MaxPresses}×", $"   ·   segurando: {held.MaxPresses}×   ·   solto: {released.MaxPresses}×");
            }

            string original = "";
            if (problem == null && mode == MapMode.Turbo)
            {
                order.Text = Loc.T($"Now hold {b} itself, without {paddle}", $"Agora segure o próprio {b}, sem o {paddle}");
                var own = new PressStats();
                if (await Sample(TimeSpan.FromSeconds(12), cts.Token, s => s != 0))
                {
                    await Sample(TimeSpan.FromSeconds(2), cts.Token, s => { own.Add(s); return false; });
                    original = own.Repeating ? Loc.T($"The original {b} button also got turbo.", $"O botão {b} original também ficou com turbo.") : Loc.T($"The original {b} button still works normally.", $"O botão {b} original continua normal.");
                }
                else original = Loc.T($"The original {b} button was not tested.", $"O botão {b} original não foi testado.");
            }
            else if (problem == null && mode == MapMode.AutoTurbo)
                original = Loc.T($"With auto turbo on, the original {b} button cannot be checked separately.", $"Com a repetição ativa, não dá para conferir o botão {b} original separadamente.");

            noisy = released.Repeating ? released.Seen : 0;
            Result(problem, result, original);
        }
        catch (OperationCanceledException) { }
    }

    void Result(string? problem, string result, string original)
    {
        Page(problem == null ? Loc.T("Confirmed", "Confirmado") : Loc.T("Not right yet", "Ainda não está certo"), Steps,
            noisy == 0 ? null : Loc.T("Menu (+) and View (−) together, or Enter: choose   ·   Esc: back", "Menu (+) e View (−) juntos, ou Enter: escolher   ·   Esc: voltar"));
        if (problem == null)
        {
            var saved = new PaddleConfig(mode, chosen, DateTime.Now);
            if (paddle == "L4") settings.L4 = saved; else settings.R4 = saved;
            settings.Save();
            string b = GamepadReader.Text(chosen);
            Say(mode is MapMode.Single or MapMode.Combo ? Loc.T($"{paddle} now does the same as {b}.", $"O {paddle} agora faz o mesmo que o {b}.") : $"{paddle}: {Describe(saved)}", look.Success, 20);
        }
        else Say(problem, look.Highlight, 20);
        Say(result, look.Muted, 15);
        if (original != "") Say(original, null, 16);
        if (problem != null)
        {
            Option(Loc.T("See the steps again", "Ver os passos de novo"), Steps);
            Option(Loc.T("Test again", "Testar de novo"), Test);
        }
        Option(Loc.T("Back to start", "Início"), Home);
    }

    static Task Idle(CancellationToken c) => Sample(TimeSpan.FromSeconds(5), c, s => s == 0);

    /// <summary>Samples XInput about every 4 ms until the time is up, or until the function returns true.</summary>
    static async Task<bool> Sample(TimeSpan time, CancellationToken c, Func<Btn, bool> step)
    {
        var ui = Dispatcher.CurrentDispatcher;
        return await Task.Run(() =>
        {
            timeBeginPeriod(1);
            try
            {
                Btn last = (Btn)uint.MaxValue;
                for (var w = Stopwatch.StartNew(); w.Elapsed < time;)
                {
                    c.ThrowIfCancellationRequested();
                    Btn now = GamepadReader.Read() ?? 0;
                    if (now != last) { last = now; if (ui.Invoke(() => step(now))) return true; }
                    Thread.Sleep(4);
                }
                return false;
            }
            finally { timeEndPeriod(1); }
        }, c);
    }
    [DllImport("winmm")] static extern int timeBeginPeriod(int ms);
    [DllImport("winmm")] static extern int timeEndPeriod(int ms);
}
