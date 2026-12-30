using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace AIHelper.Pages;

/// <summary>
/// 工作钟悬停卡片：塑料面板 + 三块凸起玻璃瓷片。
/// 体积光 / 边缘轮廓 / 高光 / 接触阴影，和悬浮球同一套光感，不再是扁平色块。
/// </summary>
public sealed class ClockCardRenderer
{
    public const int Width = 292;
    public const int Height = 198;
    public const int DetailWidth = 348;
    public const int DetailHeight = 286;

    private const float PadX = 10f;
    private const float PadTop = 8f;
    public const float BodyW = 272f;
    public const float BodyH = 172f;
    public const float DetailBodyW = 328f;
    public const float DetailBodyH = 258f;
    private const float BodyRadius = 16f;

    private static readonly Font FontCaption = new("微软雅黑", 8f);
    private static readonly Font FontTime = new("微软雅黑", 22f, FontStyle.Bold);
    private static readonly Font FontChipTop = new("微软雅黑", 8f);
    private static readonly Font FontChipVal = new("微软雅黑", 13f, FontStyle.Bold);
    private static readonly Font FontChipValSm = new("微软雅黑", 11f, FontStyle.Bold);
    private static readonly Font FontChipUnit = new("微软雅黑", 8f);

    public readonly record struct Snapshot(
        Color Bg, Color Fg, Color Box, Color Label, Color Value,
        string Caption, string TimeText, float Progress,
        string Rest, string Payday, string Today,
        string Week = "", string Month = "");

    private readonly Graphics g;

    public ClockCardRenderer(Graphics g) => this.g = g;

    public static void DerivePalette(Color cardBg, Color cardFg, out Color box, out Color label, out Color value)
    {
        double lum = 0.299 * cardBg.R + 0.587 * cardBg.G + 0.114 * cardBg.B;
        if (lum >= 128)
        {
            box = Color.FromArgb(252, 250, 246);
            label = Color.FromArgb(120, 120, 120);
            value = Color.FromArgb(30, 30, 30);
        }
        else
        {
            box = Color.FromArgb(
                Math.Min(255, cardBg.R + 22),
                Math.Min(255, cardBg.G + 22),
                Math.Min(255, cardBg.B + 22));
            label = Color.FromArgb(190, 190, 190);
            value = cardFg;
        }
    }

    public void Draw(in Snapshot s)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        var body = new RectangleF(PadX, PadTop, BodyW, BodyH);

        DrawContactShadow(body, BodyRadius);
        DrawBody(body, BodyRadius, s.Bg);
        DrawBodySheen(body, BodyRadius, s.Bg);
        DrawGroove(body, s.Bg);

        DrawHeader(body, s);
        DrawProgress(body, s.Bg, s.Fg, s.Progress, 58f);

        float cardY = body.Y + 76f, cardH = 78f, gap = 8f, pad = 12f;
        float tileW = (BodyW - pad * 2f - gap * 2f) / 3f;
        float x = body.X + pad;

