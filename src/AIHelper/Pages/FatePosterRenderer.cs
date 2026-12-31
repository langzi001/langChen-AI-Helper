using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pages;

/// <summary>命理分享图：总评横幅 + K 线 + 六张维度卡片（三列两行），深色页风，不含币圈。</summary>
public static class FatePosterRenderer
{
    public const int Width = 1100;
    public const int Height = 980;

    public static Bitmap Render(FateReport report, Bitmap? kline)
    {
        var bmp = new Bitmap(Width, Height);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Theme.Bg);

        using var titleFont = new Font("微软雅黑", 22f, FontStyle.Bold);
        using var subFont = new Font("微软雅黑", 10f);
        using var cardTitle = new Font("微软雅黑", 12.5f, FontStyle.Bold);
        using var bodyFont = new Font("微软雅黑", 9.5f);
        using var scoreFont = new Font("微软雅黑", 11f, FontStyle.Bold);
        using var capFont = new Font("微软雅黑", 8f);

        const float pad = 28f;
        float x = pad;
        float y = 22f;
        using (var b = new SolidBrush(Theme.Text))
            g.DrawString("人生 K 线", titleFont, b, x, y);
        y += 38;
        string bazi = report.bazi != null && report.bazi.Length > 0
            ? string.Join("  ", report.bazi) : "";
        using (var b = new SolidBrush(Theme.Sub))
            g.DrawString(string.IsNullOrEmpty(bazi) ? "仅供娱乐，理性看待，勿迷信" : bazi + "    仅供娱乐，勿迷信",
                subFont, b, x, y);
        y += 26;

        var sumRect = new RectangleF(x, y, Width - pad * 2, 108f);
        DrawRoundCard(g, sumRect, Theme.Surface, Theme.Purple);
        using (var b = new SolidBrush(Theme.Purple))
            g.DrawString("总评  " + report.summaryScore + " / 10", cardTitle, b, sumRect.X + 18, sumRect.Y + 12);
        DrawWrapped(g, report.summary ?? "", bodyFont, Theme.Text,
            new RectangleF(sumRect.X + 18, sumRect.Y + 40, sumRect.Width - 36, sumRect.Height - 52));
        y += 122;

        var kRect = new RectangleF(x, y, Width - pad * 2, 142f);
        DrawRoundCard(g, kRect, Theme.Input, Theme.Border);
        if (kline != null)
        {
            var dest = new RectangleF(kRect.X + 8, kRect.Y + 8, kRect.Width - 16, kRect.Height - 16);
            g.DrawImage(kline, dest);
        }
        y += 156;

        var cards = new (string title, string body, int score, Color accent)[]
        {
            ("性格分析", report.personality, report.personalityScore, Theme.Cyan),
            ("事业行业", report.career, report.careerScore, Theme.Blue),
            ("财富层级", report.wealth, report.wealthScore, Theme.Amber),
            ("婚姻情感", report.relationship, report.relationshipScore, Theme.Pink),
            ("健康提醒", report.health, report.healthScore, Theme.Green),
            ("六亲关系", report.family, report.familyScore, Theme.Purple),
        };

        float gap = 14f;
        float inner = Width - pad * 2;
        float cardW = (inner - gap * 2) / 3f;
        float cardH = 268f;
        for (int i = 0; i < cards.Length; i++)
        {
            int col = i % 3, row = i / 3;
            var r = new RectangleF(x + col * (cardW + gap), y + row * (cardH + gap), cardW, cardH);
            DrawDimCard(g, r, cards[i].title, cards[i].body ?? "", cards[i].score, cards[i].accent,
                cardTitle, bodyFont, scoreFont, capFont);
        }

        return bmp;
    }

    private static void DrawDimCard(Graphics g, RectangleF r, string title, string body, int score,
        Color accent, Font titleFont, Font bodyFont, Font scoreFont, Font capFont)
    {
        DrawRoundCard(g, r, Theme.Surface, accent);
        using (var bar = new SolidBrush(accent))
        {
            using var path = Rounded(new RectangleF(r.X, r.Y + 14, 5, r.Height - 28), 2.5f);
            g.FillPath(bar, path);
        }
        using (var b = new SolidBrush(accent))
            g.DrawString(title, titleFont, b, r.X + 18, r.Y + 14);

        DrawWrapped(g, body, bodyFont, Theme.Text,
            new RectangleF(r.X + 18, r.Y + 44, r.Width - 32, r.Height - 100));

        float bx = r.X + 18, by = r.Bottom - 42, bw = r.Width - 36, bh = 8;
        using (var b = new SolidBrush(Theme.Sub))
            g.DrawString("RATING", capFont, b, bx, by - 16);
        string sc = Math.Clamp(score, 0, 10) + " / 10";
        var sz = g.MeasureString(sc, scoreFont);
        using (var b = new SolidBrush(Theme.Text))
            g.DrawString(sc, scoreFont, b, r.Right - 16 - sz.Width, by - 18);

        using (var track = Rounded(new RectangleF(bx, by, bw, bh), 4))
        using (var tb = new SolidBrush(Color.FromArgb(60, Theme.Border)))
            g.FillPath(tb, track);
        float fillW = bw * (Math.Clamp(score, 0, 10) / 10f);
        if (fillW > 4)
        {
            using var fill = Rounded(new RectangleF(bx, by, fillW, bh), 4);
            using var fb = new SolidBrush(accent);
            g.FillPath(fb, fill);
        }
    }

    private static void DrawRoundCard(Graphics g, RectangleF r, Color fill, Color accent)
    {
        using var path = Rounded(r, 14);
        using (var b = new SolidBrush(fill))
            g.FillPath(b, path);
        using (var p = new Pen(Color.FromArgb(80, accent), 1.2f))
            g.DrawPath(p, path);
    }

    private static void DrawWrapped(Graphics g, string text, Font font, Color color, RectangleF rect)
    {
        if (string.IsNullOrWhiteSpace(text) || rect.Width < 4 || rect.Height < 4) return;
        using var b = new SolidBrush(color);
        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Near,
            Trimming = StringTrimming.EllipsisWord,
            FormatFlags = StringFormatFlags.LineLimit,
        };
        g.DrawString(text.Trim(), font, b, rect, sf);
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
}
