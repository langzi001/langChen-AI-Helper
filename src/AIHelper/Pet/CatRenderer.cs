using System.Drawing;
using System.Drawing.Drawing2D;

namespace AIHelper.Pet;

/// <summary>
/// 矢量猫渲染器：用 GDI+ 路径/贝塞尔/渐变绘制一只能肢体级动画的「蹲姿」猫。
/// 蹲姿（区别于坐姿）：
///   - 身体整体更高、更竖直（上窄下宽的梨形，但重心更高）
///   - 后脚（脚掌）在身体底部两侧露出，着地
///   - 前腿从脖子下方竖直延伸到地面，两只前爪落在两只后脚之间
///   - 虎斑条纹画在身体毛色区域内（两侧斜纹收进轮廓内，不再画到身体外）
/// 坐标约定：以 (cx, baseY) 为蹲姿底部基线（地面），所有部件相对它定位。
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

    // ---- 布局（蹲姿：身体更窄更高、竖直，比坐姿更挺拔）----
    private float HeadW => 84f * s;             // 头宽
    private float HeadH => 76f * s;             // 头高
    private float HeadCY => baseY - 122f * s;   // 头中心 Y
    private float HeadTop => HeadCY - HeadH / 2;    // baseY - 160s
    private float HeadBottom => HeadCY + HeadH / 2; // baseY - 84s

    private float BodyTop => baseY - 88f * s;   // 身体顶部（胸/脖子下，与头下巴衔接）
    private float BodyW => 138f * s;            // 身体臀宽（比坐姿窄，更竖直）
    private float BodyH => 88f * s;             // 身体高（BodyTop → baseY）

    private float EyeY => HeadCY - HeadH * 0.04f;
    private float EyeDX => HeadW * 0.27f;
    private float EyeR => HeadW * 0.18f;

    public void Draw(CatPose pose)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        DrawTail(pose);
        DrawBody(pose);
        DrawHindPaws(pose);
        DrawFrontLegs(pose);
        DrawHead(pose);
    }

    // ---------- 尾巴：从身体右侧下方甩出，向上翘起 ----------
    private void DrawTail(CatPose pose)
    {
        float bob = pose.TailSway * 7f * s;
        using var pen = new Pen(p.Fur, 20f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };

        var pts = new PointF[]
        {
            new(cx + BodyW * 0.34f, baseY - 10f * s),            // 尾巴根（身体右下方）
            new(cx + BodyW * 0.52f, baseY - 18f * s),
            new(cx + BodyW * 0.60f, baseY - 44f * s),
            new(cx + BodyW * 0.54f, baseY - 68f * s + bob),
            new(cx + BodyW * 0.32f, baseY - 88f * s + bob),      // 尾尖上翘
        };
        using var path = new GraphicsPath();
        path.AddCurve(pts);
        g.DrawPath(pen, path);

        using var tip = new SolidBrush(p.FurLight);
        var tipPos = pts[^1];
        g.FillEllipse(tip, tipPos.X - 9f * s, tipPos.Y - 9f * s, 18f * s, 18f * s);
    }

    // ---------- 身体：蹲姿梨形（上窄下宽、更高），白肚皮从胸延伸到腹底 ----------
    private void DrawBody(CatPose pose)
    {
        float bw = BodyW, bh = BodyH;
        float bx = cx - bw / 2;
        float by = BodyTop;

        // 蹲姿身体：左右完全对称（以 cx 为轴），胸窄、臀最宽处略靠上、底部圆润收窄着地（无尖角）
        using var bodyPath = new GraphicsPath();
        bodyPath.StartFigure();
        // 顶部（脖子下方）：右胸顶 → 左胸顶
        bodyPath.AddBezier(
            cx + bw * 0.17f, by,
            cx, by - 2f * s,
            cx, by - 2f * s,
            cx - bw * 0.17f, by);
        // 左侧：胸窄（0.17）渐宽到臀最宽（0.46，略靠上），再圆润收到底部（0.38）
        bodyPath.AddBezier(
            cx - bw * 0.17f, by,
            cx - bw * 0.10f, by + bh * 0.28f,
            cx - bw * 0.46f, by + bh * 0.72f,
            cx - bw * 0.38f, by + bh);
        // 底部：左底 → 右底（下凸圆润大弧，两侧圆角无尖角）
        bodyPath.AddBezier(
            cx - bw * 0.38f, by + bh,
            cx - bw * 0.32f, by + bh + 6f * s,
            cx + bw * 0.32f, by + bh + 6f * s,
            cx + bw * 0.38f, by + bh);
        // 右侧：与左侧完全对称
        bodyPath.AddBezier(
            cx + bw * 0.38f, by + bh,
            cx + bw * 0.46f, by + bh * 0.72f,
            cx + bw * 0.10f, by + bh * 0.28f,
            cx + bw * 0.17f, by);
        bodyPath.CloseFigure();

        using var bodyBrush = new LinearGradientBrush(
            new PointF(bx, by), new PointF(bx + bw, by + bh), p.FurLight, p.Fur);
        g.FillPath(bodyBrush, bodyPath);

        // 白肚皮：从胸上部延伸到腹底，左右对称（以 cx 为轴），两侧留足毛色边
        using var bellyPath = new GraphicsPath();
        bellyPath.StartFigure();
        bellyPath.AddBezier(
            cx - bw * 0.10f, by + bh * 0.06f,      // 胸上部（下巴下方）
            cx - bw * 0.18f, by + bh * 0.50f,
            cx - bw * 0.12f, by + bh * 0.97f,
            cx, by + bh * 0.97f);
        bellyPath.AddBezier(
            cx, by + bh * 0.97f,
            cx + bw * 0.12f, by + bh * 0.97f,
            cx + bw * 0.18f, by + bh * 0.50f,
            cx + bw * 0.10f, by + bh * 0.06f);
        bellyPath.CloseFigure();
        using var bellyBrush = new SolidBrush(p.Belly);
        g.FillPath(bellyBrush, bellyPath);

        // 虎斑条纹：用身体轮廓裁剪，确保条纹 100% 落在身体内，绝不画到身体外
        if (p.Tabby is { } tb)
        {
            var savedClip = g.Save();
            g.SetClip(bodyPath);
            using var tabbyPen = new Pen(tb, 5f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            for (int i = 0; i < 3; i++)
            {
                float yy = by + bh * (0.26f + i * 0.22f);
                // 左侧条纹：从肚皮边缘斜向外（身体左内侧），完全在轮廓内
                g.DrawLine(tabbyPen, cx - bw * 0.14f, yy, cx - bw * 0.38f, yy + 6f * s);
                // 右侧条纹：对称
                g.DrawLine(tabbyPen, cx + bw * 0.14f, yy, cx + bw * 0.38f, yy + 6f * s);
            }
            g.Restore(savedClip);
        }
    }

    // ---------- 后脚：两只脚掌在身体底部两侧露出、着地 ----------
    private void DrawHindPaws(CatPose pose)
    {
        float footW = 34f * s;
        float footH = 20f * s;
        float footY = baseY - footH * 0.55f;   // 脚掌着地，略高于地面基线

        DrawFoot(cx - BodyW * 0.40f, footY, footW, footH);
        DrawFoot(cx + BodyW * 0.40f - footW, footY, footW, footH);
    }

    private void DrawFoot(float x, float y, float w, float h)
    {
        // 脚掌主体（毛色）
        using var footPath = new GraphicsPath();
        footPath.AddEllipse(x, y, w, h);
        using var footBrush = new LinearGradientBrush(new PointF(x, y), new PointF(x, y + h), p.FurLight, p.Fur);
        g.FillPath(footBrush, footPath);

        // 脚掌肉垫（前部，用爪色）
        using var pad = new SolidBrush(p.PawColor);
        g.FillEllipse(pad, x + w * 0.06f, y + h * 0.40f, w * 0.30f, h * 0.52f);
    }

    // ---------- 前腿：从脖子下方延伸、向内收、放松耷拉；打字时整条前腿在肘部弯曲抬起（爪离地+内收） ----------
    private void DrawFrontLegs(CatPose pose)
    {
        float pawW = 28f * s;
        float pawH = 18f * s;
        float pawBaseY = baseY - pawH * 0.6f;   // 前爪着地位置（略高于地面基线）

        // 肩点（脖子下方、靠近胸口，两肩略向内）
        float shoulderY = BodyTop + 5f * s;
        float shoulderDX = BodyW * 0.13f;       // 肩略窄

        // 爪中心（放松耷拉：爪比肩更靠内，收在胸口下方、两后脚之间）
        float pawDX = BodyW * 0.075f;           // 爪更靠内

        // 抬爪（打字交替抬爪）
        float leftLift = pose.LeftPaw;
        float rightLift = pose.RightPaw;

        // 伸爪（抓鼠标）
        float reachX = pose.ReachX * 30f * s * pose.Reach;
        float reachY = -pose.ReachY * 22f * s * pose.Reach;

        float leftPawX = cx - pawDX - pawW / 2;
        float rightPawX = cx + pawDX - pawW / 2;

        DrawLegAndPaw(cx - shoulderDX, shoulderY, leftPawX + reachX, pawBaseY + reachY, pawW, pawH, leftLift, dir: -1f);
        DrawLegAndPaw(cx + shoulderDX, shoulderY, rightPawX + reachX, pawBaseY + reachY, pawW, pawH, rightLift, dir: +1f);
    }

    /// <summary>
    /// 画一条前腿 + 前爪。lift（0..1）为抬爪幅度：
    ///   抬爪时爪子上移并向内收，前腿在「肘部」处弯曲外拱，模拟猫抬前爪的自然姿态。
    /// dir = -1 左腿 / +1 右腿（dir 指向身体外侧）。
    /// </summary>
    private void DrawLegAndPaw(float shoulderX, float shoulderY, float pawX, float pawBaseY, float pawW, float pawH, float lift, float dir)
    {
        // 抬爪：爪子上移 + 向内收（向 cx 方向收）
        float liftY = lift * 22f * s;
        float liftIn = lift * 6f * s;
        float pawX2 = pawX - dir * liftIn;         // dir 为 -1（左）时向内 = +x；dir 为 +1（右）时向内 = -x
        float pawY = pawBaseY - liftY;

        float pawCX = pawX2 + pawW / 2;
        float pawCY = pawY + pawH / 2;

        // 前腿曲线：放松时中部向内微凸；抬起时「肘部」向外拱出（弯曲感）
        float midY = shoulderY + (pawCY - shoulderY) * 0.5f;
        float elbow = dir * (4f + lift * 9f) * s;   // 肘部外拱幅度随抬爪增大
        using var legPen = new Pen(p.Fur, 15f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var legPath = new GraphicsPath();
        legPath.AddBezier(
            shoulderX, shoulderY,
            shoulderX + elbow, midY - 7f * s,
            pawCX + elbow, midY + 7f * s,
            pawCX, pawCY);
        g.DrawPath(legPen, legPath);

        // 前爪主体（毛色）
        using var pawPath = new GraphicsPath();
        pawPath.AddEllipse(pawX2, pawY, pawW, pawH);
        using var pawBrush = new LinearGradientBrush(new PointF(pawX2, pawY), new PointF(pawX2, pawY + pawH), p.FurLight, p.Fur);
        g.FillPath(pawBrush, pawPath);

        // 脚趾（爪色）
        using var toe = new SolidBrush(p.PawColor);
        g.FillEllipse(toe, pawX2 + pawW * 0.04f, pawY + pawH * 0.34f, pawW * 0.24f, pawH * 0.50f);
        g.FillEllipse(toe, pawX2 + pawW * 0.38f, pawY + pawH * 0.42f, pawW * 0.22f, pawH * 0.48f);
        g.FillEllipse(toe, pawX2 + pawW * 0.70f, pawY + pawH * 0.34f, pawW * 0.24f, pawH * 0.50f);
    }

    // ---------- 头 ----------
    private void DrawHead(CatPose pose)
    {
        float hw = HeadW, hh = HeadH;
        float hx = cx - hw / 2, hy = HeadTop;

        var saved = g.Save();
        float ang = pose.HeadAngle * 0.45f;
        g.TranslateTransform(cx, HeadCY + hh * 0.5f);
        g.RotateTransform(ang * 180f / (float)Math.PI);
        g.TranslateTransform(-cx, -(HeadCY + hh * 0.5f));

        DrawEar(cx - hw * 0.34f, HeadTop + hh * 0.18f, 1.0f);
        DrawEar(cx + hw * 0.34f, HeadTop + hh * 0.18f, -1.0f);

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

        float mzW = hw * 0.56f;
        float mzH = hh * 0.34f;
        float mzX = cx - mzW / 2;
        float mzY = HeadCY + hh * 0.16f;
        using var muzzlePath = new GraphicsPath();
        muzzlePath.AddEllipse(mzX, mzY, mzW, mzH);
        using var muzzleBrush = new SolidBrush(p.Belly);
        g.FillPath(muzzleBrush, muzzlePath);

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
        float ew = 30f * s;
        float eh = 38f * s;

        float tipY = baseY - eh * 0.82f;
        float baseOutX = tipX + dir * ew * 0.5f;
        float baseInX = tipX - dir * ew * 0.5f;

        using var earPath = new GraphicsPath();
        earPath.StartFigure();
        earPath.AddBezier(
            baseInX, baseY,
            tipX - dir * ew * 0.30f, baseY - eh * 0.26f,
            tipX - dir * ew * 0.10f, tipY + eh * 0.10f,
            tipX - dir * ew * 0.02f, tipY);
        earPath.AddBezier(
            tipX - dir * ew * 0.02f, tipY,
            tipX, tipY,
            tipX, tipY,
            tipX + dir * ew * 0.04f, tipY);
        earPath.AddBezier(
            tipX + dir * ew * 0.04f, tipY,
            tipX + dir * ew * 0.14f, tipY + eh * 0.12f,
            tipX + dir * ew * 0.40f, baseY - eh * 0.26f,
            baseOutX, baseY);
        earPath.CloseFigure();

        using var earBrush = new LinearGradientBrush(
            new PointF(tipX - dir * ew * 0.5f, baseY), new PointF(tipX + dir * ew * 0.5f, baseY), p.EarOuter, p.FurLight);
        g.FillPath(earBrush, earPath);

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

        using var mouthPen = new Pen(Color.FromArgb(150, 110, 100), 2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(mouthPen, cx - 9.5f * s, noseY + 3f * s, 9.5f * s, 9.5f * s, 0, 180);
        g.DrawArc(mouthPen, cx, noseY + 3f * s, 9.5f * s, 9.5f * s, 0, 180);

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
