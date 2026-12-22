using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using AIHelper.Common;

namespace AIHelper.Pet;

/// <summary>
/// 键盘渲染器：用 keyboard-a-view.html 的成品图（keyboard-a-view.png）缩放绘制，不重画键盘。
/// 真实按键按下时，对应键帽下压再弹回（DrawKeyTravel）。
/// 猫与键盘的比例通过 BindToCat / Layout 绑定：键盘宽度 = 猫臀宽(138×scale) × WidthToCatBody。
/// </summary>
public sealed class KeyboardRenderer
{
    private static readonly object Gate = new();
    private static Bitmap? _sprite;
    private static readonly Dictionary<int, RectangleF> KeyNorm = BuildKeyMap();

    private readonly Graphics g;
    private readonly float x, y, w, h;

    public KeyboardRenderer(Graphics g, float x, float y, float width, float height)
    {
        this.g = g;
        this.x = x;
        this.y = y;
        this.w = width;
        this.h = height;
    }

    public struct Slot
    {
        public float CatScale, CatBaseY, KbX, KbY, KbW, KbH;
    }

    /// <summary>键盘宽度 = 猫身臀宽(138×scale) × 该倍数。只改这里，猫放大键盘跟着放大。</summary>
    public const float WidthToCatBody = 1.32f;

    /// <summary>猫脚到键盘上沿的空隙，随猫 scale 同步。</summary>
    public const float FootGapToCatScale = 8f;

    /// <summary>
    /// 把键盘绑到猫的 scale：键盘宽高、脚底空隙都由 catScale 算出。
    /// 后续把猫调大，把同一个 catScale 传进来即可。
    /// </summary>
    public static Slot BindToCat(float catScale, float canvasW, float canvasH, float centerX)
    {
        catScale = Math.Max(0.01f, catScale);
        float kbW = 138f * catScale * WidthToCatBody;
        float kbH = HeightForWidth(kbW);
        float gap = FootGapToCatScale * catScale;
        float pad = 10f;
        float catBaseY = canvasH - pad - kbH - gap;
        return new Slot
        {
            CatScale = catScale,
            CatBaseY = catBaseY,
            KbX = centerX - kbW / 2f,
            KbY = catBaseY + gap,
            KbW = kbW,
            KbH = kbH,
        };
    }

    /// <summary>按画布自动定猫的 scale，再绑定键盘。</summary>
    public static Slot Layout(float canvasW, float canvasH, float sizeMul = 1f)
    {
        float mul = Math.Clamp(sizeMul, 0.3f, 1.2f);
        float catScale = Math.Min(canvasW / 200f, canvasH / 280f) * mul;
        return BindToCat(catScale, canvasW, canvasH, canvasW / 2f);
    }

    public static float HeightForWidth(float width)
    {
        var sp = Sprite;
        if (sp == null || sp.Width <= 0) return width * 0.201f;
        return width * sp.Height / sp.Width;
    }

    public void Draw()
    {
        var sp = Sprite;
        if (sp == null) return;
        var oldInterp = g.InterpolationMode;
        var oldPixel = g.PixelOffsetMode;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(sp, new RectangleF(x, y, w, h));
        g.InterpolationMode = oldInterp;
        g.PixelOffsetMode = oldPixel;
    }

    /// <summary>travel 1=按下 0=弹回。把贴图上对应键帽下移并略压暗。</summary>
    public void DrawKeyTravel(IReadOnlyDictionary<int, float> travel)
    {
        var sp = Sprite;
        if (sp == null || travel == null || travel.Count == 0) return;
        var oldInterp = g.InterpolationMode;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        foreach (var kv in travel)
        {
            if (kv.Value <= 0.02f) continue;
            if (!KeyNorm.TryGetValue(kv.Key, out var n)) continue;
            float t = kv.Value;
            var src = new RectangleF(n.X * sp.Width, n.Y * sp.Height, n.Width * sp.Width, n.Height * sp.Height);
            float dx = x + n.X * w;
            float dy = y + n.Y * h + 3.4f * t * Math.Max(1f, h / 70f);
            float dw = n.Width * w;
            float dh = n.Height * h;
            float dim = 1f - 0.32f * t;
            var cm = new ColorMatrix
            {
                Matrix00 = dim,
                Matrix11 = dim,
                Matrix22 = dim,
                Matrix33 = 1f,
            };
            using var ia = new ImageAttributes();
            ia.SetColorMatrix(cm);
            g.DrawImage(sp,
                new PointF[] { new(dx, dy), new(dx + dw, dy), new(dx, dy + dh) },
                src, GraphicsUnit.Pixel, ia);
        }
        g.InterpolationMode = oldInterp;
    }

