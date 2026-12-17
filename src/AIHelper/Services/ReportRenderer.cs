using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Text.RegularExpressions;
using AIHelper.Common;

namespace AIHelper.Services;

/// <summary>
/// 群聊日报长图渲染 + 剪贴板复制 + 留痕。
/// 对齐 ds_analyze.py 的 render_report 深色卡片风格。
/// </summary>
public static class ReportRenderer
{
    // 配色（与 ds_analyze.py 一致）
    private static readonly Color Bg = Color.FromArgb(24, 30, 42);
    private static readonly Color HeaderBg = Color.FromArgb(36, 45, 62);
    private static readonly Color Accent = Color.FromArgb(59, 130, 246);
    private static readonly Color Hot = Color.FromArgb(239, 68, 68);
    private static readonly Color Mid = Color.FromArgb(245, 158, 11);
    private static readonly Color Low = Color.FromArgb(34, 197, 94);
    private static readonly Color Text = Color.FromArgb(232, 236, 242);
    private static readonly Color Sub = Color.FromArgb(156, 168, 186);
    private static readonly Color Card = Color.FromArgb(32, 40, 54);
    private static readonly Color CardLine = Color.FromArgb(45, 55, 72);

    private const int Width = 1080;
    private const int PadX = 56;
    private const int PadY = 48;
    private const int LineGap = 14;

    /// <summary>
    /// 中文字体族缓存。用 PrivateFontCollection 从字体文件加载，
    /// 因为 FontFamily(string) 构造器只接受字体名称、不接受文件路径（.ttc 路径会抛 ArgumentException）。
    /// </summary>
    private static FontFamily? _regularFamily;
    private static FontFamily? _boldFamily;

    private static FontFamily? LoadFontFamily(bool bold)
    {
        // 优先粗体字体，普通用 msyh
        var paths = bold
            ? new[] { @"C:\Windows\Fonts\msyhbd.ttc", @"C:\Windows\Fonts\msyh.ttc", @"C:\Windows\Fonts\simhei.ttf" }
            : new[] { @"C:\Windows\Fonts\msyh.ttc", @"C:\Windows\Fonts\simhei.ttf", @"C:\Windows\Fonts\simsun.ttc" };

        foreach (var p in paths)
        {
            if (!File.Exists(p)) continue;
            try
            {
                using var pfc = new PrivateFontCollection();
                pfc.AddFontFile(p);
                if (pfc.Families.Length > 0) return pfc.Families[0];
            }
            catch { /* 继续尝试下一个 */ }
        }
        return null;
    }

