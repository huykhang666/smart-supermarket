using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Desktop.Views;

internal sealed class RevenueChartControl : Control
{
    private string[] _labels = [];
    private double[] _values = [];

    public RevenueChartControl()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
    }

    public void SetData(string[] labels, double[] values)
    {
        _labels = labels;
        _values = values;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var plot = new Rectangle(88, 18, Math.Max(0, Width - 110), Math.Max(0, Height - 58));
        if (plot.Width < 20 || plot.Height < 20) return;
        using var grid = new Pen(Color.FromArgb(224, 233, 241));
        using var ink = new SolidBrush(Color.FromArgb(71, 91, 112));
        using var line = new Pen(Color.FromArgb(0, 113, 205), 2.5f);
        using var dot = new SolidBrush(Color.FromArgb(0, 113, 205));
        using var font = new Font("Segoe UI", 9);
        double max = 0;
        foreach (double value in _values)
            if (double.IsFinite(value)) max = Math.Max(max, value);
        max = Math.Max(1, max);
        for (int i = 0; i <= 4; i++)
        {
            float y = plot.Bottom - plot.Height * i / 4f;
            g.DrawLine(grid, plot.Left, y, plot.Right, y);
            string text = (max * i / 4).ToString("N0") + " đ";
            var size = g.MeasureString(text, font);
            g.DrawString(text, font, ink, Math.Max(0, plot.Left - size.Width - 5), y - size.Height / 2);
        }
        PointF? previous = null;
        int count = _values.Length;
        for (int i = 0; i < count; i++)
        {
            if (!double.IsFinite(_values[i])) { previous = null; continue; }
            float x = plot.Left + plot.Width * (count == 1 ? .5f : (float)i / (count - 1));
            float y = plot.Bottom - (float)(Math.Clamp(_values[i], 0, max) / max * plot.Height);
            var point = new PointF(x, y);
            if (previous.HasValue) g.DrawLine(line, previous.Value, point);
            g.FillEllipse(dot, x - 3, y - 3, 6, 6);
            if (i < _labels.Length)
            {
                var size = g.MeasureString(_labels[i], font);
                g.DrawString(_labels[i], font, ink, x - size.Width / 2, plot.Bottom + 8);
            }
            previous = point;
        }
    }
}
