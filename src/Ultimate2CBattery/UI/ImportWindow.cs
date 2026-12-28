using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ultimate2CBattery;

/// <summary>Shows a theme that came from someone else, already checked, and reminds the person to be careful before it is saved.</summary>
public sealed class ImportWindow : Window
{
    public ImportWindow(AppTheme theme)
    {
        Title = Loc.T("Import theme", "Importar tema");
        Look.Dark(this);
        Width = 560; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var card = new NoticeCard { HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 0, 0, 16) };
        card.Show(theme, new(NoticeKind.Connected, Loc.T("Connected · 82%", "Conectado · 82%"), 82));

        int images = theme.Files.Count;
        string size = (theme.Files.Values.Sum(f => (long)f.Length) / 1048576.0).ToString("0.0");
        string found = images == 0 ? Loc.T("only colors, no images", "só cores, sem imagens")
            : images == 1 ? Loc.T($"1 image, {size} MB", $"1 imagem, {size} MB") : Loc.T($"{images} images, {size} MB", $"{images} imagens, {size} MB");

        var tips = new StackPanel();
        tips.Children.Add(Look.Text(Loc.T("Be careful with themes from the internet", "Cuidado com temas baixados da internet"), 15, Theme.Yellow, new(0, 0, 0, 6), true));
        foreach (string tip in new[]
        {
            Loc.T("Only use themes from people and sites you trust.", "Só use temas de pessoas e sites em que você confia."),
            Loc.T("A theme is always a .zip that you open here, with Import. If it comes as a program (.exe, .msi, .bat) or asks you to install something, do not open it.", "Um tema é sempre um .zip que você abre aqui, em Importar. Se vier como programa (.exe, .msi, .bat) ou pedir para instalar algo, não abra."),
            Loc.T("If the app refuses a theme, do not unpack it to try another way.", "Se o programa recusar um tema, não descompacte para tentar de outro jeito."),
        }) tips.Children.Add(Look.Text("•  " + tip, 14, null, new(0, 0, 0, 4)));

        var no = Look.Button(Loc.T("Cancel", "Cancelar"), () => DialogResult = false); no.IsCancel = true;
        var yes = Look.Button(Loc.T("Import", "Importar"), () => DialogResult = true, true); yes.Margin = new(8, 0, 0, 0);
        var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 16, 0, 0) };
        foot.Children.Add(no); foot.Children.Add(yes);

        var all = new StackPanel { Margin = new(22) };
        all.Children.Add(card);
        all.Children.Add(Look.Text(theme.Name, 18, null, default, true));
        all.Children.Add(Look.Text(Loc.T($"Checked: {found}. No programs were found.", $"Verificado: {found}. Nenhum programa foi encontrado."), 14, Theme.Muted, new(0, 4, 0, 14)));
        all.Children.Add(new Border { Background = Theme.Panel, BorderBrush = Theme.Yellow, BorderThickness = new(3, 0, 0, 0), Padding = new(14, 12, 14, 10), Child = tips });
        all.Children.Add(foot);
        Content = all;
    }
}
