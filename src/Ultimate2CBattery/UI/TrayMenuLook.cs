using D = System.Drawing;
using F = System.Windows.Forms;

namespace Ultimate2CBattery;

/// <summary>Draws the tray menu with the colors of the theme, read every time it is painted.</summary>
public sealed class TrayMenuLook(MenuStyle style) : F.ToolStripProfessionalRenderer
{
    public MenuStyle Style { get; set; } = style;
    static D.Color Of(string hex) => D.ColorTranslator.FromHtml(hex);
    static void Fill(D.Graphics g, D.Color c, D.Rectangle r) { using var b = new D.SolidBrush(c); g.FillRectangle(b, r); }

    protected override void OnRenderToolStripBackground(F.ToolStripRenderEventArgs e) => Fill(e.Graphics, Of(Style.Background), e.AffectedBounds);
    protected override void OnRenderImageMargin(F.ToolStripRenderEventArgs e) { }
    protected override void OnRenderToolStripBorder(F.ToolStripRenderEventArgs e) { using var p = new D.Pen(Of(Style.Border)); e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1); }
    protected override void OnRenderMenuItemBackground(F.ToolStripItemRenderEventArgs e) { if (e.Item is { Selected: true, Enabled: true }) Fill(e.Graphics, Of(Style.Selected), new(3, 1, e.Item.Width - 6, e.Item.Height - 2)); }
    protected override void OnRenderItemText(F.ToolStripItemTextRenderEventArgs e) =>
        F.TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, Of(e.Item.Enabled ? Style.Text : Style.Muted), e.TextFormat); // the standard one ignores the color of disabled items
    protected override void OnRenderSeparator(F.ToolStripSeparatorRenderEventArgs e) { using var p = new D.Pen(Of(Style.Border)); int y = e.Item.Height / 2; e.Graphics.DrawLine(p, 8, y, e.Item.Width - 8, y); }

    protected override void OnRenderItemCheck(F.ToolStripItemImageRenderEventArgs e)
    {
        e.Graphics.SmoothingMode = D.Drawing2D.SmoothingMode.AntiAlias;
        var r = e.ImageRectangle;
        using var p = new D.Pen(Of(Style.Accent), Math.Max(2, r.Width / 8f));
        e.Graphics.DrawLines(p, [new D.PointF(r.Left + r.Width * 0.2f, r.Top + r.Height * 0.52f), new D.PointF(r.Left + r.Width * 0.42f, r.Top + r.Height * 0.74f), new D.PointF(r.Left + r.Width * 0.82f, r.Top + r.Height * 0.26f)]);
    }
}