    public static bool HasKey(int vk) => KeyNorm.ContainsKey(vk);

    private static Bitmap? Sprite
    {
        get
        {
            if (_sprite != null) return _sprite;
            lock (Gate)
            {
                if (_sprite != null) return _sprite;
                // 优先读 exe 内嵌资源（单文件发布自带贴图，无需同级 Assets 目录）
                try
                {
                    using var rs = typeof(KeyboardRenderer).Assembly
                        .GetManifestResourceStream("AIHelper.Assets.keyboard-a-view.png");
                    if (rs != null)
                    {
                        using var embedded = new Bitmap(rs);
                        _sprite = new Bitmap(embedded);   // 复制一份，脱离资源流生命周期
                        return _sprite;
                    }
                }
                catch { /* 内嵌读取失败则回退磁盘 */ }
                // 回退：磁盘路径（开发期 / 用户自定义替换贴图）
                var path = FindSpritePath();
                if (path == null) return null;
                using var tmp = new Bitmap(path);
                _sprite = new Bitmap(tmp);
                return _sprite;
            }
        }
    }

    private static string? FindSpritePath()
    {
        var names = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Assets", "keyboard-a-view.png"),
            Path.Combine(Directory.GetCurrentDirectory(), "src", "AIHelper", "Assets", "keyboard-a-view.png"),
            Path.Combine(Directory.GetCurrentDirectory(), "Assets", "keyboard-a-view.png"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "keyboard-a-view.png"),
            @"C:\Users\Administrator\keyboard-a-view.png",
            Path.Combine(AppPaths.BaseDir, "Assets", "keyboard-a-view.png"),
        };
        foreach (var p in names)
        {
            try { if (File.Exists(p)) return p; } catch { }
        }
        try
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 12 && dir != null; i++, dir = dir.Parent)
            {
                var cand = Path.Combine(dir.FullName, "src", "AIHelper", "Assets", "keyboard-a-view.png");
                if (File.Exists(cand)) return cand;
                cand = Path.Combine(dir.FullName, "Assets", "keyboard-a-view.png");
                if (File.Exists(cand)) return cand;
            }
        }
        catch { }
        return null;
    }

    // 窗口视角（HTML rotateZ 180°）：F 区在下、Esc 在右。坐标为贴图 0..1。
    private static Dictionary<int, RectangleF> BuildKeyMap()
    {
        var map = new Dictionary<int, RectangleF>();
        void Row(float y, float h, float x0, float x1, params (int vk, float u)[] keys)
        {
            float tot = 0f;
            foreach (var k in keys) tot += k.u;
            float x = x0, span = x1 - x0;
            foreach (var k in keys)
            {
                float kw = span * (k.u / tot);
                if (k.vk != 0) map[k.vk] = new RectangleF(x, y, kw, h);
                x += kw;
            }
        }

        // 近端 F 区（下）。主区在右，Esc 在最右；Pause/ScrLk/PrtSc 在导航区。
        Row(0.80f, 0.145f, 0.355f, 0.985f,
            (0x7B, 1), (0x7A, 1), (0x79, 1), (0x78, 1),
            (0x77, 1), (0x76, 1), (0x75, 1), (0x74, 1),
            (0x73, 1), (0x72, 1), (0x71, 1), (0x70, 1),
            (0x1B, 1.15f));
        Row(0.80f, 0.145f, 0.205f, 0.350f, (0x13, 1), (0x91, 1), (0x2C, 1));
        // 数字行
        Row(0.655f, 0.13f, 0.355f, 0.985f,
            (0x08, 2), (0xBB, 1), (0xBD, 1),
            (0x30, 1), (0x39, 1), (0x38, 1), (0x37, 1), (0x36, 1),
            (0x35, 1), (0x34, 1), (0x33, 1), (0x32, 1), (0x31, 1),
            (0xC0, 1));
        // Q 行
        Row(0.525f, 0.13f, 0.345f, 0.985f,
            (0xDC, 1.5f), (0xDD, 1), (0xDB, 1),
            (0x50, 1), (0x4F, 1), (0x49, 1), (0x55, 1), (0x59, 1),
            (0x54, 1), (0x52, 1), (0x45, 1), (0x57, 1), (0x51, 1),
            (0x09, 1.5f));
        // A 行
        Row(0.395f, 0.13f, 0.340f, 0.985f,
            (0x0D, 2.25f), (0xDE, 1), (0xBA, 1),
            (0x4C, 1), (0x4B, 1), (0x4A, 1), (0x48, 1), (0x47, 1),
            (0x46, 1), (0x44, 1), (0x53, 1), (0x41, 1),
            (0x14, 1.75f));
        // Z 行
        Row(0.265f, 0.13f, 0.335f, 0.92f,
            (0xA1, 2.75f), (0xBF, 1), (0xBE, 1), (0xBC, 1),
            (0x4D, 1), (0x4E, 1), (0x42, 1), (0x56, 1), (0x43, 1),
            (0x58, 1), (0x5A, 1), (0xA0, 2.25f));
        // 空格行（远端、上）
        Row(0.12f, 0.13f, 0.34f, 0.82f,
            (0xA3, 1.25f), (0x5D, 1.25f), (0x5C, 1.25f), (0xA5, 1.25f),
            (0x20, 6.25f),
            (0xA4, 1.25f), (0x5B, 1.25f), (0xA2, 1.25f));

        // 方向 / 导航（主区左侧、小键盘右侧）
        map[0x21] = new RectangleF(0.205f, 0.655f, 0.048f, 0.12f); // PgUp
        map[0x24] = new RectangleF(0.253f, 0.655f, 0.048f, 0.12f); // Home
        map[0x2D] = new RectangleF(0.301f, 0.655f, 0.048f, 0.12f); // Ins
        map[0x22] = new RectangleF(0.205f, 0.525f, 0.048f, 0.12f); // PgDn
        map[0x23] = new RectangleF(0.253f, 0.525f, 0.048f, 0.12f); // End
        map[0x2E] = new RectangleF(0.301f, 0.525f, 0.048f, 0.12f); // Del
        map[0x26] = new RectangleF(0.253f, 0.265f, 0.048f, 0.12f); // Up
        map[0x25] = new RectangleF(0.205f, 0.12f, 0.048f, 0.12f);  // Left
        map[0x28] = new RectangleF(0.253f, 0.12f, 0.048f, 0.12f);  // Down
        map[0x27] = new RectangleF(0.301f, 0.12f, 0.048f, 0.12f);  // Right

        // 小键盘（窗口左侧）
        Row(0.80f, 0.13f, 0.02f, 0.215f, (0x6E, 1), (0x60, 2), (0, 1));
        map[0x0C] = new RectangleF(0.02f, 0.655f, 0.048f, 0.12f);
        map[0x61] = new RectangleF(0.02f, 0.655f, 0.048f, 0.12f);
        map[0x62] = new RectangleF(0.068f, 0.655f, 0.048f, 0.12f);
        map[0x63] = new RectangleF(0.116f, 0.655f, 0.048f, 0.12f);
        map[0x0D] = map.ContainsKey(0x0D) ? map[0x0D] : new RectangleF(0.164f, 0.525f, 0.05f, 0.25f);
        map[0x64] = new RectangleF(0.02f, 0.525f, 0.048f, 0.12f);
        map[0x65] = new RectangleF(0.068f, 0.525f, 0.048f, 0.12f);
        map[0x66] = new RectangleF(0.116f, 0.525f, 0.048f, 0.12f);
        map[0x67] = new RectangleF(0.02f, 0.395f, 0.048f, 0.12f);
        map[0x68] = new RectangleF(0.068f, 0.395f, 0.048f, 0.12f);
        map[0x69] = new RectangleF(0.116f, 0.395f, 0.048f, 0.12f);
        map[0x6B] = new RectangleF(0.164f, 0.395f, 0.05f, 0.25f);
        map[0x90] = new RectangleF(0.02f, 0.265f, 0.048f, 0.12f);
        map[0x6F] = new RectangleF(0.068f, 0.265f, 0.048f, 0.12f);
        map[0x6A] = new RectangleF(0.116f, 0.265f, 0.048f, 0.12f);
        map[0x6D] = new RectangleF(0.164f, 0.265f, 0.048f, 0.12f);

        Alias(map, 0x10, 0xA0); // SHIFT -> LShift
        Alias(map, 0x11, 0xA2); // CONTROL -> LCtrl
        Alias(map, 0x12, 0xA4); // MENU -> LAlt
        return map;
    }

    private static void Alias(Dictionary<int, RectangleF> map, int from, int to)
    {
        if (map.TryGetValue(to, out var r)) map[from] = r;
    }
}
