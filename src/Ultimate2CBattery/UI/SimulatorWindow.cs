using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Ultimate2CBattery;

/// <summary>Simulation mode (--simulate): feeds the same logic with values picked by hand.</summary>
public sealed class SimulatorWindow : Window
{
    public SimulatorWindow(Action<Snapshot> feed)
    {
        Title = Loc.T("Ultimate 2C · SIMULATION", "Ultimate 2C · SIMULAÇÃO");
        Width = 420; SizeToContent = SizeToContent.Height;
        Background = Theme.Panel; Foreground = Theme.Text; FontFamily = Theme.Font; FontSize = 15;

        // Same order as the Link enum.
        string[] links = [Loc.T("Disconnected", "Desconectado"), "2.4 GHz", "D-input", "Bluetooth", Loc.T("USB cable", "Cabo USB")];
        var warning = new TextBlock { Text = Loc.T("Simulated values, not from the controller.", "Valores simulados, não são do controle."), Foreground = Theme.Yellow, Margin = new(0, 0, 0, 10) };
        var link = new ComboBox { ItemsSource = links, SelectedIndex = 1, Margin = new(0, 0, 0, 10) };
        var text = new TextBlock { Text = "82%" };
        var level = new Slider { Minimum = 0, Maximum = 100, Value = 82, TickFrequency = 1, IsSnapToTickEnabled = true };
        var valid = new CheckBox { Content = Loc.T("Valid reading", "Leitura válida"), IsChecked = true, Foreground = Theme.Text };
        var charging = new CheckBox { Content = Loc.T("Charging", "Carregando"), Foreground = Theme.Text };
        level.ValueChanged += (_, _) => text.Text = $"{level.Value:0}%";

        var panel = new StackPanel { Margin = new(16) };
        foreach (UIElement e in new UIElement[] { warning, link, text, level, valid, charging }) panel.Children.Add(e);
        Content = panel;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        timer.Tick += (_, _) => feed(new Snapshot((Link)link.SelectedIndex, valid.IsChecked == true && link.SelectedIndex > 0 ? (int)level.Value : null, charging.IsChecked == true));
        timer.Start();
        Closed += (_, _) => { timer.Stop(); Application.Current.Shutdown(); };
    }
}
