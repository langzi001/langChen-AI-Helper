using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using AIHelper.Common;
using AIHelper.Services;

namespace AIHelper.Pet;

/// <summary>
/// per-pixel alpha 分层窗口基类：用 UpdateLayeredWindow 实现真 alpha 透明，
/// 边缘不再与品红透明键混合，从根上消除紫色边。
/// 子类 override Render()，内部调用 RenderFrame(draw => { ... })。
/// </summary>
public class AlphaForm : Form
{
    private Bitmap? _canvas;
    private Graphics? _g;

    /// <summary>整体透明度 0~1（对应分层窗口的 SourceConstantAlpha）。</summary>
    public double AlphaOpacity { get; set; } = 1.0;

    public AlphaForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        Shown += (s, e) => Render();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x00080000; // WS_EX_LAYERED（per-pixel alpha 透明）
            cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW（不进任务栏 & 不进 Alt+Tab）
            cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE（不抢焦点：桌宠/气泡 Show 时不激活自身，避免抢走其它窗口输入框焦点）
            return cp;
        }
    }

    /// <summary>永不激活自身：Show() 时保持当前窗口焦点不变，防止桌宠/按键气泡抢走输入框焦点。</summary>
    protected override bool ShowWithoutActivation => true;

    /// <summary>渲染一帧。子类必须 override。</summary>
    public virtual void Render() { }

    /// <summary>清空画布 → draw 回调绘制 → 提交分层窗口。</summary>
    protected void RenderFrame(Action<Graphics> draw)
    {
        EnsureCanvas();
        var g = _g!;
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        draw(g);
        SubmitCanvas();
    }

    /// <summary>仅重新提交当前画布（用于拖动/移动位置，不重绘内容）。</summary>
    public void Submit()
    {
        if (_canvas == null) return;
        SubmitCanvas();
    }

    private void EnsureCanvas()
    {
        if (_canvas == null || _canvas.Width != Width || _canvas.Height != Height)
        {
            _canvas?.Dispose();
            _g?.Dispose();
            _canvas = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
            _g = Graphics.FromImage(_canvas);
        }
    }

    private void SubmitCanvas()
    {
        if (!IsHandleCreated || _canvas == null) return;
        var screenDc = GetDC(IntPtr.Zero);
        var memDc = CreateCompatibleDC(screenDc);
        var hBmp = _canvas.GetHbitmap(Color.FromArgb(0));
        var hOld = SelectObject(memDc, hBmp);
        try
        {
            var size = new Size(_canvas.Width, _canvas.Height);
            var ptSrc = new Point(0, 0);
            var ptDst = new Point(Left, Top);
            var blend = new BLENDFUNCTION
            {
                BlendOp = 0,        // AC_SRC_OVER
                BlendFlags = 0,
                SourceConstantAlpha = (byte)(AlphaOpacity * 255),
                AlphaFormat = 1     // AC_SRC_ALPHA
            };
            UpdateLayeredWindow(Handle, screenDc, ref ptDst, ref size, memDc, ref ptSrc, 0, ref blend, 2); // ULW_ALPHA
        }
        finally
        {
            SelectObject(memDc, hOld);
            DeleteObject(hBmp);
            DeleteDC(memDc);
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _g?.Dispose();
            _canvas?.Dispose();
        }
        base.Dispose(disposing);
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct BLENDFUNCTION
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref Point pptDst, ref Size psize, IntPtr hdcSrc, ref Point pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hdc);
}

/// <summary>桌宠窗体：透明异形 + PNG 素材 + 拖动 + 换宠对峙动画 + 键鼠同步。</summary>
public class PetForm : AlphaForm
{
    private readonly string type;
    private readonly string scene;
    private readonly int petSize;   // 宠物大小百分比（30/60/100）
    private PetExpression expression = PetExpression.Normal;

    // 拖动
    private Point pressPos;
    private Point startPos;
    private bool dragging;

