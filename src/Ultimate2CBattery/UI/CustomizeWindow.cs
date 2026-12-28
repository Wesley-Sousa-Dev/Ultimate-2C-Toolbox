using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Ultimate2CBattery;

/// <summary>What the customization window needs from the running app.</summary>
public interface ICustomizable
{
    /// <summary>Shows a theme everywhere at once, without saving it.</summary>
    void Wear(AppTheme theme);
    /// <summary>Keeps a notice on screen (null = release).</summary>
    void Hold(Notice? notice);
    void Moved();
    /// <summary>Whether the L4 and R4 window is open; it can be opened and closed from here.</summary>
    bool AppWindow { get; set; }
    event Action? AppWindowChanged;
}

/// <summary>
/// "Customize interface": chooses, creates and shares themes. Always works on a copy, shown live; nothing is written until Save.
/// This window keeps the Steam look, so a theme that cannot be read can still be fixed.
/// </summary>
public sealed class CustomizeWindow : Window
{
    readonly AppSettings settings;
    readonly ThemeStore store;
    readonly ICustomizable app;
    readonly ComboBox themes = new() { MinWidth = 230, VerticalAlignment = VerticalAlignment.Center };
    readonly ListBox pages = new() { Background = Brushes.Transparent, BorderThickness = new(0), Width = 230 };
    readonly StackPanel body = new() { Margin = new(0, 0, 14, 0) };
    readonly Border stage = new() { CornerRadius = new(6), Background = Checkers(), Margin = new(0, 0, 0, 14), ClipToBounds = true };
    readonly DispatcherTimer redraw = new() { Interval = TimeSpan.FromMilliseconds(40) };
    readonly AppPreview appPreview = new();
    readonly Button rename, delete, save, test;
    readonly DispatcherTimer tour = new() { Interval = TimeSpan.FromSeconds(2.5) };
    readonly TrayMenuPreview menuPreview = new();
    readonly (double Top, double Right, double Scale) position;
    AppTheme draft;
    string original;
    NoticeKind? kind;
    enum Page { Notices, App, Menu, Position }
    Page page;
    bool loading, testing;
    int turn;

