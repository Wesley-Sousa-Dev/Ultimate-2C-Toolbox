using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ultimate2CBattery;

/// <summary>A small copy of the L4 and R4 window, with the colors and images being edited.</summary>
public sealed class AppPreview : Viewbox
{
    readonly Palette look = new(new AppStyle());
    readonly LayerStack layers = new();

    public AppPreview()
    {
        var drawing = new GamepadDrawing(look) { Margin = new(0, 0, 36, 0), VerticalAlignment = VerticalAlignment.Center };
        drawing.Highlight(true, false, true);
        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Width = 470 };
        TextBlock Say(string text, double size, Brush color) => new() { Text = text, FontSize = size, Foreground = color, TextWrapping = TextWrapping.Wrap, Margin = new(0, 6, 0, 6) };
        var title = Say(Loc.T("Do this on the controller", "Faça no controle"), 28, look.Text); title.FontWeight = FontWeights.Bold;
        right.Children.Add(title);
        right.Children.Add(Say(Loc.T("1.  Hold L4 + A.\n2.  Without letting go, press the mapping button (square).\n3.  Let go of everything.", "1.  Segure L4 + A.\n2.  Sem soltar, aperte o botão de mapeamento (quadrado).\n3.  Solte tudo."), 17, look.Text));
        right.Children.Add(Say(Loc.T("Then turn on turbo", "Depois, ligue o turbo"), 17, look.Accent));
        right.Children.Add(Say(Loc.T("The mapping light blinks when you use the configured L4.", "A luz de mapeamento pisca quando você usa o L4 configurado."), 14, look.Muted));
        var button = FlatButton.Create(Loc.T("Done, test it", "Pronto, testar"), () => { }, null, look); button.BorderBrush = look.Accent;
        right.Children.Add(button);
        right.Children.Add(FlatButton.Create(Loc.T("Back", "Voltar"), () => { }, null, look));
        right.Children.Add(Say(Loc.T("Confirmed", "Confirmado"), 17, look.Success));
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(36, 24, 36, 24) };
        row.Children.Add(drawing); row.Children.Add(right);
        var all = new Grid { Background = look.Dark }; all.Children.Add(layers); all.Children.Add(row);
        Child = all; Stretch = Stretch.Uniform; IsHitTestVisible = false;
    }

    public void Show(AppTheme theme) { look.Load(theme.App); layers.Apply(theme, theme.App.Layers); }
}
