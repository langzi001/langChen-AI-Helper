using System.Drawing;
using System.Drawing.Drawing2D;

namespace AIHelper.Pet;

/// <summary>
/// 矢量猫渲染器：用 GDI+ 路径/贝塞尔/渐变绘制一只能肢体级动画的蹲坐橘猫。
/// 照素材库（docs/猫素材库）实测几何重绘：
///   - 头身比例：头宽 ≈ 身体胸宽 ≈ 0.5×身体臀宽（坐姿梨形，上窄下宽）
///   - 头：上圆下略收的椭圆；身体：梨形坐姿
///   - 白色胸腹：从下巴一路延伸到身体下部（素材显著特征，大块白肚皮）
///   - 耳朵：头顶两侧三角带弧度；眼睛：大圆眼黄绿虹膜
///   - 尾巴：粗壮、从身体右侧甩出上翘
/// 坐标约定：以 (cx, baseY) 为坐姿底部基线，所有部件相对它定位。
/// </summary>
public sealed class CatRenderer
{
    private readonly CatPalette p;
    private readonly Graphics g;
    private readonly float cx;
    private readonly float baseY;
    private readonly float s;

    public CatRenderer(Graphics g, CatPalette palette, float centerX, float baseY, float scale)
    {
        this.g = g;
        this.p = palette;
        this.cx = centerX;
        this.baseY = baseY;
        this.s = scale;
    }

    // ---- 布局（素材比例：臀宽 ≈ 2×头宽，梨形上窄下宽）----
    private float HeadW => 80f * s;            // 头宽（收窄，占臀宽约 0.5）
    private float HeadH => 78f * s;            // 头高
    private float HeadCY => baseY - 120f * s;  // 头中心 Y
    private float HeadTop => HeadCY - HeadH / 2;    // baseY - 159s
    private float HeadBottom => HeadCY + HeadH / 2; // baseY - 81s
    private float HeadLeft => cx - HeadW / 2;

    private float BodyTop => baseY - 84f * s;  // 身体顶部（胸，与头下巴衔接）
    private float BodyW => 168f * s;           // 身体臀宽（坐姿底座，≈2×头宽）
    private float BodyH => 84f * s;            // 身体高（BodyTop → baseY）

    private float EyeY => HeadCY - HeadH * 0.04f;
    private float EyeDX => HeadW * 0.27f;
    private float EyeR => HeadW * 0.18f;       // 大圆眼

