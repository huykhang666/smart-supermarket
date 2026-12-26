using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace Desktop;

internal sealed class LoginProductBanner : Control
{
    private readonly Image? _photo;
    private readonly Image? _storePhoto;
    private readonly Stopwatch _clock = new();
    private readonly System.Windows.Forms.Timer _animation = new() { Interval = 33 };

    public LoginProductBanner()
    {
        DoubleBuffered = true;
        static Image? LoadPhoto(string name)
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", name);
            if (!File.Exists(path)) return null;
            using var stream = File.OpenRead(path);
            using var source = Image.FromStream(stream);
            return new Bitmap(source);
        }
        _photo = LoadPhoto("login_product_banner.jpg");
        _storePhoto = LoadPhoto("login_store_banner.jpg");
        _animation.Tick += (_, _) => Invalidate(new Rectangle(0, 0, Width, (int)(Height * .64)));
        BackColor = Color.FromArgb(12, 41, 75);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (_animation == null) return;
        if (Visible && _photo != null)
        {
            _clock.Start();
            _animation.Start();
        }
        else
        {
            _animation.Stop();
            _clock.Stop();
        }
    }

    private void DrawSlide(Graphics g, Image image, Rectangle destination, double progress, bool product, float opacity)
    {
        float boundWidth = product ? image.Width * .57f : image.Width;
        float boundHeight = image.Height;
        float ratio = (float)destination.Width / destination.Height;
        float width = Math.Min(boundWidth, boundHeight * ratio);
        float height = width / ratio;
        // A slow, eased zoom and pan keep the photo moving throughout each scene.
        float ease = (float)(.5 - .5 * Math.Cos(progress * Math.PI));
        float zoom = 1.02f + .07f * ease;
        width /= zoom;
        height /= zoom;
        float originX = product ? 0 : (image.Width - boundWidth) / 2f;
        float x = originX + (boundWidth - width) * (.35f + .3f * ease);
        float y = (boundHeight - height) * (.6f - .2f * ease);
        if (opacity >= .999f)
        {
            g.DrawImage(image, destination, new RectangleF(x, y, width, height), GraphicsUnit.Pixel);
            return;
        }
        using var attributes = new ImageAttributes();
        var matrix = new ColorMatrix { Matrix33 = opacity };
        attributes.SetColorMatrix(matrix);
        g.DrawImage(image, destination, x, y, width, height, GraphicsUnit.Pixel, attributes);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        int photoHeight = (int)(ClientSize.Height * .64);
        if (_photo != null && Width > 0 && photoHeight > 0)
        {
            const double secondsPerSlide = 9;
            double elapsed = _clock.Elapsed.TotalSeconds;
            int slide = (int)(elapsed / secondsPerSlide) % 2;
            double progress = (elapsed % secondsPerSlide) / secondsPerSlide;
            var destination = new Rectangle(0, 0, Width, photoHeight);
            var current = slide == 0 ? _photo : _storePhoto ?? _photo;
            DrawSlide(g, current, destination, progress, current == _photo, 1f);
            const double fadeStart = 1 - 1.5 / secondsPerSlide;
            if (_storePhoto != null && progress > fadeStart)
            {
                double t = (progress - fadeStart) / (1 - fadeStart);
                float alpha = (float)(t * t * (3 - 2 * t));
                var next = slide == 0 ? _storePhoto : _photo;
                DrawSlide(g, next, destination, 0, next == _photo, alpha);
            }
        }
        var bottom = new Rectangle(0, photoHeight, Width, Height - photoHeight);
        if (bottom.Width <= 0 || bottom.Height <= 0) return;
        using var gradient = new LinearGradientBrush(bottom, Color.FromArgb(18, 59, 104), Color.FromArgb(8, 33, 66), 30f);
        g.FillRectangle(gradient, bottom);
        using var accent = new SolidBrush(Color.FromArgb(45, 211, 224));
        g.FillRectangle(accent, 30, photoHeight + 27, 42, 4);
        using var titleFont = new Font("Segoe UI", 27, FontStyle.Bold);
        using var subtitleFont = new Font("Segoe UI", 12, FontStyle.Regular);
        TextRenderer.DrawText(g, "KATQ Smart", titleFont,
            new Point(28, photoHeight + 40), Color.White, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "Quản lý bán lẻ & vận hành siêu thị", subtitleFont,
            new Rectangle(30, photoHeight + 94, Width - 60, 50), Color.FromArgb(195, 225, 248),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animation.Dispose();
            _photo?.Dispose();
            _storePhoto?.Dispose();
        }
        base.Dispose(disposing);
    }
}