        DrawChip(new RectangleF(x, cardY, tileW, cardH), 10f, s.Box, s.Label, s.Value,
            "休息", s.Rest, "天", FontChipVal);
        x += tileW + gap;
        DrawChip(new RectangleF(x, cardY, tileW, cardH), 10f, s.Box, s.Label, s.Value,
            "发薪", s.Payday, "天", FontChipVal);
        x += tileW + gap;
        DrawChip(new RectangleF(x, cardY, tileW, cardH), 10f, s.Box, s.Label, s.Value,
            "今天赚了", s.Today, "元", FontChipValSm);
    }

    /// <summary>单击球展开的大层：今日 / 本周 / 本月已赚 + 发薪。</summary>
    public void DrawDetail(in Snapshot s)
    {
        var body = new RectangleF(PadX, PadTop, DetailBodyW, DetailBodyH);

        DrawContactShadow(body, BodyRadius);
        DrawBody(body, BodyRadius, s.Bg);
        DrawBodySheen(body, BodyRadius, s.Bg);
        DrawHeader(body, s);
        DrawProgress(body, s.Bg, s.Fg, s.Progress, 58f);

        float cardY = body.Y + 80f, cardH = 78f, gap = 8f, pad = 12f;
        float tileW = (DetailBodyW - pad * 2f - gap) / 2f;
        float x0 = body.X + pad;
        float x1 = x0 + tileW + gap;
        float y1 = cardY + cardH + gap;

        DrawChip(new RectangleF(x0, cardY, tileW, cardH), 10f, s.Box, s.Label, s.Value,
            "今天赚了", s.Today, "元", FontChipValSm);
        DrawChip(new RectangleF(x1, cardY, tileW, cardH), 10f, s.Box, s.Label, s.Value,
            "本周赚了", s.Week, "元", FontChipValSm);
        DrawChip(new RectangleF(x0, y1, tileW, cardH), 10f, s.Box, s.Label, s.Value,
            "本月赚了", s.Month, "元", FontChipValSm);
        DrawChip(new RectangleF(x1, y1, tileW, cardH), 10f, s.Box, s.Label, s.Value,
            "距发薪", s.Payday, "天", FontChipVal);
    }

    private void DrawHeader(RectangleF body, in Snapshot s)
    {
        using (var cap = new SolidBrush(Color.FromArgb(200, s.Fg)))
            g.DrawString(string.IsNullOrEmpty(s.Caption) ? "距离下班还有" : s.Caption,
                FontCaption, cap, body.X + 18f, body.Y + 9f);

        using (var shadow = new SolidBrush(Color.FromArgb(45, Darken(s.Bg, 0.65f))))
            g.DrawString(s.TimeText, FontTime, shadow, body.X + 17f, body.Y + 26.5f);
        using (var fg = new SolidBrush(s.Fg))
            g.DrawString(s.TimeText, FontTime, fg, body.X + 16f, body.Y + 25f);
    }

    private void DrawProgress(RectangleF body, Color bg, Color fg, float progress, float yOffset)
    {
        float y = body.Y + yOffset;
        float x0 = body.X + 18f;
        float w = body.Width - 36f;
        float h = 7f;
        var track = new RectangleF(x0, y, w, h);
        using (var tp = Rounded(track, h / 2f))
        using (var tb = new SolidBrush(Color.FromArgb(60, Darken(bg, 0.50f))))
            g.FillPath(tb, tp);

        float p = Math.Clamp(progress, 0f, 1f);
        if (p <= 0.008f) return;
        var fill = new RectangleF(x0, y, Math.Max(h, w * p), h);
        using var fp = Rounded(fill, h / 2f);
        using var fb = new SolidBrush(Color.FromArgb(220, fg));
        g.FillPath(fb, fp);
        using var rim = new Pen(Color.FromArgb(50, Mix(Color.White, fg, 0.4f)), 1f);
        g.DrawPath(rim, fp);
    }

    private void DrawContactShadow(RectangleF body, float radius)
    {
        for (int i = 7; i >= 1; i--)
        {
            float t = i / 7f;
            float expand = 2.2f * t;
            float dy = 4.2f * t;
            var r = new RectangleF(
                body.X - expand * 0.35f,
                body.Y + dy,
                body.Width + expand * 0.7f,
                body.Height + expand);
            int a = (int)(36 * (1f - t * 0.52f));
            using var path = Rounded(r, radius + expand * 0.4f);
            using var b = new SolidBrush(Color.FromArgb(a, 8, 10, 16));
            g.FillPath(b, path);
        }
    }

    private void DrawBody(RectangleF body, float radius, Color color)
    {
        using var path = Rounded(body, radius);

        // 以配置色为中轴，只做很轻的体积光，避免把 bgColor 洗偏
        using (var fill = new LinearGradientBrush(
            new PointF(body.X, body.Y),
            new PointF(body.Right, body.Bottom),
            Lighten(color, 0.06f),
            Darken(color, 0.08f)))
        {
            g.FillPath(fill, path);
        }

        using var ambPath = new GraphicsPath();
        ambPath.AddEllipse(
            body.X - body.Width * 0.08f,
            body.Y + body.Height * 0.28f,
            body.Width * 1.16f,
            body.Height * 0.95f);
        using (var clip = new Region(path))
        {
            var old = g.Clip;
            g.SetClip(clip, CombineMode.Intersect);
            using var amb = new PathGradientBrush(ambPath)
            {
                CenterPoint = new PointF(body.X + body.Width * 0.58f, body.Y + body.Height * 0.96f),
                CenterColor = Color.FromArgb(58, Darken(color, 0.42f)),
            };
            amb.SurroundColors = new[] { Color.FromArgb(0, color) };
            g.FillPath(amb, ambPath);
            g.Clip = old;
        }

        using var edge = new Pen(Color.FromArgb(70, Darken(color, 0.55f)), 1.1f);
        g.DrawPath(edge, path);

        using var rim = new Pen(Color.FromArgb(90, Mix(Color.White, Lighten(color, 0.28f), 0.5f)), 1.15f);
        var inset = body;
        inset.Inflate(-1.1f, -1.1f);
        using var ip = Rounded(inset, Math.Max(4f, radius - 1.1f));
        g.DrawPath(rim, ip);
    }

    private void DrawBodySheen(RectangleF body, float radius, Color color)
    {
        using var path = Rounded(body, radius);
        using var shine = new GraphicsPath();
        shine.AddEllipse(
            body.X + body.Width * 0.02f,
            body.Y - body.Height * 0.52f,
            body.Width * 0.96f,
            body.Height * 0.82f);
        using (var clip = new Region(path))
        {
            var old = g.Clip;
            g.SetClip(clip, CombineMode.Intersect);
            using var b = new PathGradientBrush(shine)
            {
                CenterPoint = new PointF(body.X + body.Width * 0.36f, body.Y + body.Height * 0.04f),
                CenterColor = Color.FromArgb(38, Mix(Color.White, Lighten(color, 0.22f), 0.28f)),
            };
            b.SurroundColors = new[] { Color.FromArgb(0, color) };
            g.FillPath(b, shine);
            g.Clip = old;
        }
    }

    private void DrawGroove(RectangleF body, Color color)
    {
        float y = body.Y + 66f;
        float x0 = body.X + 16f;
        float x1 = body.Right - 16f;
        using var dark = new Pen(Color.FromArgb(50, Darken(color, 0.55f)), 1f);
        using var light = new Pen(Color.FromArgb(55, Mix(Color.White, Lighten(color, 0.2f), 0.55f)), 1f);
        g.DrawLine(dark, x0, y, x1, y);
        g.DrawLine(light, x0, y + 1f, x1, y + 1f);
    }

    private void DrawChip(RectangleF r, float radius, Color box, Color label, Color value,
        string top, string val, string unit, Font valueFont)
    {
        // 接触阴影：瓷片浮在面板上
        for (int i = 4; i >= 1; i--)
        {
            float t = i / 4f;
            var sh = new RectangleF(r.X - 0.6f * t, r.Y + 1.4f * t, r.Width + 1.2f * t, r.Height + 1.8f * t);
            using var sp = Rounded(sh, radius + 0.6f * t);
            using var sb = new SolidBrush(Color.FromArgb((int)(28 * (1f - t * 0.4f)), 8, 10, 16));
            g.FillPath(sb, sp);
        }

        using var path = Rounded(r, radius);
        bool lightChip = 0.299 * box.R + 0.587 * box.G + 0.114 * box.B >= 140;

        // 凸面体积光：浅色底用搪瓷高光，深色底收住，避免洗白数字
        Color center = lightChip
            ? Mix(Color.White, Lighten(box, 0.22f), 0.22f)
            : Lighten(box, 0.20f);
        Color surround = Darken(box, lightChip ? 0.14f : 0.10f);
        using (var fill = new PathGradientBrush(path)
        {
            CenterPoint = new PointF(r.X + r.Width * 0.32f, r.Y + r.Height * 0.20f),
            CenterColor = center,
            FocusScales = lightChip ? new PointF(0.44f, 0.40f) : new PointF(0.55f, 0.50f),
        })
        {
            fill.SurroundColors = new[] { surround };
            g.FillPath(fill, path);
        }

        // 底部环境遮挡
        using var ambPath = new GraphicsPath();
        ambPath.AddEllipse(r.X - r.Width * 0.15f, r.Y + r.Height * 0.28f, r.Width * 1.3f, r.Height * 0.95f);
        using (var clip = new Region(path))
        {
            var old = g.Clip;
            g.SetClip(clip, CombineMode.Intersect);
            using var amb = new PathGradientBrush(ambPath)
            {
                CenterPoint = new PointF(r.X + r.Width * 0.5f, r.Y + r.Height * 0.98f),
                CenterColor = Color.FromArgb(lightChip ? 48 : 40, Darken(box, 0.40f)),
            };
            amb.SurroundColors = new[] { Color.FromArgb(0, box) };
            g.FillPath(amb, ambPath);
            g.Clip = old;
        }

        // 顶部高光
        int sheenA = lightChip ? 80 : 36;
        using var shine = new GraphicsPath();
        shine.AddEllipse(r.X + r.Width * 0.08f, r.Y - r.Height * 0.28f, r.Width * 0.70f, r.Height * 0.48f);
        using (var clip = new Region(path))
        {
            var old = g.Clip;
            g.SetClip(clip, CombineMode.Intersect);
            using var b = new PathGradientBrush(shine)
            {
                CenterPoint = new PointF(r.X + r.Width * 0.34f, r.Y + r.Height * 0.06f),
                CenterColor = Color.FromArgb(sheenA, 255, 255, 255),
            };
            b.SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) };
            g.FillPath(b, shine);
            g.Clip = old;
        }

        // 小镜面点，呼应悬浮球
        DrawGlow(r.X + r.Width * 0.22f, r.Y + r.Height * 0.14f, r.Width * 0.14f, r.Height * 0.07f,
            Color.FromArgb(lightChip ? 120 : 55, 255, 255, 255));

        using var edge = new Pen(Color.FromArgb(60, Darken(box, 0.48f)), 1.05f);
        g.DrawPath(edge, path);

        // 文字夹在圆角内，过长数值自动缩小，避免越界
        float inset = 4f;
        float innerW = Math.Max(8f, r.Width - inset * 2f);
        var labelRect = new RectangleF(r.X + inset, r.Y + 5f, innerW, 16f);
        var valueRect = new RectangleF(r.X + inset, r.Y + 22f, innerW, 26f);
        var unitRect = new RectangleF(r.X + inset, r.Bottom - 21f, innerW, 16f);
        using (var clip = new Region(path))
        {
            var old = g.Clip;
            g.SetClip(clip, CombineMode.Intersect);
            DrawCenteredFitted(top, FontChipTop, label, labelRect, 7f);
            DrawCenteredFitted(val, valueFont, value, valueRect, 8f);
            DrawCenteredFitted(unit, FontChipUnit, label, unitRect, 7f);
            g.Clip = old;
        }
    }

    private void DrawGlow(float cx, float cy, float rx, float ry, Color center)
    {
        using var path = new GraphicsPath();
        path.AddEllipse(cx - rx, cy - ry, rx * 2f, ry * 2f);
        using var b = new PathGradientBrush(path)
        {
            CenterPoint = new PointF(cx, cy),
            CenterColor = center,
        };
        b.SurroundColors = new[] { Color.FromArgb(0, center) };
        g.FillPath(b, path);
    }

    private void DrawCentered(string text, Font font, Color color, RectangleF rect)
    {
        using var b = new SolidBrush(color);
        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.None,
            FormatFlags = StringFormatFlags.NoWrap,
        };
        g.DrawString(text, font, b, rect, sf);
    }

    /// <summary>在矩形内居中绘制；超宽则降字号，保证不画出瓷片。</summary>
    private void DrawCenteredFitted(string text, Font font, Color color, RectangleF rect, float minSize)
    {
        if (string.IsNullOrEmpty(text) || rect.Width <= 1f || rect.Height <= 1f) return;
        Font use = font;
        bool owned = false;
        try
        {
            for (float sz = font.Size; sz >= minSize; sz -= 0.5f)
            {
                if (owned) { use.Dispose(); owned = false; }
                if (sz == font.Size) use = font;
                else { use = new Font(font.FontFamily, sz, font.Style); owned = true; }
                var measured = g.MeasureString(text, use);
                if (measured.Width <= rect.Width && measured.Height <= rect.Height + 2f) break;
            }
            DrawCentered(text, use, color, rect);
        }
        finally
        {
            if (owned) use.Dispose();
        }
    }

    private static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Max(1f, radius * 2f);
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static Color Lighten(Color c, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(c.A,
            (int)(c.R + (255 - c.R) * t),
            (int)(c.G + (255 - c.G) * t),
            (int)(c.B + (255 - c.B) * t));
    }

    private static Color Darken(Color c, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(c.A,
            (int)(c.R * (1f - t)),
            (int)(c.G * (1f - t)),
            (int)(c.B * (1f - t)));
    }

    private static Color Mix(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
}