    public void Draw(CatPose pose)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        DrawTail(pose);
        DrawBody(pose);
        DrawFrontPaws(pose);
        DrawHead(pose);
    }

    // ---------- 尾巴：粗壮，从身体右侧甩出，向上翘起；TailSway 上下浮动 ----------
    private void DrawTail(CatPose pose)
    {
        float bob = pose.TailSway * 7f * s;
        using var pen = new Pen(p.Fur, 20f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };

        var pts = new PointF[]
        {
            new(cx + BodyW * 0.30f, baseY - 14f * s),            // 尾巴根（身体右下方）
            new(cx + BodyW * 0.50f, baseY - 20f * s),
            new(cx + BodyW * 0.60f, baseY - 42f * s),
            new(cx + BodyW * 0.56f, baseY - 66f * s + bob),
            new(cx + BodyW * 0.34f, baseY - 86f * s + bob),      // 尾尖上翘
        };
        using var path = new GraphicsPath();
        path.AddCurve(pts);
        g.DrawPath(pen, path);

        using var tip = new SolidBrush(p.FurLight);
        var tipPos = pts[^1];
        g.FillEllipse(tip, tipPos.X - 9f * s, tipPos.Y - 9f * s, 18f * s, 18f * s);
    }

    // ---------- 身体：坐姿梨形（上窄下宽），大块白肚皮从胸延伸到腹底 ----------
    private void DrawBody(CatPose pose)
    {
        float bw = BodyW, bh = BodyH;
        float bx = cx - bw / 2;
        float by = BodyTop;

        // 梨形身体：胸窄（≈臀宽一半）、向下坐实变宽（臀）
        using var bodyPath = new GraphicsPath();
        bodyPath.StartFigure();
        bodyPath.AddBezier(
            bx + bw * 0.32f, by,                       // 胸顶左
            bx + bw * 0.12f, by + bh * 0.40f,          // 左胸渐收
            bx + bw * 0.10f, by + bh * 0.98f,
            bx + bw * 0.24f, by + bh);                 // 左臀
        bodyPath.AddBezier(
            bx + bw * 0.24f, by + bh,
            bx + bw * 0.50f, by + bh + 4f * s,
            bx + bw * 0.76f, by + bh,
            bx + bw * 0.90f, by + bh);                 // 右臀
        bodyPath.AddBezier(
            bx + bw * 0.90f, by + bh,
            bx + bw * 0.88f, by + bh * 0.40f,
            bx + bw * 0.68f, by,
            bx + bw * 0.32f, by);                      // 胸顶右
        bodyPath.CloseFigure();

        using var bodyBrush = new LinearGradientBrush(
            new PointF(bx, by), new PointF(bx + bw, by + bh), p.FurLight, p.Fur);
        g.FillPath(bodyBrush, bodyPath);

        // 大块白肚皮：从胸上部延伸到腹底（素材显著特征），两侧留足橙色边
        using var bellyPath = new GraphicsPath();
        bellyPath.StartFigure();
        bellyPath.AddBezier(
            cx - bw * 0.08f, by + bh * 0.10f,      // 胸上部（下巴下方）
            cx - bw * 0.16f, by + bh * 0.52f,
            cx - bw * 0.12f, by + bh * 0.98f,
            cx, by + bh * 0.98f);
        bellyPath.AddBezier(
            cx, by + bh * 0.98f,
            cx + bw * 0.12f, by + bh * 0.98f,
            cx + bw * 0.16f, by + bh * 0.52f,
            cx + bw * 0.08f, by + bh * 0.10f);
        bellyPath.CloseFigure();
        using var bellyBrush = new SolidBrush(p.Belly);
        g.FillPath(bellyBrush, bellyPath);

        // 虎斑条纹（身体两侧，斜向下）
        if (p.Tabby is { } tb)
        {
            using var tabbyPen = new Pen(tb, 5f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            for (int i = 0; i < 3; i++)
            {
                float yy = by + bh * (0.26f + i * 0.22f);
                g.DrawLine(tabbyPen, bx + bw * 0.04f, yy, bx + bw * 0.22f, yy + 6f * s);
                g.DrawLine(tabbyPen, bx + bw * 0.96f, yy, bx + bw * 0.78f, yy + 6f * s);
            }
        }
    }

    // ---------- 前爪：两只并排在前，脚趾分明；支持「抓鼠标」伸出 ----------
    private void DrawFrontPaws(CatPose pose)
    {
        float pawW = 40f * s;
        float pawH = 24f * s;
        float pawY = baseY - pawH * 0.5f;

        float leftLift = pose.LeftPaw * 12f * s;
        float rightLift = pose.RightPaw * 12f * s;

        // 抓鼠标：整只前爪朝鼠标方向伸出（ReachX/ReachY 决定伸向，Reach 决定幅度）
        float reachX = pose.ReachX * 30f * s * pose.Reach;
        float reachY = -pose.ReachY * 22f * s * pose.Reach;

        DrawPaw(cx - BodyW * 0.28f + reachX, pawY - leftLift + reachY, pawW, pawH);
        DrawPaw(cx + BodyW * 0.28f - pawW + reachX, pawY - rightLift + reachY, pawW, pawH);
    }

    private void DrawPaw(float x, float y, float w, float h)
    {
        using var pawPath = new GraphicsPath();
        pawPath.AddEllipse(x, y, w, h);
        using var pawBrush = new LinearGradientBrush(new PointF(x, y), new PointF(x, y + h), p.FurLight, p.Fur);
        g.FillPath(pawBrush, pawPath);

        using var toe = new SolidBrush(p.PawColor);
        g.FillEllipse(toe, x + w * 0.04f, y + h * 0.34f, w * 0.24f, h * 0.50f);
        g.FillEllipse(toe, x + w * 0.38f, y + h * 0.42f, w * 0.22f, h * 0.48f);
        g.FillEllipse(toe, x + w * 0.70f, y + h * 0.34f, w * 0.24f, h * 0.50f);
    }

    // ---------- 头 ----------
    private void DrawHead(CatPose pose)
    {
        float hw = HeadW, hh = HeadH;
        float hx = HeadLeft, hy = HeadTop;

        var saved = g.Save();
        float ang = pose.HeadAngle * 0.45f;
        g.TranslateTransform(cx, HeadCY + hh * 0.5f);
        g.RotateTransform(ang * 180f / (float)Math.PI);
        g.TranslateTransform(-cx, -(HeadCY + hh * 0.5f));

        // 耳朵（头顶两侧，向外向上竖立）
        DrawEar(cx - hw * 0.34f, HeadTop + hh * 0.18f, 1.0f);
        DrawEar(cx + hw * 0.34f, HeadTop + hh * 0.18f, -1.0f);

        // 头部主体：上圆下略收的椭圆
        using var headPath = new GraphicsPath();
        headPath.StartFigure();
        headPath.AddBezier(
            hx + hw * 0.50f, hy,
            hx + hw * 0.97f, hy + hh * 0.04f,
            hx + hw * 0.95f, hy + hh * 0.42f,
            hx + hw * 0.80f, hy + hh * 0.68f);
        headPath.AddBezier(
            hx + hw * 0.80f, hy + hh * 0.68f,
            hx + hw * 0.88f, hy + hh * 0.88f,
            hx + hw * 0.70f, hy + hh * 0.99f,
            hx + hw * 0.50f, hy + hh);
        headPath.AddBezier(
            hx + hw * 0.50f, hy + hh,
            hx + hw * 0.30f, hy + hh * 0.99f,
            hx + hw * 0.12f, hy + hh * 0.88f,
            hx + hw * 0.20f, hy + hh * 0.68f);
        headPath.AddBezier(
            hx + hw * 0.20f, hy + hh * 0.68f,
            hx + hw * 0.05f, hy + hh * 0.42f,
            hx + hw * 0.03f, hy + hh * 0.04f,
            hx + hw * 0.50f, hy);
        headPath.CloseFigure();

        using var headBrush = new LinearGradientBrush(new PointF(hx, hy), new PointF(hx, hy + hh), p.FurLight, p.Fur);
        g.FillPath(headBrush, headPath);

        // 口鼻白区（下半脸，与胸腹白区自然衔接）
        float mzW = hw * 0.56f;
        float mzH = hh * 0.34f;
        float mzX = cx - mzW / 2;
        float mzY = HeadCY + hh * 0.16f;
        using var muzzlePath = new GraphicsPath();
        muzzlePath.AddEllipse(mzX, mzY, mzW, mzH);
        using var muzzleBrush = new SolidBrush(p.Belly);
        g.FillPath(muzzleBrush, muzzlePath);

        // 额头虎斑「M」字纹
        if (p.Tabby is { } tb)
        {
            using var tabbyPen = new Pen(tb, 4f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            for (int i = 0; i < 3; i++)
            {
                float off = (i - 1) * 15f * s;
                g.DrawLine(tabbyPen, cx + off - 4f * s, hy + 4f * s, cx + off, hy + 28f * s);
            }
            g.DrawLine(tabbyPen, hx + hw * 0.10f, HeadCY + hh * 0.24f, hx + hw * 0.27f, HeadCY + hh * 0.22f);
            g.DrawLine(tabbyPen, hx + hw * 0.90f, HeadCY + hh * 0.24f, hx + hw * 0.73f, HeadCY + hh * 0.22f);
        }

        DrawFace(pose);
        g.Restore(saved);
    }

    private void DrawEar(float tipX, float baseY, float dir)
    {
        // 耳朵：竖立但「尖角削平」——顶部与外侧角都更圆润，不尖锐
        float ew = 30f * s;   // 耳根宽
        float eh = 38f * s;   // 耳高（略降，配合削平）

        float tipY = baseY - eh * 0.82f;   // 耳尖（降低，顶部更平）
        float baseOutX = tipX + dir * ew * 0.5f;
        float baseInX = tipX - dir * ew * 0.5f;

        using var earPath = new GraphicsPath();
        earPath.StartFigure();
        // 内侧边（微凹）
        earPath.AddBezier(
            baseInX, baseY,
            tipX - dir * ew * 0.30f, baseY - eh * 0.26f,
            tipX - dir * ew * 0.10f, tipY + eh * 0.10f,
            tipX - dir * ew * 0.02f, tipY);
        // 顶部（削平的横边，带圆角）——不再收敛到一点
        earPath.AddBezier(
            tipX - dir * ew * 0.02f, tipY,
            tipX, tipY,
            tipX, tipY,
            tipX + dir * ew * 0.04f, tipY);
        // 外侧边（微凸但角更圆润）
        earPath.AddBezier(
            tipX + dir * ew * 0.04f, tipY,
            tipX + dir * ew * 0.14f, tipY + eh * 0.12f,
            tipX + dir * ew * 0.40f, baseY - eh * 0.26f,
            baseOutX, baseY);
        earPath.CloseFigure();

        using var earBrush = new LinearGradientBrush(
            new PointF(tipX - dir * ew * 0.5f, baseY), new PointF(tipX + dir * ew * 0.5f, baseY), p.EarOuter, p.FurLight);
        g.FillPath(earBrush, earPath);

        // 耳内粉（削平后的三角，顶部更宽）
        var inner = new PointF[]
        {
            new(tipX - dir * ew * 0.27f, baseY - eh * 0.08f),
            new(tipX - dir * ew * 0.06f, tipY + eh * 0.16f),
            new(tipX + dir * ew * 0.06f, tipY + eh * 0.16f),
            new(tipX + dir * ew * 0.25f, baseY - eh * 0.08f),
        };
        using var innerPath = new GraphicsPath();
        innerPath.AddPolygon(inner);
        using var innerBrush = new SolidBrush(p.EarInner);
        g.FillPath(innerBrush, innerPath);
    }

    private void DrawFace(CatPose pose)
    {
        DrawEye(cx - EyeDX, EyeY, EyeR, pose, left: true);
        DrawEye(cx + EyeDX, EyeY, EyeR, pose, left: false);

        // 鼻子（粉色三角）
        float noseY = HeadCY + HeadH * 0.26f;
        using var nosePath = new GraphicsPath();
        nosePath.StartFigure();
        nosePath.AddBezier(cx - 6f * s, noseY, cx - 6f * s, noseY - 7f * s, cx + 6f * s, noseY - 7f * s, cx + 6f * s, noseY);
        nosePath.AddLine(cx + 6f * s, noseY, cx + 3.4f * s, noseY + 6f * s);
        nosePath.AddLine(cx + 3.4f * s, noseY + 6f * s, cx, noseY + 7f * s);
        nosePath.AddLine(cx, noseY + 7f * s, cx - 3.4f * s, noseY + 6f * s);
        nosePath.CloseFigure();
        using var noseBrush = new SolidBrush(p.Nose);
        g.FillPath(noseBrush, nosePath);

        // 嘴（ω 形）
        using var mouthPen = new Pen(Color.FromArgb(150, 110, 100), 2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(mouthPen, cx - 9.5f * s, noseY + 3f * s, 9.5f * s, 9.5f * s, 0, 180);
        g.DrawArc(mouthPen, cx, noseY + 3f * s, 9.5f * s, 9.5f * s, 0, 180);

        // 腮红
        using var blushBrush = new SolidBrush(Color.FromArgb(120, p.Blush));
        g.FillEllipse(blushBrush, cx - EyeDX - 19f * s, EyeY + 13f * s, 13f * s, 8f * s);
        g.FillEllipse(blushBrush, cx + EyeDX + 6f * s, EyeY + 13f * s, 13f * s, 8f * s);

        DrawWhiskers(noseY);
    }

    private void DrawEye(float x, float y, float r, CatPose pose, bool left)
    {
        float blink = pose.Blink;
        Color iris = left || !p.Heterochromia ? p.Iris : p.Iris2;

        if (blink > 0.6f)
        {
            using var pen = new Pen(Color.FromArgb(90, 80, 78), 2.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(pen, x - r, y - r, r * 2, r * 2, 20, 140);
            return;
        }

        using var white = new SolidBrush(Color.FromArgb(255, 255, 255));
        g.FillEllipse(white, x - r, y - r, r * 2, r * 2);

        using var irisBrush = new SolidBrush(iris);
        g.FillEllipse(irisBrush, x - r * 0.96f, y - r * 0.84f, r * 1.92f, r * 1.82f);

        float px = x + pose.EyeX * r * 0.45f;
        float py = y + pose.EyeY * r * 0.45f;
        using var pupilBrush = new SolidBrush(p.Pupil);
        g.FillEllipse(pupilBrush, px - r * 0.34f, py - r * 0.54f, r * 0.68f, r * 1.08f);

        using var hi = new SolidBrush(Color.FromArgb(255, 255, 255));
        g.FillEllipse(hi, px - r * 0.30f, py - r * 0.50f, r * 0.44f, r * 0.44f);
        g.FillEllipse(hi, px + r * 0.04f, py + r * 0.06f, r * 0.20f, r * 0.20f);
    }

    private void DrawWhiskers(float noseY)
    {
        using var pen = new Pen(Color.FromArgb(215, 215, 215), 1.5f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };

        for (int i = -1; i <= 1; i++)
        {
            float y0 = noseY - 3f * s + i * 9f * s;
            g.DrawLine(pen, cx - HeadW * 0.33f, y0, cx - HeadW * 0.62f, y0 + (i - 1) * 12f * s);
            g.DrawLine(pen, cx + HeadW * 0.33f, y0, cx + HeadW * 0.62f, y0 + (i - 1) * 12f * s);
        }
    }
}
