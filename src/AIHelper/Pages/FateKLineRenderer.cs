using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>人生 K 线：涨红跌绿蜡烛图。与时钟卡片同款抗锯齿，不引入前端框架。</summary>
public static class FateKLineRenderer
{
    public static Bitmap Render(List<FateKLinePoint> points, int width, int height)
    {
        width = Math.Max(80, width);
        height = Math.Max(60, height);
        var bmp = new Bitmap(width, height);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Theme.Input);

        if (points == null || points.Count == 0) return bmp;

        double max = 100;
        double min = 0;
        foreach (var p in points)
        {
            if (p.high > max) max = p.high;
            if (p.low < min) min = p.low;
        }
        if (max <= min) max = min + 1;
        double range = max - min;

        float padL = 28f, padR = 10f, padT = 10f, padB = 20f;
        float plotW = width - padL - padR;
        float plotH = height - padT - padB;
        if (plotW < 8 || plotH < 8) return bmp;

        float cw = plotW / points.Count;
        float bodyW = Math.Max(1f, cw * 0.62f);

        using (var grid = new Pen(Color.FromArgb(40, Theme.Border), 1f))
        {
            for (int i = 0; i <= 4; i++)
            {
                float y = padT + plotH * i / 4f;
                g.DrawLine(grid, padL, y, padL + plotW, y);
            }
        }

        using (var mid = new Pen(Color.FromArgb(70, Theme.Sub), 1f) { DashStyle = DashStyle.Dash })
        {
            float y50 = padT + (float)((max - 50) / range * plotH);
            g.DrawLine(mid, padL, y50, padL + plotW, y50);
        }

        float YOf(double v) => padT + (float)((max - v) / range * plotH);

        for (int i = 0; i < points.Count; i++)
        {
            var p = points[i];
            float cx = padL + cw * i + cw / 2f;
            double hi = Math.Max(p.high, Math.Max(p.open, p.close));
            double lo = Math.Min(p.low, Math.Min(p.open, p.close));
            bool up = p.close >= p.open;
            var color = up ? Theme.Red : Theme.Green;

            using (var pen = new Pen(color, Math.Max(1f, cw * 0.12f)))
                g.DrawLine(pen, cx, YOf(hi), cx, YOf(lo));

            float top = YOf(Math.Max(p.open, p.close));
            float h = Math.Max(1f, Math.Abs(YOf(p.open) - YOf(p.close)));
            using var b = new SolidBrush(color);
            g.FillRectangle(b, cx - bodyW / 2f, top, bodyW, h);
        }

        using var axisFont = new Font("微软雅黑", 7f);
        using var axisBrush = new SolidBrush(Theme.Sub);
        int[] marks = { 1, 20, 40, 60, 80, 100 };
        foreach (var age in marks)
        {
            int idx = -1;
            for (int i = 0; i < points.Count; i++)
                if (points[i].age == age) { idx = i; break; }
            if (idx < 0)
            {
                if (age == 1) idx = 0;
                else if (age == 100) idx = points.Count - 1;
            }
            if (idx < 0) continue;
            float cx = padL + cw * idx + cw / 2f;
            var label = age.ToString();
            var sz = g.MeasureString(label, axisFont);
            g.DrawString(label, axisFont, axisBrush, cx - sz.Width / 2f, height - padB + 2f);
        }

        return bmp;
    }
}