    // 键鼠同步
    private readonly System.Windows.Forms.Timer animTimer = new() { Interval = 30 };
    private readonly Random rng = new();
    private string? bubbleText;          // 当前按键气泡文字（直接画进本窗体画布，不再用独立窗体，避免抢焦点）
    private long bubbleShowTick;         // 气泡出现时刻
    private float bubbleX, bubbleY;      // 气泡在画布内的位置（相对坐标）
    private readonly CatPalette palette;
    private readonly CatPose pose = new();
    private int pawPhase;          // 敲键盘左右爪交替
    private Point mousePt;         // 全局鼠标位置（用于握鼠标/看鼠标）
    private bool mouseDown;        // 是否按住鼠标
    private long lastKeyTick;      // 最近一次按键时刻（用于气泡淡出 + 爪回弹）
    private long lastBlinkTick;    // 最近一次眨眼时刻
    private float idlePawLift;     // 待机时的呼吸起伏
    private long startTick;        // 启动时刻（用于尾巴/呼吸动画相位）
    private long lastMouseMoveTick;// 鼠标移动节流（避免每像素重绘）

    // 键盘场景（scene == "keyboard"）：键帽下压幅度 + 按住的键
    private readonly Dictionary<int, float> keyTravel = new();
    private readonly HashSet<int> keyHeld = new();

    public string PetType => type;