/// <summary>离线把工作钟卡片渲成 PNG，便于核对材质。</summary>
public static class ClockCardRenderTest
{
    public static void Run(string outDir)
    {
        Directory.CreateDirectory(outDir);

        var samples = new (string name, string time, string fri, string pay, string earn, Color bg, Color fg)[]
        {
            ("暖橙", "04:12:37", "2", "16", "186.40", Color.FromArgb(255, 205, 155), Color.FromArgb(15, 23, 42)),
            ("深蓝", "01:08:05", "0", "3", "412.00", Color.FromArgb(30, 41, 59), Color.White),
            ("琥珀", "00:00:00", "4", "21", "8888.88", Color.FromArgb(245, 158, 11), Color.FromArgb(15, 23, 42)),
            ("绿色", "06:42:11", "1", "8", "95.50", Color.FromArgb(34, 197, 94), Color.White),
        };

        int cellW = ClockCardRenderer.Width + 24;
        int cellH = ClockCardRenderer.Height + 36;
        using (var bmp = new Bitmap(2 * cellW, 2 * cellH))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(40, 44, 52));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using var titleFont = new Font("微软雅黑", 11f, FontStyle.Bold);
            for (int i = 0; i < samples.Length; i++)
            {
                int col = i % 2, row = i / 2;
                float ox = col * cellW + 12;
                float oy = row * cellH + 28;
                using var layer = new Bitmap(ClockCardRenderer.Width, ClockCardRenderer.Height, PixelFormat.Format32bppArgb);
                using (var lg = Graphics.FromImage(layer))
                {
                    lg.Clear(Color.Transparent);
                    var s = samples[i];
                    ClockCardRenderer.DerivePalette(s.bg, s.fg, out var box, out var label, out var value);
                    new ClockCardRenderer(lg).Draw(new ClockCardRenderer.Snapshot(
                        s.bg, s.fg, box, label, value, "距离下班还有", s.time, 0.62f, s.fri, s.pay, s.earn,
                        "1864.00", "7420.00"));
                }
                g.DrawImage(layer, ox, oy);
                g.DrawString(samples[i].name, titleFont, Brushes.White, ox + 8, oy - 20);
                layer.Save(Path.Combine(outDir, $"_clock_card_{samples[i].name}.png"), ImageFormat.Png);
            }
            bmp.Save(Path.Combine(outDir, "_clock_card_all.png"), ImageFormat.Png);
        }

        var d = samples[0];
        ClockCardRenderer.DerivePalette(d.bg, d.fg, out var dBox, out var dLabel, out var dValue);
        using var detail = new Bitmap(ClockCardRenderer.DetailWidth, ClockCardRenderer.DetailHeight, PixelFormat.Format32bppArgb);
        using (var lg = Graphics.FromImage(detail))
        {
            lg.Clear(Color.Transparent);
            new ClockCardRenderer(lg).DrawDetail(new ClockCardRenderer.Snapshot(
                d.bg, d.fg, dBox, dLabel, dValue, "距离下班还有", d.time, 0.62f,
                "2", "16", "186.40", "1864.00", "7420.00"));
        }
        detail.Save(Path.Combine(outDir, "_clock_card_detail.png"), ImageFormat.Png);
    }
}
