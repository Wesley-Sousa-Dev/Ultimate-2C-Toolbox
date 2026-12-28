using System.Windows;
using System.Windows.Controls;

namespace Ultimate2CBattery;

/// <summary>The button used by every window.</summary>
public static class FlatButton
{
    public static Button Create(string text, Action click, double? width = null, Palette? look = null)
    {
        look ??= Palette.Steam;
        var b = new Button { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }, FontSize = 18, Padding = new(16, 10, 16, 10), Margin = new(0, 5, 8, 5),
            Foreground = look.Text, Background = look.Panel, BorderBrush = look.Line, BorderThickness = new(2), HorizontalContentAlignment = HorizontalAlignment.Left, Template = Look() };
        if (width is double w) { b.Width = w; b.HorizontalContentAlignment = HorizontalAlignment.Center; b.Padding = new(4, 10, 4, 10); }
        System.Windows.Automation.AutomationProperties.SetName(b, text);
        b.GotKeyboardFocus += (_, _) => b.BorderBrush = look.Accent;
        b.LostKeyboardFocus += (_, _) => b.BorderBrush = look.Line;
        b.MouseEnter += (_, _) => b.Focus();
        b.IsEnabledChanged += (_, _) => b.Opacity = b.IsEnabled ? 1 : 0.45;
        b.Click += (_, _) => click();
        return b;
    }

    static ControlTemplate Look()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        foreach (var (p, s) in new (DependencyProperty, DependencyProperty)[] { (Border.BackgroundProperty, Control.BackgroundProperty), (Border.BorderBrushProperty, Control.BorderBrushProperty), (Border.BorderThicknessProperty, Control.BorderThicknessProperty), (Border.PaddingProperty, Control.PaddingProperty) })
            border.SetValue(p, new TemplateBindingExtension(s));
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        border.AppendChild(content);
        return new ControlTemplate(typeof(Button)) { VisualTree = border };
    }
}
