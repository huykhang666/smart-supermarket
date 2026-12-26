using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;

namespace Desktop.Views;

// Fits the visible packaging within the image area, preserving its aspect ratio.
internal sealed class ProductHeroPictureBox : PictureBox
{
    private static readonly ConditionalWeakTable<Image, ImageBounds> BoundsCache = new();
    private sealed record ImageBounds(Rectangle Rectangle);

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Image is not { } image || ClientSize.Width < 2 || ClientSize.Height < 2) return;
        var source = BoundsCache.GetValue(image, FindContentBounds).Rectangle;
        var area = Rectangle.Inflate(ClientRectangle, -8, -8);
        if (area.Width <= 0 || area.Height <= 0) return;
        float scale = Math.Min((float)area.Width / source.Width, (float)area.Height / source.Height);
        int width = Math.Max(1, (int)(source.Width * scale));
        int height = Math.Max(1, (int)(source.Height * scale));
        var destination = new Rectangle(area.X + (area.Width - width) / 2,
            area.Y + (area.Height - height) / 2, width, height);
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        e.Graphics.DrawImage(image, destination, source, GraphicsUnit.Pixel);
    }

    private static ImageBounds FindContentBounds(Image image)
    {
        var full = new Rectangle(0, 0, image.Width, image.Height);
        try
        {
            const int sampleSize = 128;
            using var sample = new Bitmap(sampleSize, sampleSize, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(sample))
            {
                graphics.Clear(Color.Transparent);
                graphics.DrawImage(image, 0, 0, sampleSize, sampleSize);
            }
            int left = sampleSize, top = sampleSize, right = -1, bottom = -1;
            for (int y = 0; y < sampleSize; y++)
            for (int x = 0; x < sampleSize; x++)
            {
                var pixel = sample.GetPixel(x, y);
                if (pixel.A < 32 || (pixel.R >= 245 && pixel.G >= 245 && pixel.B >= 245)) continue;
                left = Math.Min(left, x); right = Math.Max(right, x);
                top = Math.Min(top, y); bottom = Math.Max(bottom, y);
            }
            if (right < left || bottom < top) return new(full);
            // Keep a margin around white packaging and soft shadows.
            const int margin = 5;
            left = Math.Max(0, left - margin); top = Math.Max(0, top - margin);
            right = Math.Min(sampleSize, right + margin + 1); bottom = Math.Min(sampleSize, bottom + margin + 1);
            int x0 = left * image.Width / sampleSize, y0 = top * image.Height / sampleSize;
            int x1 = (right * image.Width + sampleSize - 1) / sampleSize;
            int y1 = (bottom * image.Height + sampleSize - 1) / sampleSize;
            return new(Rectangle.FromLTRB(x0, y0, Math.Max(x0 + 1, x1), Math.Max(y0 + 1, y1)));
        }
        catch { return new(full); }
    }
}
