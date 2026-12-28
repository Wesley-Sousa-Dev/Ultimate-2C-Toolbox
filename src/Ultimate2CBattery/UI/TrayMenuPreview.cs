using System.Windows.Controls;
using System.Windows.Media.Imaging;
using D = System.Drawing;
using F = System.Windows.Forms;

namespace Ultimate2CBattery;

/// <summary>A picture of the tray menu, painted by the same code that paints the real one.</summary>
public sealed class TrayMenuPreview : Image
{
    readonly TrayMenuLook look = new(new());
    readonly F.ContextMenuStrip menu;

    public TrayMenuPreview()
    {
        Stretch = System.Windows.Media.Stretch.None;
        menu = new() { Renderer = look };
        menu.Items.Add("2.4 GHz · 82%").Enabled = false;
        menu.Items.Add(new F.ToolStripSeparator());
        var under = menu.Items.Add(Loc.T("Show battery", "Ver bateria"));
        menu.Items.Add(Loc.T("Customize interface…", "Customizar interface…"));
        ((F.ToolStripMenuItem)menu.Items.Add(Loc.T("Start with Windows", "Iniciar com o Windows"))).Checked = true;
        menu.Items.Add(new F.ToolStripSeparator());
        menu.Items.Add(Loc.T("Exit", "Sair"));
        menu.PerformLayout();
        under.Select();
    }

    public void Show(AppTheme theme)
    {
        look.Style = theme.Menu;
        using var bmp = new D.Bitmap(menu.Width, menu.Height);
        menu.DrawToBitmap(bmp, new(0, 0, bmp.Width, bmp.Height));
        var data = bmp.LockBits(new(0, 0, bmp.Width, bmp.Height), D.Imaging.ImageLockMode.ReadOnly, D.Imaging.PixelFormat.Format32bppRgb);
        double dpi = menu.DeviceDpi;
        try { Source = BitmapSource.Create(bmp.Width, bmp.Height, dpi, dpi, System.Windows.Media.PixelFormats.Bgr32, null, data.Scan0, data.Stride * bmp.Height, data.Stride); }
        finally { bmp.UnlockBits(data); }
    }
}
