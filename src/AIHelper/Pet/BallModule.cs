// =================================================================================
//  光滑 3D 球模型（独立文件，从 CatModule 抽出）
//  体积光 + 边缘轮廓 + 高光 + 接触阴影。不依赖猫 / 键盘。
//
//  用法：
//    var ball = new AIHelper.Pet.BallRenderer(g);
//    ball.Draw(cx, cy, radius, Color.FromArgb(232, 96, 72));
//  离线预览：AIHelper.BallRenderTest.Run(输出目录);
// =================================================================================

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace AIHelper.Pet
{
    /// <summary>GDI+ 光滑 3D 球体。</summary>
    public sealed class BallRenderer
    {
        private readonly Graphics g;

        public BallRenderer(Graphics g) => this.g = g;

        public void Draw(float cx, float cy, float radius, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float r = Math.Max(4f, radius);

            DrawContactShadow(cx, cy, r);
            DrawBody(cx, cy, r, color);
            DrawTerminator(cx, cy, r, color);
            DrawRim(cx, cy, r, color);
            DrawSpecular(cx, cy, r);
        }

        private void DrawContactShadow(float cx, float cy, float r)
        {
            float sy = cy + r * 0.78f;
            for (int i = 6; i >= 1; i--)
            {
                float t = i / 6f;
                float rw = r * (0.72f + 0.38f * t);
                float rh = r * (0.14f + 0.10f * t);
                int a = (int)(28 * (1f - t * 0.55f));
                using var b = new SolidBrush(Color.FromArgb(a, 8, 10, 16));
                g.FillEllipse(b, cx - rw, sy - rh * 0.35f, rw * 2f, rh * 2f);
            }
        }

        private void DrawBody(float cx, float cy, float r, Color color)
        {
            using var path = new GraphicsPath();
            path.AddEllipse(cx - r, cy - r, r * 2f, r * 2f);

            using var fill = new PathGradientBrush(path)
            {
                CenterPoint = new PointF(cx - r * 0.34f, cy - r * 0.40f),
                CenterColor = Mix(Color.White, Lighten(color, 0.42f), 0.22f),
                FocusScales = new PointF(0.42f, 0.42f),
            };
            fill.SurroundColors = new[] { Darken(color, 0.38f) };
            g.FillPath(fill, path);

            using var ambPath = new GraphicsPath();
            ambPath.AddEllipse(cx - r * 0.92f, cy - r * 0.15f, r * 1.84f, r * 1.12f);
            using (var clip = new Region(path))
            {
                var old = g.Clip;
                g.SetClip(clip, CombineMode.Intersect);
                using var amb = new PathGradientBrush(ambPath)
                {
                    CenterPoint = new PointF(cx + r * 0.12f, cy + r * 0.55f),
                    CenterColor = Color.FromArgb(70, Darken(color, 0.55f)),
                };
                amb.SurroundColors = new[] { Color.FromArgb(0, color) };
                g.FillPath(amb, ambPath);
                g.Clip = old;
            }
        }

        private void DrawTerminator(float cx, float cy, float r, Color color)
        {
            using var ring = new Pen(Color.FromArgb(55, Darken(color, 0.62f)), Math.Max(1.2f, r * 0.018f));
            g.DrawEllipse(ring, cx - r, cy - r, r * 2f, r * 2f);
        }

        private void DrawRim(float cx, float cy, float r, Color color)
        {
            using var path = new GraphicsPath();
            path.AddEllipse(cx - r, cy - r, r * 2f, r * 2f);
            using var rimPath = new GraphicsPath();
            rimPath.AddEllipse(cx - r * 0.18f, cy - r * 0.22f, r * 2.05f, r * 2.05f);
            using (var clip = new Region(path))
            {
                var old = g.Clip;
                g.SetClip(clip, CombineMode.Intersect);
                using var rim = new PathGradientBrush(rimPath)
                {
                    CenterPoint = new PointF(cx + r * 0.62f, cy + r * 0.18f),
                    CenterColor = Color.FromArgb(90, Mix(Color.White, Lighten(color, 0.25f), 0.45f)),
                };
                rim.SurroundColors = new[] { Color.FromArgb(0, color) };
                g.FillPath(rim, rimPath);
                g.Clip = old;
            }
        }

        private void DrawSpecular(float cx, float cy, float r)
        {
            DrawGlow(cx - r * 0.32f, cy - r * 0.38f, r * 0.28f, r * 0.20f, Color.FromArgb(230, 255, 255, 255));
            DrawGlow(cx - r * 0.30f, cy - r * 0.40f, r * 0.12f, r * 0.09f, Color.FromArgb(255, 255, 255, 255));
            DrawGlow(cx - r * 0.18f, cy - r * 0.22f, r * 0.07f, r * 0.05f, Color.FromArgb(160, 255, 255, 255));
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
}

namespace AIHelper
{
    using AIHelper.Pet;

    /// <summary>离线把球渲成 PNG。编译后调用 BallRenderTest.Run(输出目录)。</summary>
    public static class BallRenderTest
    {
        public static void Run(string outDir)
        {
            Directory.CreateDirectory(outDir);

            using (var bmp = new Bitmap(420, 460))
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(40, 44, 52));
                new BallRenderer(g).Draw(210f, 220f, 148f, Color.FromArgb(232, 96, 72));
                bmp.Save(Path.Combine(outDir, "_ball.png"), ImageFormat.Png);
            }

            var colors = new (string name, Color c)[]
            {
                ("珊瑚", Color.FromArgb(232, 96, 72)),
                ("金", Color.FromArgb(232, 186, 74)),
                ("青", Color.FromArgb(56, 186, 176)),
                ("紫", Color.FromArgb(132, 98, 214)),
                ("蓝", Color.FromArgb(64, 132, 230)),
                ("白瓷", Color.FromArgb(236, 236, 240)),
            };
            int cols = 3, cell = 260;
            using (var bmp = new Bitmap(cols * cell, 2 * cell))
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(40, 44, 52));
                var ball = new BallRenderer(g);
                using var font = new Font("微软雅黑", 13f, FontStyle.Bold);
                for (int i = 0; i < colors.Length; i++)
                {
                    int col = i % cols, row = i / cols;
                    float cx = col * cell + cell / 2f;
                    float cy = row * cell + cell / 2f + 6f;
                    ball.Draw(cx, cy, 78f, colors[i].c);
                    g.DrawString(colors[i].name, font, Brushes.White, col * cell + 12, row * cell + 10);
                }
                bmp.Save(Path.Combine(outDir, "_ball_all.png"), ImageFormat.Png);
            }
        }
    }
}