    public CustomizeWindow(AppSettings settings, ThemeStore store, ICustomizable app)
    {
        this.settings = settings; this.store = store; this.app = app;
        position = (settings.Top, settings.Right, settings.Scale);
        draft = store.Load(settings.Theme); original = draft.ToJson();
        Title = Loc.T("Ultimate 2C · Customize interface", "Ultimate 2C · Customizar interface");
        Look.Dark(this);
        Width = 1040; Height = 740; MinWidth = 900; MinHeight = 560; WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var top = new WrapPanel { Margin = new(0, 0, 0, 16) };
        top.Children.Add(Look.Text(Loc.T("Theme", "Tema"), 15, null, new(0, 0, 10, 0), true));
        top.Children.Add(themes);
        Button Tool(string text, Action click, string tip) { var b = Look.Button(text, click); b.Margin = new(8, 0, 0, 0); b.ToolTip = tip; top.Children.Add(b); return b; }
        Tool(Loc.T("New", "Novo"), New, Loc.T("Creates a theme from the one on screen", "Cria um tema a partir do que está na tela"));
        rename = Tool(Loc.T("Rename", "Renomear"), Rename, Loc.T("Changes the name of this theme", "Muda o nome deste tema"));
        delete = Tool(Loc.T("Delete", "Excluir"), Delete, Loc.T("Deletes this theme from the PC", "Apaga este tema do PC"));
        Tool(Loc.T("Import…", "Importar…"), Import, Loc.T("Checks and opens a theme someone shared with you. Be careful with themes from the internet", "Verifica e abre um tema que alguém compartilhou com você. Cuidado com temas da internet"));
        Tool(Loc.T("Export…", "Exportar…"), Export, Loc.T("Saves this theme in one file, to share", "Salva este tema em um arquivo, para compartilhar"));

        save = Look.Button(Loc.T("Save and use", "Salvar e usar"), () => Save(), true);
        test = Look.Button("", () =>
        {
            if (page == Page.App) app.AppWindow = !app.AppWindow; else testing = !testing;
            turn = 0; OnScreen();
        });
        var close = Look.Button(Loc.T("Close", "Fechar"), Close);
        var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 14, 0, 0) };
        foreach (var b in new[] { close, test, save }) { b.Margin = new(8, 0, 0, 0); foot.Children.Add(b); }

        AddPage(Loc.T("NOTIFICATIONS", "NOTIFICAÇÕES"), null);
        AddPage(Loc.T("All", "Todas"), () => (page, kind) = (Page.Notices, null));
        foreach (var k in Enum.GetValues<NoticeKind>()) AddPage(Label(k), () => (page, kind) = (Page.Notices, k));
        AddPage(Loc.T("APP", "PROGRAMA"), null);
        AddPage(Loc.T("L4 and R4 window", "Janela do L4 e R4"), () => (page, kind) = (Page.App, null));
        AddPage(Loc.T("Tray icon menu", "Menu do ícone da bandeja"), () => (page, kind) = (Page.Menu, null));
        AddPage(Loc.T("Position and size", "Posição e tamanho"), () => (page, kind) = (Page.Position, NoticeKind.Connected));
        pages.SelectionChanged += (_, _) => { if (pages.SelectedItem is ListBoxItem { Tag: Action go }) { go(); if (page == Page.Position) testing = true; turn = 0; Build(); } };
        tour.Tick += (_, _) => { turn++; OnScreen(); };
        app.AppWindowChanged += OnScreen;

        var right = new DockPanel { Margin = new(18, 0, 0, 0) };
        DockPanel.SetDock(stage, Dock.Top);
        right.Children.Add(stage);
        right.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        var dock = new DockPanel { Margin = new(22) };
        DockPanel.SetDock(top, Dock.Top); DockPanel.SetDock(foot, Dock.Bottom); DockPanel.SetDock(pages, Dock.Left);
        dock.Children.Add(top); dock.Children.Add(foot); dock.Children.Add(pages); dock.Children.Add(right);
        Content = dock;

        redraw.Tick += (_, _) => { redraw.Stop(); Draw(); };
        themes.SelectionChanged += (_, _) => { if (!loading && themes.SelectedItem is ComboBoxItem { Tag: string id }) Switch(id); };
        Closing += (_, e) =>
        {
            if (!AskToSave()) { e.Cancel = true; return; }
            (settings.Top, settings.Right, settings.Scale) = Saved;
            app.Hold(null); app.Wear(store.Load(settings.Theme)); app.Moved();
        };
        Closed += (_, _) => { redraw.Stop(); tour.Stop(); app.AppWindowChanged -= OnScreen; };
        Saved = position;
        FillThemes();
        pages.SelectedIndex = 1;
    }

    (double Top, double Right, double Scale) Saved;

    // ------------------------------------------------------------ themes

    bool Dirty => draft.ToJson() != original || (settings.Top, settings.Right, settings.Scale) != Saved;

    void FillThemes()
    {
        loading = true;
        themes.Items.Clear();
        var all = store.List();
        if (all.All(t => t.Id != draft.Id)) all.Add((draft.Id, draft.Name, false));
        foreach (var (id, name, builtIn) in all) themes.Items.Add(new ComboBoxItem { Content = builtIn ? Loc.T($"{name}  (included)", $"{name}  (incluído)") : name, Tag = id, IsSelected = id == draft.Id });
        loading = false;
    }

    void Take(AppTheme theme, bool isNew = false)
    {
        draft = theme; original = isNew ? "" : draft.ToJson();
        FillThemes(); Build();
    }

    void Switch(string id)
    {
        if (id == draft.Id) return;
        if (!AskToSave()) { FillThemes(); return; }
        Take(store.Load(id));
    }

    /// <summary>False if the person changed their mind.</summary>
    bool AskToSave()
    {
        if (!Dirty) return true;
        var answer = MessageBox.Show(this, Loc.T("Save the changes?", "Salvar as alterações?"), Title, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        return answer == MessageBoxResult.No || (answer == MessageBoxResult.Yes && Save());
    }

    bool Save()
    {
        if (draft.ToJson() != original)
        {
            if (draft.BuiltIn)
            {
                // The included themes stay as they are: the changes go to a new one.
                string? name = AskName(Loc.T("Name of your theme", "Nome do seu tema"), store.FreeName(Loc.T("My theme", "Meu tema")));
                if (name == null) return false;
                draft.BuiltIn = false; draft.Id = ""; draft.Name = store.FreeName(name); // the same object: the open controls edit it
            }
            if (!Try(() => store.Save(draft))) return false;
        }
        settings.Theme = draft.Id; settings.Save();
        Saved = (settings.Top, settings.Right, settings.Scale);
        original = draft.ToJson();
        FillThemes(); Draw();
        return true;
    }

    void New()
    {
        if (AskName(Loc.T("Name of the new theme", "Nome do novo tema"), store.FreeName(Loc.T("My theme", "Meu tema"))) is not { } name) return;
        var theme = draft.Clone(); theme.BuiltIn = false; theme.Id = ""; theme.Name = store.FreeName(name);
        if (Try(() => store.Save(theme))) Take(theme);
    }

    void Rename()
    {
        if (AskName(Loc.T("New name", "Novo nome"), draft.Name) is not { } name || name == draft.Name) return;
        draft.Name = store.FreeName(name);
        FillThemes(); Draw();
    }

    void Delete()
    {
        if (MessageBox.Show(this, Loc.T($"Delete \"{draft.Name}\" and its images from this PC? This cannot be undone.", $"Excluir \"{draft.Name}\" e as imagens dele deste PC? Não dá para desfazer."), Title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        if (!Try(() => store.Delete(draft.Id))) return;
        if (settings.Theme == draft.Id) { settings.Theme = ThemePresets.Default; settings.Save(); }
        Take(store.Load(settings.Theme));
    }

    static string Filter => Loc.T("Theme", "Tema") + " (*.zip)|*.zip";

    async void Import()
    {
        if (!AskToSave()) return;
        var d = new OpenFileDialog { Filter = Filter, Title = Loc.T("Import theme", "Importar tema") };
        if (d.ShowDialog(this) != true) return;
        IsEnabled = false; Cursor = Cursors.Wait;
        string before = Title; Title = Loc.T("Checking the theme…", "Verificando o tema…");
        AppTheme? theme = null;
        try
        {
            theme = await Task.Run(() => ThemeStore.Open(d.FileName));
            foreach (byte[] image in theme.Files.Values) await LayerImages.Verify(image);
        }
        catch (Exception e) when (e is ThemeException or IOException or UnauthorizedAccessException) { theme = null; MessageBox.Show(this, e.Message, before, MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { IsEnabled = true; Cursor = null; Title = before; }
        if (theme != null && new ImportWindow(theme) { Owner = this }.ShowDialog() == true && Try(() => store.Import(theme))) Take(theme);
    }

    void Export()
    {
        var d = new SaveFileDialog { Filter = Filter, FileName = ThemeStore.Slug(draft.Name) + ".zip", Title = Loc.T("Export theme", "Exportar tema") };
        if (d.ShowDialog(this) == true) Try(() => ThemeStore.Export(draft, d.FileName));
    }

    bool Try(Action action)
    {
        try { action(); return true; }
        catch (Exception e) when (e is ThemeException or IOException or UnauthorizedAccessException) { MessageBox.Show(this, e.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning); return false; }
    }

    string? AskName(string question, string suggestion)
    {
        var w = new Window { Title = question, Owner = this, SizeToContent = SizeToContent.Height, Width = 400, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false };
        Look.Dark(w);
        var box = new TextBox { Text = suggestion, MaxLength = 40, FontSize = 16 };
        var ok = Look.Button("OK", () => w.DialogResult = true, true); ok.IsDefault = true; ok.HorizontalAlignment = HorizontalAlignment.Right; ok.Margin = new(0, 14, 0, 0);
        var cancel = new Button { IsCancel = true, Width = 0, Height = 0, Opacity = 0, Focusable = false };
        var all = new StackPanel { Margin = new(18) };
        all.Children.Add(Look.Text(question, 14, null, new(0, 0, 0, 8))); all.Children.Add(box); all.Children.Add(ok); all.Children.Add(cancel);
        w.Content = all; w.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        return w.ShowDialog() == true ? AppTheme.CleanName(box.Text) : null;
    }

    // ------------------------------------------------------------ preview

    static string Label(NoticeKind k) => k switch
    {
        NoticeKind.Connected => Loc.T("Connected", "Conectado"),
        NoticeKind.Disconnected => Loc.T("Disconnected", "Desconectado"),
        NoticeKind.Battery => Loc.T("Battery (and Steam menu)", "Bateria (e menu da Steam)"),
        NoticeKind.LowBattery => Loc.T("Low battery (25% or less)", "Bateria baixa (25% ou menos)"),
        NoticeKind.CriticalBattery => Loc.T("Almost empty (10% or less)", "Quase acabando (10% ou menos)"),
        NoticeKind.Charging => Loc.T("Charging", "Carregando"),
        NoticeKind.Charged => Loc.T("Fully charged", "Carga completa"),
        _ => Loc.T("Turbo turned off", "Turbo desligado"),
    };

    static Notice Sample(NoticeKind k) => k switch
    {
        NoticeKind.Connected => new(k, Loc.T("Connected · 82%", "Conectado · 82%"), 82),
        NoticeKind.Disconnected => new(k, Loc.T("Disconnected · 64%", "Desconectado · 64%"), 64),
        NoticeKind.Battery => new(k, Loc.T("Battery 50%", "Bateria 50%"), 50),
        NoticeKind.LowBattery => new(k, Loc.T("Battery 25%", "Bateria 25%"), 25),
        NoticeKind.CriticalBattery => new(k, Loc.T("Battery 10%", "Bateria 10%"), 10),
        NoticeKind.Charging => new(k, Loc.T("Charging · 75%", "Carregando · 75%"), 75),
        NoticeKind.Charged => new(k, Loc.T("Fully charged", "Carga completa"), 100),
        _ => new(k, Loc.T("L4 turbo is off", "Turbo do L4 desligado"), null),
    };

    /// <summary>Gray squares behind the preview, so transparency can be seen.</summary>
    static Brush Checkers()
    {
        var squares = new GeometryGroup { Children = { new RectangleGeometry(new(0, 0, 12, 12)), new RectangleGeometry(new(12, 12, 12, 12)) } };
        var drawing = new DrawingGroup { Children = { new GeometryDrawing(Theme.B("#5B6672"), null, new RectangleGeometry(new(0, 0, 24, 24))), new GeometryDrawing(Theme.B("#6C7885"), null, squares) } };
        return new DrawingBrush(drawing) { TileMode = TileMode.Tile, Viewport = new(0, 0, 24, 24), ViewportUnits = BrushMappingMode.Absolute };
    }

    void Changed() { redraw.Stop(); redraw.Start(); }

    /// <summary>
    /// Keeps on screen what the open page is about, until the person removes it. In "All", it goes through every situation.
    /// </summary>
    void OnScreen()
    {
        bool notices = page != Page.App && page != Page.Menu, on = page == Page.App ? app.AppWindow : testing;
        var all = Enum.GetValues<NoticeKind>();
        app.Hold(testing && notices ? Sample(kind ?? all[turn % all.Length]) : null);
        if (testing && notices && kind == null) tour.Start(); else tour.Stop();
        test.Visibility = page == Page.Menu ? Visibility.Collapsed : Visibility.Visible;
        ((TextBlock)test.Content).Text = on ? Loc.T("Remove from screen", "Remover da tela") : Loc.T("Test on screen", "Testar na tela");
    }

    void Draw()
    {
        app.Wear(draft);
        rename.IsEnabled = delete.IsEnabled = !draft.BuiltIn;
        save.IsEnabled = Dirty || draft.Id != settings.Theme;
        if (page == Page.App) { stage.Height = 270; stage.Child = appPreview; appPreview.Show(draft); return; }
        if (page == Page.Menu) { stage.Height = 230; stage.Child = menuPreview; menuPreview.Show(draft); return; }
        stage.Height = 150;
        var cards = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        foreach (var k in kind is { } one ? [one] : new[] { NoticeKind.Connected, NoticeKind.LowBattery, NoticeKind.CriticalBattery, NoticeKind.Charging })
        {
            var card = new NoticeCard { Margin = new(8) };
            card.Show(draft, Sample(k));
            if (kind != null) card.LayoutTransform = new ScaleTransform(1.6, 1.6);
            cards.Children.Add(card);
        }
        stage.Child = cards;
    }

    // ------------------------------------------------------------ controls

    void AddPage(string text, Action? go) => pages.Items.Add(new ListBoxItem
    {
        Content = go == null ? Look.Text(text, 12, Theme.Blue, new(0, pages.Items.Count == 0 ? 0 : 12, 0, 0), true) : Look.Text(text), Tag = go, IsEnabled = go != null, Focusable = go != null, Padding = new(12, 6, 8, 6),
    });

    void Heading(string text, string? note = null)
    {
        body.Children.Add(Look.Text(text, 17, null, new(0, 14, 0, 6), true));
        if (note != null) body.Children.Add(Look.Text(note, 13, Theme.Muted, new(0, 0, 0, 8)));
    }

    FrameworkElement ColorField(string label, Func<string> get, Action<string> set)
    {
        var chip = new Border { Width = 40, Height = 24, CornerRadius = new(4), BorderBrush = Theme.Text, BorderThickness = new(1) };
        var code = Look.Text("", 12, Theme.Muted);
        var texts = new StackPanel { Margin = new(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(Look.Text(label)); texts.Children.Add(code);
        var row = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(chip); row.Children.Add(texts);
        void Paint() { chip.Background = Theme.B(get()); code.Text = get(); }
        var b = Look.Button("", () =>
        {
            void Use(string c) { set(c); Paint(); Changed(); }
            if (ColorPicker.Pick(this, label, get(), InTheme(), Use) is { } picked) Use(picked);
        });
        b.Content = row; b.Width = 214; b.Margin = new(0, 0, 8, 8); b.Padding = new(8, 6, 8, 6);
        System.Windows.Automation.AutomationProperties.SetName(b, label);
        Paint();
        return b;
    }

    IEnumerable<string> InTheme() => draft.Colors.Values.Concat([draft.Notification.Top, draft.Notification.Bottom, draft.Notification.Text, draft.Notification.Border, draft.App.Background, draft.App.Panel, draft.App.Border, draft.App.Accent, draft.App.Text, draft.App.Muted, draft.App.Highlight, draft.App.Success, draft.Menu.Background, draft.Menu.Selected, draft.Menu.Accent]);

    void ColorFields(params (string Label, Func<string> Get, Action<string> Set)[] fields)
    {
        var wrap = new WrapPanel();
        foreach (var (label, get, set) in fields) wrap.Children.Add(ColorField(label, get, set));
        body.Children.Add(wrap);
    }

    void SliderRow(Panel into, string label, double min, double max, Func<double> get, Action<double> set, Func<double, string> show, Action? changed = null)
    {
        var grid = new Grid { Margin = new(0, 0, 0, 2) };
        grid.ColumnDefinitions.Add(new() { Width = new(170) }); grid.ColumnDefinitions.Add(new()); grid.ColumnDefinitions.Add(new() { Width = new(64) });
        var slider = new Slider { Minimum = min, Maximum = max, Value = get(), SmallChange = (max - min) / 100, LargeChange = (max - min) / 10, VerticalAlignment = VerticalAlignment.Center };
        var value = Look.Text(show(get()), 13, Theme.Muted, new(10, 0, 0, 0));
        slider.ValueChanged += (_, _) => { double v = Math.Round(slider.Value, 2); set(v); value.Text = show(v); if (changed != null) changed(); else Changed(); };
        System.Windows.Automation.AutomationProperties.SetName(slider, label);
        Grid.SetColumn(slider, 1); Grid.SetColumn(value, 2);
        grid.Children.Add(Look.Text(label)); grid.Children.Add(slider); grid.Children.Add(value);
        into.Children.Add(grid);
    }

    static string Percent(double v) => $"{Math.Round(v * 100)}%";

    void LayerCards(LayerSet set, double startAt)
    {
        Heading(Loc.T("Images", "Imagens"), Loc.T("Up to three, one over the other. Use PNG with a transparent background in the ones on top. You can also drop a file on them. Animated GIF, WebP and SVG work too.",
            "Até três, uma sobre a outra. Nas de cima, use PNG com fundo transparente. Também dá para arrastar um arquivo até elas. GIF, WebP e SVG animados funcionam."));
        LayerCard(Loc.T("Front image", "Imagem superior"), set.Front, startAt);
        LayerCard(Loc.T("Middle image", "Imagem intermediária"), set.Middle, startAt);
        LayerCard(Loc.T("Background image", "Imagem de fundo"), set.Back, startAt);
    }

    void LayerCard(string title, ImageLayer layer, double startAt)
    {
        var inside = new StackPanel();
        var card = new Border { Child = inside, Background = Theme.Panel, BorderBrush = Theme.Line, BorderThickness = new(1), CornerRadius = new(6), Padding = new(14, 10, 14, 10), Margin = new(0, 0, 0, 10), AllowDrop = true };

        async void Put(string path)
        {
            // Decoding and drawing happen away from the window, which waits so nothing changes underneath.
            IsEnabled = false; Cursor = Cursors.Wait;
            string before = Title;
            try
            {
                byte[] data;
                bool cleaned = false;
                if (Path.GetExtension(path).Equals(".svg", StringComparison.OrdinalIgnoreCase))
                {
                    Title = Loc.T("Converting the SVG…", "Convertendo o SVG…");
                    if (new FileInfo(path).Length > SvgFile.MaxBytes) throw new ThemeException(Loc.T("This SVG is too large.", "Este SVG é grande demais."));
                    var svg = await Task.Run(() => { using var f = new MemoryStream(File.ReadAllBytes(path)); return SvgFile.Read(f); });
                    data = await SvgPainter.Paint(svg);
                    cleaned = svg.Unsafe;
                    path = Path.ChangeExtension(path, WebP.IsAnimated(data) ? ".webp" : ".png");
                }
                else
                {
                    if (new FileInfo(path).Length > ThemeStore.MaxImage) throw new ThemeException(Loc.T($"This image is too large (the limit is {ThemeStore.MaxImage >> 20} MB).", $"Esta imagem é grande demais (o limite é {ThemeStore.MaxImage >> 20} MB)."));
                    data = await File.ReadAllBytesAsync(path);
                }
                if (ThemeStore.IsImage(data)) await LayerImages.Verify(data);
                string name = ThemeStore.AddImage(draft, path, data);
                if (layer.Image == null) layer.Transparency = startAt;
                layer.Image = name;
                Fill(); Changed();
                if (cleaned) MessageBox.Show(this, Loc.T("This SVG had a program or links to other places inside. They did not run and were removed: only the drawing went into the theme.\n\nBe careful with other files from the same place.", "Este SVG tinha um programa ou links para outros lugares dentro dele. Eles não foram executados e saíram: só o desenho entrou no tema.\n\nTenha cuidado com outros arquivos do mesmo lugar."), before, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception e) when (e is ThemeException or IOException or UnauthorizedAccessException or NotSupportedException) { MessageBox.Show(this, e.Message, before, MessageBoxButton.OK, MessageBoxImage.Warning); }
            finally { IsEnabled = true; Cursor = null; Title = before; }
        }

        void Fill()
        {
            inside.Children.Clear();
            var head = new DockPanel();
            var buttons = new StackPanel { Orientation = Orientation.Horizontal }; DockPanel.SetDock(buttons, Dock.Right);
            buttons.Children.Add(Look.Button(layer.Image == null ? Loc.T("Choose image…", "Escolher imagem…") : Loc.T("Change…", "Trocar…"), () =>
            {
                var d = new OpenFileDialog { Title = title, Filter = Loc.T("Images", "Imagens") + "|*.png;*.jpg;*.jpeg;*.webp;*.gif;*.bmp;*.svg" };
                if (d.ShowDialog(this) == true) Put(d.FileName);
            }));
            if (layer.Image != null)
            {
                var remove = Look.Button(Loc.T("Remove", "Remover"), () => { layer.Image = null; Fill(); Changed(); }); remove.Margin = new(8, 0, 0, 0);
                buttons.Children.Add(remove);
                if (LayerImages.Get(draft.Files[layer.Image], 0, 1) is { } thumb)
                {
                    var small = new Border { Width = 64, Height = 40, CornerRadius = new(3), Background = Checkers(), Margin = new(0, 0, 12, 0), Child = new Image { Source = thumb, Stretch = Stretch.Uniform } };
                    DockPanel.SetDock(small, Dock.Left); head.Children.Add(small);
                }
            }
            head.Children.Add(buttons); head.Children.Add(Look.Text(title, 15, null, default, true));
            inside.Children.Add(head);
            if (layer.Image == null) return;

            var rows = new StackPanel { Margin = new(0, 10, 0, 0) };
            SliderRow(rows, Loc.T("Transparency", "Transparência"), 0, 1, () => layer.Transparency, v => layer.Transparency = v, Percent);
            SliderRow(rows, Loc.T("Frosted", "Fosco"), 0, 1, () => layer.Blur, v => layer.Blur = v, Percent);
            SliderRow(rows, Loc.T("Vividness", "Vivacidade"), 0, 2, () => layer.Vividness, v => layer.Vividness = v, Percent);
            SliderRow(rows, Loc.T("Size", "Tamanho"), 0.1, 5, () => layer.Zoom, v => layer.Zoom = v, Percent);
            SliderRow(rows, Loc.T("Left and right", "Esquerda e direita"), -1, 1, () => layer.X, v => layer.X = v, Percent);
            SliderRow(rows, Loc.T("Up and down", "Cima e baixo"), -1, 1, () => layer.Y, v => layer.Y = v, Percent);
            var fit = new ComboBox { ItemsSource = new[] { Loc.T("Fill (crops)", "Preencher (corta)"), Loc.T("Whole image", "Imagem inteira"), Loc.T("Stretch", "Esticar") }, SelectedIndex = (int)layer.Fit, MinWidth = 200 };
            fit.SelectionChanged += (_, _) => { layer.Fit = (ImageFit)fit.SelectedIndex; Changed(); };
            var fitRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 4, 0, 0) };
            var fitLabel = Look.Text(Loc.T("Fit", "Encaixe")); fitLabel.Width = 170;
            fitRow.Children.Add(fitLabel); fitRow.Children.Add(fit); rows.Children.Add(fitRow);
            inside.Children.Add(rows);
        }

        card.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        card.Drop += (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } f) Put(f[0]); };
        Fill();
        body.Children.Add(card);
    }

    // ------------------------------------------------------------ pages

    void Build()
    {
        body.Children.Clear();
        if (page == Page.App) BuildApp();
        else if (page == Page.Menu) BuildMenu();
        else if (page == Page.Position) BuildPosition();
        else if (kind is { } k) BuildOne(k);
        else
        {
            Heading(Loc.T("Color of each situation", "Cor de cada situação"), Loc.T("Used on the side bar, the controller and the battery level.", "Usada na barra lateral, no controle e no nível da bateria."));
            ColorFields([.. Enum.GetValues<NoticeKind>().Select(n => (Label(n).Split(" (")[0], (Func<string>)(() => draft.ColorOf(n)), (Action<string>)(c => draft.Colors[n] = c)))]);
            BuildStyle(draft.Notification);
        }
        Draw();
        OnScreen();
    }

    void BuildOne(NoticeKind k)
    {
        Heading(Label(k));
        ColorFields((Loc.T("Color of this situation", "Cor desta situação"), () => draft.ColorOf(k), c => draft.Colors[k] = c));
        var own = new CheckBox { Content = Loc.T("Give this notification its own look", "Dar um visual próprio a esta notificação"), IsChecked = draft.Individual.ContainsKey(k), Margin = new(0, 6, 0, 4) };
        own.Click += (_, _) =>
        {
            if (own.IsChecked == true) draft.Individual[k] = AppTheme.Copy(draft.Notification); else draft.Individual.Remove(k);
            Build();
        };
        body.Children.Add(own);
        if (draft.Individual.TryGetValue(k, out var style)) BuildStyle(style);
        else body.Children.Add(Look.Text(Loc.T("It follows what is set in All.", "Ela segue o que está em Todas."), 13, Theme.Muted));
    }

    void BuildStyle(NoticeStyle s)
    {
        Heading(Loc.T("Notification", "Notificação"));
        ColorFields((Loc.T("Background, top", "Fundo, em cima"), () => s.Top, c => s.Top = c), (Loc.T("Background, bottom", "Fundo, embaixo"), () => s.Bottom, c => s.Bottom = c),
            (Loc.T("Text", "Texto"), () => s.Text, c => s.Text = c), (Loc.T("Border", "Borda"), () => s.Border, c => s.Border = c));
        SliderRow(body, Loc.T("Background transparency", "Transparência do fundo"), 0, 1, () => s.Transparency, v => s.Transparency = v, Percent);
        SliderRow(body, Loc.T("Rounded corners", "Cantos arredondados"), 0, 30, () => s.Corners, v => s.Corners = v, v => $"{v:0}");
        LayerCards(s.Layers, 0);
    }

    void BuildApp()
    {
        var a = draft.App;
        Heading(Loc.T("Colors", "Cores"), Loc.T("Used in the window that sets up L4 and R4.", "Usadas na janela que configura o L4 e o R4."));
        ColorFields((Loc.T("Background", "Fundo"), () => a.Background, c => a.Background = c), (Loc.T("Buttons and controller", "Botões e controle"), () => a.Panel, c => a.Panel = c),
            (Loc.T("Borders", "Bordas"), () => a.Border, c => a.Border = c), (Loc.T("Selection and titles", "Seleção e títulos"), () => a.Accent, c => a.Accent = c),
            (Loc.T("Text", "Texto"), () => a.Text, c => a.Text = c), (Loc.T("Tips", "Dicas"), () => a.Muted, c => a.Muted = c),
            (Loc.T("Warnings", "Avisos"), () => a.Highlight, c => a.Highlight = c), (Loc.T("Confirmation", "Confirmação"), () => a.Success, c => a.Success = c));
        SliderRow(body, Loc.T("Background transparency", "Transparência do fundo"), 0, 0.95, () => a.Transparency, v => a.Transparency = v, Percent);
        SliderRow(body, Loc.T("Rounded corners", "Cantos arredondados"), 0, 40, () => a.Corners, v => a.Corners = v, v => $"{v:0}");
        LayerCards(a.Layers, 0.6); // starts faint, so the text on top can be read
    }

    void BuildMenu()
    {
        var m = draft.Menu;
        Heading(Loc.T("Colors", "Cores"), Loc.T("Used in the menu that opens when you right-click the icon next to the clock.", "Usadas no menu que abre ao clicar com o botão direito no ícone ao lado do relógio."));
        ColorFields((Loc.T("Background", "Fundo"), () => m.Background, c => m.Background = c), (Loc.T("Text", "Texto"), () => m.Text, c => m.Text = c),
            (Loc.T("Status line", "Linha de status"), () => m.Muted, c => m.Muted = c), (Loc.T("Item under the mouse", "Item sob o mouse"), () => m.Selected, c => m.Selected = c),
            (Loc.T("Borders and lines", "Bordas e linhas"), () => m.Border, c => m.Border = c), (Loc.T("Check mark", "Marca de ativado"), () => m.Accent, c => m.Accent = c));
        var same = Look.Button(Loc.T("Use the colors of the L4 and R4 window", "Usar as cores da janela do L4 e R4"), () => { draft.Menu = null!; draft.Normalize(); Build(); });
        same.HorizontalAlignment = HorizontalAlignment.Left; same.Margin = new(0, 6, 0, 0);
        body.Children.Add(same);
    }

    void BuildPosition()
    {
        Heading(Loc.T("Position and size", "Posição e tamanho"), Loc.T("The notification stays on screen while you adjust it. This does not change with the theme.", "A notificação fica na tela enquanto você ajusta. Isto não muda com o tema."));
        void Move() { app.Moved(); save.IsEnabled = Dirty || draft.Id != settings.Theme; }
        SliderRow(body, Loc.T("Distance from the top", "Distância do topo"), 0, 900, () => settings.Top, v => settings.Top = Math.Round(v), v => $"{v:0}", Move);
        SliderRow(body, Loc.T("Distance from the right", "Distância da direita"), 0, 1500, () => settings.Right, v => settings.Right = Math.Round(v), v => $"{v:0}", Move);
        SliderRow(body, Loc.T("Size", "Tamanho"), 0.7, 2.5, () => settings.Scale, v => settings.Scale = v, Percent, Move);
        var reset = Look.Button(Loc.T("Reset to default", "Restaurar padrão"), () => { var d = new AppSettings(); (settings.Top, settings.Right, settings.Scale) = (d.Top, d.Right, d.Scale); Move(); Build(); });
        reset.HorizontalAlignment = HorizontalAlignment.Left; reset.Margin = new(0, 12, 0, 0);
        body.Children.Add(reset);
    }

    /// <summary>For the captures used while developing.</summary>
    internal void Open(int item) => pages.SelectedIndex = item;
}
