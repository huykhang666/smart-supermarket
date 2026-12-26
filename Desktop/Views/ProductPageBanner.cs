using System.Drawing.Drawing2D;

namespace Desktop.Views;

internal sealed class ProductPageBanner : Panel
{
    public ProductPageBanner()
    {
        Dock = DockStyle.Top;
        Height = 100;
        Margin = new Padding(0, 0, 0, 12);
        DoubleBuffered = true;
        ResizeRedraw = true;
        AccessibleName = "Sản phẩm";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 2 || Height < 2) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var shape = AppTheme.GetRoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), 12);
        using var fill = new LinearGradientBrush(ClientRectangle, Color.FromArgb(207, 239, 255),
            Color.FromArgb(239, 249, 255), LinearGradientMode.Horizontal);
        g.FillPath(fill, shape);
        TextRenderer.DrawText(g, "Sản phẩm", AppTheme.FontH1, new Point(20, 14), AppTheme.TextPrimary);
        TextRenderer.DrawText(g, "Quản lý hình ảnh, giá bán và thông tin hàng hóa.", AppTheme.FontBody,
            new Point(20, 52), AppTheme.TextSecondary);
        if (Width < 650) return;
        int x = Width - 112;
        using var circle = new SolidBrush(Color.FromArgb(150, 255, 255, 255));
        using var accent = new Pen(Color.FromArgb(75, 17, 157, 225), 2);
        g.FillEllipse(circle, x - 12, 8, 84, 84);
        // A small shopping bag illustration keeps the cover quiet and legible.
        using var pen = new Pen(AppTheme.Primary, 2.5f) { LineJoin = LineJoin.Round };
        using var bag = AppTheme.GetRoundedPath(new Rectangle(x + 8, 38, 38, 35), 6);
        g.DrawPath(pen, bag);
        g.DrawArc(pen, x + 17, 24, 20, 24, 180, 180);
        g.DrawLine(accent, x - 35, 22, x - 22, 22);
        g.DrawLine(accent, x - 28, 16, x - 28, 28);
    }
}