    public PetForm(string type, string scene, int size = 100)
    {
        this.type = type;
        this.scene = scene;
        this.petSize = Math.Clamp(size, 30, 100);
        this.palette = CatPalette.For(type);

        // 防频闪：分层窗口逐帧提交，无需普通窗体的双缓冲/透明键
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;

        int w = scene == "keyboard" ? 220 : 200;
        int h = scene == "keyboard" ? 250 : 200;
        Size = new Size(w, h);
        // 初始点：优先位置记忆（仍在某块物理屏可见），否则目标屏（左邻副屏优先）右下角
        var petCfg = ConfigService.LoadPetConfig();
        if (petCfg != null && petCfg.posX != int.MinValue &&
            ScreenHelper.IsVisiblePosition(new Point(petCfg.posX, petCfg.posY), w, h))
        {
            Location = new Point(petCfg.posX, petCfg.posY);
        }
        else
        {
            Location = ScreenHelper.GetSpawnPoint(w, h, 40, 20);
        }

        startTick = Environment.TickCount64;
        lastBlinkTick = Environment.TickCount64;

        // 鼠标事件（绑定到窗体）
        MouseDown += (s, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                dragging = false;
                pressPos = Cursor.Position;
                startPos = new Point(Left, Top);
            }
        };
        MouseMove += (s, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                var cur = Cursor.Position;
                int dx = Math.Abs(cur.X - pressPos.X), dy = Math.Abs(cur.Y - pressPos.Y);
                if (dx > 3 || dy > 3)
                {
                    if (!dragging)
                    {
                        dragging = true;
                        // 拖动期间暂停动画重绘，避免「位置更新 + 每帧重绘」叠加导致分层窗口频闪
                        animTimer.Stop();
                    }
                }
                if (dragging)
                {
                    Location = new Point(startPos.X + (cur.X - pressPos.X), startPos.Y + (cur.Y - pressPos.Y));
                    Submit();   // 分层窗口移动后需重新提交位置
                }
            }
        };
        MouseUp += (s, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                // 已去掉「单击关闭」：单击不做任何动作，关闭走托盘菜单 / 桌宠页。
                // 拖动结束，恢复动画 + 位置记忆
                if (dragging && !animTimer.Enabled) animTimer.Start();
                if (dragging) SavePosition();
                dragging = false;
            }
        };

        animTimer.Tick += OnAnimTick;
        animTimer.Start();

        // 订阅全局键鼠事件
        KeyMouseHook.KeyDown += OnKeyDown;
        KeyMouseHook.MouseMove += OnGlobalMouseMove;
        KeyMouseHook.MouseClick += OnGlobalMouseClick;

        // 键盘场景：改用后台线程的 KeyMouseHook 事件（KeyDownVk/KeyUpVk）驱动键帽下压/弹回，
        // 绝不在 UI 主线程挂 KeyboardHook，避免低级键盘钩子回调阻塞 UI 消息循环、拖垮输入框按键处理。
        if (scene == "keyboard")
        {
            KeyMouseHook.KeyDownVk += OnKeyboardKeyDown;
            KeyMouseHook.KeyUpVk += OnKeyboardKeyUp;
        }

        // 显示器变化（副屏拔出/分辨率改变）导致窗口越界时，自动搬回目标屏初始点
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    private void OnKeyboardKeyDown(uint vk)
    {
        if (!KeyboardRenderer.HasKey((int)vk)) return;
        keyHeld.Add((int)vk);
        keyTravel[(int)vk] = 1f;
        // 不在此同步 Render()，交给 30ms 动画定时器统一重绘，避免按键回调阻塞 UI 线程
    }

    private void OnKeyboardKeyUp(uint vk)
    {
        keyHeld.Remove((int)vk);
        // 不在此同步 Render()，交给 30ms 动画定时器统一重绘
    }

    public void SetExpression(PetExpression expr)
    {
        expression = expr;
        Render();
    }

    private void OnKeyDown(string key)
    {
        lastKeyTick = Environment.TickCount64;
        pawPhase = (pawPhase + 1) % 2;
        // 交替抬爪：当前爪抬升 1，另一只回 0
        if (pawPhase == 0) { pose.RightPaw = 1.0f; pose.LeftPaw = 0f; }
        else { pose.LeftPaw = 1.0f; pose.RightPaw = 0f; }
        ShowKeyBubble(key);
        // 不在此同步 Render()，交给 30ms 动画定时器统一重绘，避免每次按键阻塞 UI 线程
    }

    private void OnGlobalMouseMove(int x, int y)
    {
        mousePt = new Point(x, y);
        // 视角跟随：根据鼠标相对猫的位置，驱动头转向 + 瞳孔偏移
        var screenCenterX = Left + Width / 2;
        var screenCenterY = Top + Height / 2;
        var petScreen = Screen.FromControl(this).WorkingArea;   // 按宠物所在屏归一化（副屏上眼神方向才正确）
        float dx = (x - screenCenterX) / (float)petScreen.Width;
        float dy = (y - screenCenterY) / (float)petScreen.Height;
        pose.HeadAngle = Math.Clamp(dx, -1f, 1f);
        pose.EyeX = Math.Clamp(dx * 1.6f, -1f, 1f);
        pose.EyeY = Math.Clamp(dy * 1.6f, -1f, 1f);

        // 抓鼠标：当鼠标靠近猫时，伸出爪子去"追"它
        float px = x - screenCenterX;
        float py = y - screenCenterY;
        float dist = (float)Math.Sqrt(px * px + py * py);
        float catReach = 160f;   // 鼠标进入 160px 内就伸爪
        if (dist < catReach)
        {
            pose.Reach = 1f - dist / catReach;
            pose.ReachX = Math.Clamp(px / catReach, -1f, 1f);
            pose.ReachY = Math.Clamp(py / catReach, -1f, 1f);
        }
        else
        {
            pose.Reach = 0f;
        }

        // 节流：鼠标移动只更新参数，不立即重绘；重绘交给 30ms 定时器统一驱动（否则鼠标每移动 1px 就重绘，导致频闪）
        lastMouseMoveTick = Environment.TickCount64;
    }

    private void OnGlobalMouseClick(bool down)
    {
        mouseDown = down;
        // 抓握：按住鼠标时，爪子"收紧"（抬升并保持），松开回弹
        if (down)
        {
            pose.Reach = 1f;
            pose.LeftPaw = 1f;
            pose.RightPaw = 1f;
        }
        Render();
    }

    private void OnAnimTick(object? sender, EventArgs e)
    {
        var now = Environment.TickCount64;
        var elapsed = (now - startTick) / 1000f;

        // 尾巴自然摆动（正弦）
        pose.TailSway = (float)Math.Sin(elapsed * 2.2f);

        // 待机呼吸：身体轻微起伏 → 用爪的微小抬升表现
        idlePawLift = (float)(0.5 + 0.5 * Math.Sin(elapsed * 1.8f)) * 0.12f;

        // 敲键盘爪回弹（按键后 120ms 内回落）
        if (now - lastKeyTick > 120 && pose.LeftPaw > 0.02f && pawPhase != 0)
            pose.LeftPaw = Math.Max(0, pose.LeftPaw - 0.12f);
        if (now - lastKeyTick > 120 && pose.RightPaw > 0.02f && pawPhase != 1)
            pose.RightPaw = Math.Max(0, pose.RightPaw - 0.12f);

        // 抓鼠标回弹：松开鼠标后，伸爪幅度平滑归零
        if (!mouseDown && pose.Reach > 0.01f)
            pose.Reach = Math.Max(0, pose.Reach - 0.08f);
        if (!mouseDown && pose.ReachX != 0)
            pose.ReachX *= 0.92f;
        if (!mouseDown && pose.ReachY != 0)
            pose.ReachY *= 0.92f;

        // 待机时爪尖轻微搭着，跟随呼吸
        if (pose.LeftPaw < 0.02f && pose.LeftPaw >= 0) pose.LeftPaw = idlePawLift;
        if (pose.RightPaw < 0.02f && pose.RightPaw >= 0) pose.RightPaw = idlePawLift;

        // 键帽回弹：未按住的键逐帧衰减，衰减到阈值后移除
        if (keyTravel.Count > 0)
        {
            var keys = keyTravel.Keys.ToArray();
            foreach (var vk in keys)
            {
                if (keyHeld.Contains(vk)) continue;
                float v = keyTravel[vk] * 0.62f;
                if (v < 0.03f) keyTravel.Remove(vk);
                else keyTravel[vk] = v;
            }
        }

        // 眨眼：随机 2-5 秒一次
        if (now - lastBlinkTick > 2200 + (startTick % 3000))
        {
            lastBlinkTick = now;
            pose.Blink = 1.0f;
        }
        else if (pose.Blink > 0)
        {
            pose.Blink = Math.Max(0, pose.Blink - 0.20f);
        }

        // 气泡淡出：出现后约 900ms 完全消失（直接画进画布，无独立窗体）
        if (bubbleText != null)
        {
            long dt = now - bubbleShowTick;
            if (dt >= 900)
            {
                bubbleText = null;
            }
        }

        Render();
    }

    private void ShowKeyBubble(string key)
    {
        // 猫爪上方一块区域的随机位置（猫蹲坐底部，爪尖约在窗体下沿上方 30px，气泡浮在爪上方）
        // 比例与猫联动：猫 scale = (Width/200)*(petSize/100)，气泡尺寸/位置乘同一 scale
        float scale = (Width / 200f) * (petSize / 100f);
        float baseY = Height - 14f;
        float pawTop = baseY - 40f * scale;                    // 爪上方起点
        bubbleX = rng.Next((int)(Width * 0.18f), (int)(Width * 0.82f));
        bubbleY = rng.Next((int)(pawTop - 85f * scale), (int)(pawTop - 15f * scale));
        bubbleText = key;
        bubbleShowTick = Environment.TickCount64;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            KeyMouseHook.KeyDown -= OnKeyDown;
            KeyMouseHook.MouseMove -= OnGlobalMouseMove;
            KeyMouseHook.MouseClick -= OnGlobalMouseClick;
            KeyMouseHook.KeyDownVk -= OnKeyboardKeyDown;
            KeyMouseHook.KeyUpVk -= OnKeyboardKeyUp;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            animTimer.Stop();
            animTimer.Dispose();
            bubbleText = null;
        }
        base.Dispose(disposing);
    }

    // 用 alpha 分层画布渲染一帧（真透明，无品红混合）
    public override void Render()
    {
        if (Width <= 0 || Height <= 0) return;
        RenderFrame(g =>
        {
            // 优先 PNG 素材（用户放入 config\pet_img 时使用）
            var imgPath = PetRenderer.GetImagePath(type, expression);
            if (imgPath != null)
            {
                try
                {
                    using var img = Image.FromFile(imgPath);
                    g.DrawImage(img, new Rectangle(0, 0, Width, Height));
                    return;
                }
                catch { }
            }

            // 键盘场景：先画键盘，猫踩在键盘上沿上方（露出脚掌），叠加键帽下压
            if (scene == "keyboard")
            {
                RenderKeyboardScene(g);
                DrawKeyBubble(g);
                return;
            }

            // 矢量绘制（默认，肢体级动画）。scale 叠加宠物大小百分比（30/60/100%）
            float baseScale = Width / 200f;
            float scale = baseScale * (petSize / 100f);
            var renderer = new CatRenderer(g, palette, centerX: Width / 2f, baseY: Height - 14f, scale: scale);
            renderer.Draw(pose);

            // 按键气泡直接画进本窗体画布（不再用独立窗体，避免抢焦点）
            DrawKeyBubble(g);
        });
    }

    /// <summary>把按键气泡画进当前画布（含淡入淡出 + 上浮），彻底避免独立窗体抢焦点。</summary>
    private void DrawKeyBubble(Graphics g)
    {
        if (bubbleText == null) return;

        float scale = (Width / 200f) * (petSize / 100f);
        long dt = Environment.TickCount64 - bubbleShowTick;
        float life = dt / 900f;
        if (life >= 1f) { bubbleText = null; return; }

        float alpha = life < 0.15f ? life / 0.15f : 1f - (life - 0.15f) / 0.85f;
        if (alpha <= 0.01f) return;
        float rise = life < 0.15f ? 0f : (life - 0.15f) / 0.85f * 22f * scale;
        PaintKeyBubble(g, bubbleText, bubbleX, bubbleY - rise, scale, alpha, Width, Height);
    }

    /// <summary>立体键帽气泡：实心底 + 描边字，分层窗体上字母不发糊。</summary>
    internal static void PaintKeyBubble(Graphics g, string text, float cx, float cy, float scale, float alpha, float canvasW, float canvasH)
    {
        if (string.IsNullOrEmpty(text) || alpha <= 0.01f) return;
        scale = Math.Max(0.55f, scale);
        bool shortKey = text.Length <= 2;
        float fontPx = shortKey ? Math.Clamp(14f * scale, 12f, 20f) : Math.Clamp(11f * scale, 10f, 15f);

        using var font = new Font("微软雅黑", fontPx, FontStyle.Bold, GraphicsUnit.Pixel);
        using var sf = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces,
        };
        var sz = g.MeasureString(text, font, PointF.Empty, sf);
        float padX = shortKey ? 8f * scale : 7.5f * scale;
        float padY = 5f * scale;
        float w = Math.Max(shortKey ? 26f * scale : 40f * scale, sz.Width + padX * 2f);
        float h = Math.Max(22f * scale, sz.Height + padY * 2f);
        float radius = Math.Min(h * 0.30f, 7f * scale);
        float depth = Math.Max(2f, 2.6f * scale);
        float tailH = 6f * scale;
        float tailW = 8f * scale;

        float x = cx - w / 2f;
        float y = cy - h / 2f;
        if (canvasW > 8) x = Math.Clamp(x, 3f, Math.Max(3f, canvasW - w - 3f));
        if (canvasH > 8) y = Math.Clamp(y, 3f, Math.Max(3f, canvasH - h - tailH - depth - 3f));

        int a = (int)Math.Clamp(alpha * 255f, 0, 255f);
        var top = new RectangleF(x, y, w, h);
        var side = new RectangleF(x, y + depth, w, h);

        var oldSmooth = g.SmoothingMode;
        var oldHint = g.TextRenderingHint;
        var oldPixel = g.PixelOffsetMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using (var sh = RoundedRect(new RectangleF(x + 1.2f * scale, y + depth + 2.4f * scale, w, h + tailH * 0.35f), radius))
        using (var sb = new SolidBrush(Color.FromArgb((int)(72 * alpha), 8, 10, 16)))
            g.FillPath(sb, sh);

        using (var sidePath = RoundedRect(side, radius))
        using (var sideBrush = new SolidBrush(Color.FromArgb(a, 148, 163, 184)))
            g.FillPath(sideBrush, sidePath);

        float tx = x + w / 2f;
        float ty = side.Bottom - 1f;
        var tail = new[]
        {
            new PointF(tx - tailW / 2f, ty - 0.5f * scale),
            new PointF(tx + tailW / 2f, ty - 0.5f * scale),
            new PointF(tx, ty + tailH),
        };
        using (var tbrush = new SolidBrush(Color.FromArgb(a, 148, 163, 184)))
            g.FillPolygon(tbrush, tail);

        using var face = RoundedRect(top, radius);
        using (var fill = new LinearGradientBrush(
            new PointF(top.X, top.Y),
            new PointF(top.X, top.Bottom),
            Color.FromArgb(a, 255, 255, 255),
            Color.FromArgb(a, 226, 232, 240)))
            g.FillPath(fill, face);

        using (var shine = new GraphicsPath())
        {
            shine.AddEllipse(top.X + w * 0.08f, top.Y - h * 0.35f, w * 0.84f, h * 0.7f);
            var oldClip = g.Clip;
            using (var clip = new Region(face))
            {
                g.SetClip(clip, CombineMode.Intersect);
                using var pg = new PathGradientBrush(shine)
                {
                    CenterPoint = new PointF(top.X + w * 0.38f, top.Y + h * 0.12f),
                    CenterColor = Color.FromArgb((int)(90 * alpha), 255, 255, 255),
                };
                pg.SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) };
                g.FillPath(pg, shine);
            }
            g.Clip = oldClip;
        }

        using (var edge = new Pen(Color.FromArgb(a, 71, 85, 105), Math.Max(1f, 1.15f * scale)))
            g.DrawPath(edge, face);
        using (var rim = new Pen(Color.FromArgb((int)(140 * alpha), 255, 255, 255), 1f))
        {
            var inset = top;
            inset.Inflate(-1.2f * scale, -1.2f * scale);
            using var ip = RoundedRect(inset, Math.Max(2f, radius - 1.2f * scale));
            g.DrawPath(rim, ip);
        }

        var textRect = new RectangleF(top.X, top.Y - 0.5f * scale, top.Width, top.Height);
        float em = font.SizeInPoints * g.DpiY / 72f;
        using (var gp = new GraphicsPath())
        {
            gp.AddString(text, font.FontFamily, (int)font.Style, em, textRect, sf);
            using (var halo = new Pen(Color.FromArgb((int)(220 * alpha), 255, 255, 255), Math.Max(1.6f, 1.9f * scale)))
            {
                halo.LineJoin = LineJoin.Round;
                g.DrawPath(halo, gp);
            }
            using var ink = new SolidBrush(Color.FromArgb(a, 15, 23, 42));
            g.FillPath(ink, gp);
        }

        g.SmoothingMode = oldSmooth;
        g.TextRenderingHint = oldHint;
        g.PixelOffsetMode = oldPixel;
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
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

    /// <summary>键盘场景渲染：键盘用 BindToCat 绑到猫 scale，猫脚落在键盘上沿上方。</summary>
    private void RenderKeyboardScene(Graphics g)
    {
        // 猫 scale 固定为宠物大小百分比（100% → 1.0），与普通 200 宽窗口口径一致，不因窗口加宽而放大猫
        float scale = petSize / 100f;

        // BindToCat：键盘宽 = 猫臀宽 × WidthToCatBody，猫基线 = 画布底 - 键盘高 - 空隙
        var slot = KeyboardRenderer.BindToCat(scale, Width, Height, Width / 2f);

        var kb = new KeyboardRenderer(g, slot.KbX, slot.KbY, slot.KbW, slot.KbH);
        kb.Draw();
        kb.DrawKeyTravel(keyTravel);

        var cat = new CatRenderer(g, palette, centerX: Width / 2f, baseY: slot.CatBaseY, scale: slot.CatScale);
        cat.Draw(pose);
    }

    /// <summary>把当前位置写入桌宠配置（拖动结束 / 断屏搬回后调用，实现位置记忆）。</summary>
    private void SavePosition()
    {
        try
        {
            var cfg = ConfigService.LoadPetConfig() ?? new PetConfig { type = type, scene = scene, size = petSize };
            cfg.posX = Left;
            cfg.posY = Top;
            ConfigService.SavePetConfig(cfg);
        }
        catch { /* 记忆失败不影响主流程 */ }
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        // SystemEvents 回调在非 UI 线程，需 marshal 回 UI 线程再操作窗体
        if (!IsHandleCreated || IsDisposed) return;
        try
        {
            BeginInvoke(new Action(() =>
            {
                if (IsDisposed) return;
                if (!ScreenHelper.IsVisiblePosition(Location, Width, Height))
                {
                    Location = ScreenHelper.GetSpawnPoint(Width, Height, 40, 20);
                    Submit();
                    SavePosition();
                }
            }));
        }
        catch { /* 窗体已销毁时忽略 */ }
    }
}