    private static Font MakeFont(float size, bool bold = false)
    {
        if (bold)
        {
            _boldFamily ??= LoadFontFamily(true);
            if (_boldFamily != null) return new Font(_boldFamily, size, FontStyle.Bold, GraphicsUnit.Pixel);
        }
        else
        {
            _regularFamily ??= LoadFontFamily(false);
            if (_regularFamily != null) return new Font(_regularFamily, size, FontStyle.Regular, GraphicsUnit.Pixel);
        }
        return new Font(FontFamily.GenericSansSerif, size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
    }

    /// <summary>渲染 markdown 为长图 PNG，保存到 outDir；返回图片路径，失败返回 null。</summary>
    public static string? Render(string markdown, string title, string outDir)
    {
        try
        {
            Directory.CreateDirectory(outDir);

            var titleFont = MakeFont(48, true);
            var subtitleFont = MakeFont(26);
            var sectionFont = MakeFont(36, true);
            var topicFont = MakeFont(30, true);
            var bodyFont = MakeFont(27);
            var smallFont = MakeFont(24);

            // 解析各段样式
            var parsed = ParseMarkdown(markdown);

            // 测量总高度
            using (var measure = new Bitmap(1, 1))
            using (var mg = Graphics.FromImage(measure))
            {
                int y = PadY;
                foreach (var (kind, text) in parsed)
                {
                    var font = kind switch
                    {
                        "title" => titleFont,
                        "section" => sectionFont,
                        "topic" => topicFont,
                        "bullet" or "sub" or "qa_q" or "qa_a" => bodyFont,
                        _ => subtitleFont,
                    };
                    var color = kind switch
                    {
                        "title" => Text,
                        "section" => Accent,
                        "topic" => topicHeatColor(text),
                        _ => Text,
                    };
                    var lines = Wrap(text, font, Width - PadX * 2, mg);
                    y += lines.Length * (font.Height + LineGap) + 8;
                }
                y += PadY;

                var height = Math.Max(y, 400);

                using var bmp = new Bitmap(Width, height);
                using var g = Graphics.FromImage(bmp);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.Clear(Bg);

                // 顶部标记
                using (var markBrush = new SolidBrush(Sub))
                using (var markFont = MakeFont(22))
                {
                    g.DrawString("【浪子-深辰】模块AI", markFont, markBrush, Width - 260, 16);
                }

                int cy = PadY + 30;
                foreach (var (kind, text) in parsed)
                {
                    var font = kind switch
                    {
                        "title" => titleFont,
                        "section" => sectionFont,
                        "topic" => topicFont,
                        "bullet" or "sub" or "qa_q" or "qa_a" => bodyFont,
                        _ => subtitleFont,
                    };
                    var color = kind switch
                    {
                        "title" => Text,
                        "section" => Accent,
                        "topic" => topicHeatColor(text),
                        "qa_q" => Accent,
                        "qa_a" => Low,
                        "sub" => Sub,
                        _ => Text,
                    };
                    var lines = Wrap(text, font, Width - PadX * 2, g);
                    using var brush = new SolidBrush(color);
                    foreach (var ln in lines)
                    {
                        g.DrawString(ln, font, brush, PadX, cy);
                        cy += font.Height + LineGap;
                    }
                    cy += 8;
                }

                var file = Path.Combine(outDir, $"{Sanitize(title)}_{DateTime.Now:yyyyMMdd_HHmmss}.png");
                bmp.Save(file, ImageFormat.Png);

                // 注意：复制剪贴板不在这里做——Render 可能在后台线程(Task.Run/MTA)执行，
                // Clipboard.SetImage 必须在 STA 线程调用，否则抛 ThreadStateException 被吞。
                // 由调用方在 UI 线程调用 CopyImageToClipboard。

                return file;
            }
        }
        catch { return null; }
    }

    private static Color topicHeatColor(string text)
    {
        if (text.Contains("高热")) return Hot;
        if (text.Contains("中热")) return Mid;
        if (text.Contains("低热")) return Low;
        return Accent;
    }

    private static List<(string kind, string text)> ParseMarkdown(string md)
    {
        var parsed = new List<(string, string)>();
        foreach (var line in md.Split('\n'))
        {
            var raw = line.TrimEnd();
            if (string.IsNullOrWhiteSpace(raw)) { parsed.Add(("gap", "")); continue; }
            var s = raw.Trim();
            int indent = raw.Length - raw.TrimStart().Length;
            if (s.StartsWith("# ")) parsed.Add(("title", s[2..].Trim()));
            else if (s.StartsWith("## ")) parsed.Add(("section", s[3..].Trim()));
            else if (s.StartsWith("### ")) parsed.Add(("topic", s[4..].Trim()));
            else if (s.StartsWith("Q：", StringComparison.OrdinalIgnoreCase) || s.StartsWith("Q:", StringComparison.OrdinalIgnoreCase)) parsed.Add(("qa_q", s[2..].Trim()));
            else if (s.StartsWith("A：", StringComparison.OrdinalIgnoreCase) || s.StartsWith("A:", StringComparison.OrdinalIgnoreCase)) parsed.Add(("qa_a", s[2..].Trim()));
            else if (Regex.IsMatch(s, @"^[-*]\s+")) parsed.Add(("bullet", s[2..].Trim()));
            else if (Regex.IsMatch(s, @"^\d+[.、]\s*")) parsed.Add(("bullet", Regex.Replace(s, @"^\d+[.、]\s*", "").Trim()));
            else if (indent >= 2) parsed.Add(("sub", s));
            else parsed.Add(("body", s));
        }
        return parsed;
    }

    private static string[] Wrap(string text, Font font, int maxWidth, Graphics g)
    {
        var lines = new List<string>();
        foreach (var raw in text.Split('\n'))
        {
            if (raw == "") { lines.Add(""); continue; }
            string cur = "";
            foreach (var ch in raw)
            {
                string test = cur + ch;
                if (g.MeasureString(test, font).Width <= maxWidth) cur = test;
                else { if (cur != "") lines.Add(cur); cur = ch.ToString(); }
            }
            if (cur != "") lines.Add(cur);
        }
        return lines.ToArray();
    }

    /// <summary>
    /// 把已渲染的图片复制到剪贴板。必须在 STA 线程（WinForms UI 线程）上调用，
    /// 否则 Clipboard.SetImage 会抛 ThreadStateException。
    /// </summary>
    public static void CopyImageToClipboard(string imagePath)
    {
        if (!File.Exists(imagePath)) return;
        try
        {
            using var bmp = new Bitmap(imagePath);
            // 重试一次，应对剪贴板被其它进程短暂占用（CLIPBRD_E_CANT_OPEN）
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    Clipboard.SetImage(bmp);
                    return;
                }
                catch
                {
                    if (i == 2) break;
                    System.Threading.Thread.Sleep(80);
                }
            }
        }
        catch { /* 复制失败不阻塞主流程 */ }
    }

    private static string Sanitize(string s)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s;
    }
}
