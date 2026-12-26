using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Desktop;

// A window-sized carousel. The sign-in form sits above it as a separate control.
internal sealed class LoginShowcase : Control
{
    private sealed record Scene(string Title, string Subtitle, Image? Photo);
    private readonly List<Scene> _scenes = new();
    private readonly List<Image> _images = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 33 };
    private int _current, _target = -1, _direction = 1;
    private double _sceneStarted, _transitionStarted;
    private const double SlideSeconds = 8, TransitionSeconds = .85;

    public LoginShowcase()
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(9, 37, 73);
        string assets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
        Image? Load(string relative)
        {
            string path = Path.Combine(assets, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path)) return null;
            try
            {
                using var stream = File.OpenRead(path);
                using var image = Image.FromStream(stream);
                var copy = new Bitmap(image);
                _images.Add(copy);
                return copy;
            }
            catch { return null; }
        }
        var banners = new (string File, string Title, string Subtitle)[]
        {
            ("01_TraiCayTuoi.jpg", "Trái cây tươi", "Theo dõi danh mục và tồn kho trái cây."),
            ("02_SuaVaPhoMai.jpg", "Sữa và phô mai", "Quản lý giá bán và hạn sử dụng từng lô."),
            ("03_ThitTuoi.jpg", "Thịt tươi", "Kiểm kê và theo dõi hàng tươi sống."),
            ("04_CaVaHaiSan.jpg", "Cá và hải sản", "Quản lý hàng hóa và số lượng tại quầy."),
            ("05_RauCuTuoi.jpg", "Rau củ tươi", "Theo dõi tồn kho và hạn sử dụng."),
            ("06_BanhVaBuaSang.jpg", "Bánh và bữa sáng", "Tra cứu sản phẩm và bán hàng tại quầy.")
        };
        foreach (var banner in banners)
            _scenes.Add(new Scene(banner.Title, banner.Subtitle, Load("LoginBanners/" + banner.File)));
        _timer.Tick += (_, _) => TickAnimation();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (_timer == null) return;
        if (Visible) { _clock.Start(); _timer.Start(); }
        else { _timer.Stop(); _clock.Stop(); }
    }

    private void TickAnimation()
    {
        double now = _clock.Elapsed.TotalSeconds;
        if (_target >= 0 && now - _transitionStarted >= TransitionSeconds)
        {
            _current = _target;
            _target = -1;
            _sceneStarted = now;
            Invalidate();
        }
        else if (_target < 0 && now - _sceneStarted >= SlideSeconds)
            MoveTo((_current + 1) % _scenes.Count, 1);
        else if (_target >= 0) Invalidate();
    }

    private void MoveTo(int index, int direction)
    {
        if (_target >= 0 || index == _current || index < 0 || index >= _scenes.Count) return;
        _target = index;
        _direction = direction;
        _transitionStarted = _clock.Elapsed.TotalSeconds;
        Invalidate();
    }

    private (Rectangle Frame, Rectangle Prev, Rectangle Next, Rectangle[] Dots) LayoutScene()
    {
        int left = Math.Max(24, (int)(Width * .055));
        int width = Math.Max(100, (int)(Width * .49));
        int frameY = Math.Max(45, (int)(Height * .14));
        int maxFrameH = Math.Max(70, (int)(Height * .55));
        width = Math.Min(width, (int)(maxFrameH * 16f / 9f));
        int frameH = Math.Max(1, (int)(width * 9f / 16f));
        int navY = Math.Min(Height - 42, frameY + frameH + 132);
        var prev = new Rectangle(left, navY, 36, 36);
        var next = new Rectangle(left + 44, navY, 36, 36);
        var dots = Enumerable.Range(0, _scenes.Count)
            .Select(i => new Rectangle(left + 104 + i * 24, navY + 6, 20, 24)).ToArray();
        return (new Rectangle(left, frameY, width, frameH), prev, next, dots);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        var layout = LayoutScene();
        if (layout.Prev.Contains(e.Location)) MoveTo((_current + _scenes.Count - 1) % _scenes.Count, -1);
        else if (layout.Next.Contains(e.Location)) MoveTo((_current + 1) % _scenes.Count, 1);
        else
            for (int i = 0; i < layout.Dots.Length; i++)
                if (layout.Dots[i].Contains(e.Location)) { MoveTo(i, i > _current ? 1 : -1); break; }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var layout = LayoutScene();
        Cursor = layout.Prev.Contains(e.Location) || layout.Next.Contains(e.Location) || layout.Dots.Any(d => d.Contains(e.Location))
            ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 2 || Height < 2 || _scenes.Count == 0) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        var layout = LayoutScene();
        DrawBackground(g, layout.Frame);
        double t = _target < 0 ? 0 : Math.Clamp((_clock.Elapsed.TotalSeconds - _transitionStarted) / TransitionSeconds, 0, 1);
        float eased = (float)(t * t * (3 - 2 * t));
        var state = g.Save();
        int viewportWidth = (int)(Width * .58);
        g.SetClip(new Rectangle(0, 0, viewportWidth, Height));
        var clipped = g.Save();
        g.TranslateTransform(-_direction * viewportWidth * eased, 0);
        DrawScene(g, _scenes[_current], layout.Frame);
        g.Restore(clipped);
        if (_target >= 0)
        {
            clipped = g.Save();
            g.TranslateTransform(_direction * viewportWidth * (1 - eased), 0);
            DrawScene(g, _scenes[_target], layout.Frame);
            g.Restore(clipped);
        }
        g.Restore(state);
        DrawNavigation(g, layout.Prev, layout.Next, layout.Dots);
    }

    private void DrawBackground(Graphics g, Rectangle frame)
    {
        var bounds = new Rectangle(0, 0, Width, Height);
        using (var bg = new LinearGradientBrush(bounds, Color.FromArgb(8, 35, 69), Color.FromArgb(22, 91, 139), 18f))
            g.FillRectangle(bg, bounds);
        // Fine curved accents stay behind the content and sign-in card.
        using (var pen = new Pen(Color.FromArgb(32, 110, 221, 239), 2))
        {
            for (int i = 0; i < 5; i++)
                g.DrawArc(pen, Width * .52f + i * 27, -Height * .65f + i * 12,
                    Width * .75f, Height * 1.65f, 75, 150);
        }
        using var brand = new Font("Segoe UI", 14, FontStyle.Bold);
        using var cyan = new SolidBrush(Color.FromArgb(65, 217, 226));
        using var pale = new SolidBrush(Color.FromArgb(193, 224, 244));
        g.FillRectangle(cyan, frame.X, Math.Max(12, frame.Y - 34), 26, 3);
        g.DrawString("KATQ SMART  /  WORKSTATION", brand, pale, frame.X + 34, Math.Max(5, frame.Y - 44));
    }

    private void DrawScene(Graphics g, Scene scene, Rectangle frame)
    {
        using var title = new Font("Segoe UI", Math.Clamp(Height / 22f, 19, 36), FontStyle.Bold);
        using var subtitle = new Font("Segoe UI", Math.Clamp(Height / 48f, 10, 17), FontStyle.Regular);
        using var white = new SolidBrush(Color.White);
        using var pale = new SolidBrush(Color.FromArgb(193, 224, 244));
        using var clip = Rounded(frame, 18);
        var state = g.Save();
        g.SetClip(clip, CombineMode.Intersect);
        g.FillRectangle(Brushes.White, frame);
        if (scene.Photo != null) DrawCover(g, scene.Photo, frame, false);
        g.Restore(state);
        g.DrawString(scene.Title, title, white, frame.X, frame.Bottom + 12);
        g.DrawString(scene.Subtitle, subtitle, pale,
            new RectangleF(frame.X, frame.Bottom + 18 + title.Height, frame.Width, 48));
    }

    private void DrawNavigation(Graphics g, Rectangle prev, Rectangle next, Rectangle[] dots)
    {
        using var border = new Pen(Color.FromArgb(137, 201, 231), 1.5f);
        using var arrow = new Pen(Color.White, 2);
        g.DrawEllipse(border, prev); g.DrawEllipse(border, next);
        void Chevron(Rectangle r, int sign)
        {
            float x = r.X + r.Width / 2f, y = r.Y + r.Height / 2f;
            g.DrawLines(arrow, [new PointF(x - sign * 3, y - 6), new PointF(x + sign * 3, y), new PointF(x - sign * 3, y + 6)]);
        }
        Chevron(prev, -1); Chevron(next, 1);
        using var dot = new SolidBrush(Color.FromArgb(123, 184, 215));
        using var active = new SolidBrush(Color.FromArgb(65, 217, 226));
        for (int i = 0; i < dots.Length; i++)
        {
            var r = dots[i];
            if (i == (_target >= 0 ? _target : _current))
                g.FillEllipse(active, r.X + 4, r.Y + 6, 12, 12);
            else g.FillEllipse(dot, r.X + 6, r.Y + 8, 8, 8);
        }
    }

    private static GraphicsPath Rounded(Rectangle r, int radius)
    {
        int d = Math.Max(2, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        var p = new GraphicsPath();
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static void DrawCover(Graphics g, Image image, Rectangle dest, bool product)
    {
        float boundWidth = product ? image.Width * .57f : image.Width;
        float ratio = (float)dest.Width / dest.Height;
        float w = Math.Min(boundWidth, image.Height * ratio), h = w / ratio;
        var source = new RectangleF((boundWidth - w) / 2, (image.Height - h) / 2, w, h);
        g.DrawImage(image, dest, source, GraphicsUnit.Pixel);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            foreach (var image in _images) image.Dispose();
        }
        base.Dispose(disposing);
    }
}