/// <summary>换宠对峙动画：猫B 生气哈气 → 猫A 受惊退场 → 猫B 上位。</summary>
public class PetSwapAnimation
{
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 20 };
    private readonly PetForm oldForm;
    private readonly PetForm newForm;
    private readonly Point target;
    private int phase = 0;
    private int tick = 0;

    public PetSwapAnimation(PetForm oldForm, PetForm newForm)
    {
        this.oldForm = oldForm;
        this.newForm = newForm;
        target = new Point(oldForm.Left, oldForm.Top);

        var screen = Screen.FromControl(oldForm).WorkingArea;   // 从宠物所在屏左缘入场（副屏上不再横穿主屏）
        newForm.Location = new Point(screen.Left - newForm.Width, oldForm.Top); // 从左侧入场（对齐 Clack-Clack）
        newForm.SetExpression(PetExpression.Angry);

        timer.Tick += OnTick;
    }

    public void Start()
    {
        newForm.Show();
        timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        tick++;
        var t = tick;

        if (phase == 0)
        {
            // 阶段0：猫B 从左侧滑入
            int frames = 14;
            float ratio = Math.Min(1f, t / (float)frames);
            float ease = 1 - (1 - ratio) * (1 - ratio);
            var screen = Screen.FromControl(oldForm).WorkingArea;
            int fromX = screen.Left - newForm.Width;
            int toX = target.X - 60;
            int x = (int)(fromX + (toX - fromX) * ease);
            newForm.Location = new Point(x, target.Y);
            if (t >= frames) { phase = 1; tick = 0; }
        }
        else if (phase == 1)
        {
            // 阶段1：猫B 哈气，猫A 受惊（对峙约 3 秒）
            if (t == 1) oldForm.SetExpression(PetExpression.Scared);
            if (t >= 150) { phase = 2; tick = 0; }
        }
        else if (phase == 2)
        {
            // 阶段2：猫A 退场（向右）
            int frames = 16;
            float ratio = Math.Min(1f, t / (float)frames);
            oldForm.Location = new Point(target.X + (int)(80 * ratio), target.Y + (int)(20 * ratio));
            oldForm.AlphaOpacity = 1.0 - ratio;
            oldForm.Submit();
            if (t >= frames)
            {
                oldForm.Close();
                phase = 3;
                tick = 0;
            }
        }
        else if (phase == 3)
        {
            // 阶段3：猫B 上位
            int frames = 12;
            float ratio = Math.Min(1f, t / (float)frames);
            float ease = 1 - (1 - ratio) * (1 - ratio);
            int fromX = target.X - 60;
            int toX = target.X;
            int x = (int)(fromX + (toX - fromX) * ease);
            newForm.Location = new Point(x, target.Y);
            if (t >= frames)
            {
                timer.Stop();
                timer.Dispose();
                newForm.SetExpression(PetExpression.Normal);
            }
        }
    }
}

/// <summary>桌宠管理器：单例，负责召唤/换宠/关闭 + 钩子启停。</summary>
public static class PetManager
{
    public static PetForm? Current { get; private set; }

    public static void Summon(string type, string scene, int size = 100)
    {
        // 确保钩子已启动
        if (!KeyMouseHook.IsRunning)
            KeyMouseHook.Start();

        if (Current != null && !Current.IsDisposed && Current.PetType != type)
        {
            // 换宠
            var old = Current;
            var nw = new PetForm(type, scene, size);
            var anim = new PetSwapAnimation(old, nw);
            Current = nw;
            anim.Start();
            return;
        }

        // 直接召唤
        if (Current != null && !Current.IsDisposed) Current.Close();
        var pet = new PetForm(type, scene, size);
        Current = pet;
        pet.Show();
    }

    public static void Stop()
    {
        try { Current?.Close(); } catch { }
        Current = null;
        // 桌宠关闭后释放钩子
        KeyMouseHook.Stop();
        KeyboardHook.Stop();
    }
}
