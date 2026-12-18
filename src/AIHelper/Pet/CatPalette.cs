using System.Drawing;

namespace AIHelper.Pet;

/// <summary>
/// 矢量猫配色。通过 8 个品种工厂方法生成，颜色对齐参考图 / Clack Clack 阵容。
/// </summary>
public sealed class CatPalette
{
    public Color Fur;          // 主毛色
    public Color FurLight;     // 毛色亮部（高光/渐变过渡）
    public Color Belly;        // 胸腹 / 口鼻白区
    public Color EarInner;     // 耳朵内部
    public Color Iris;         // 虹膜
    public Color Iris2;        // 异瞳时第二只眼的虹膜
    public Color Pupil;        // 瞳孔
    public Color Nose;         // 鼻子
    public Color Blush;        // 腮红
    public Color? Tabby;       // 虎斑条纹色（null = 无条纹）
    public Color? EarTip;      // 耳尖重点色（暹罗等，null = 用 Fur）
    public Color? PawTip;      // 爪尖重点色
    public bool Heterochromia; // 是否异瞳

    public Color EarOuter => EarTip ?? Fur;
    // 爪/脚色：有重点色（暹罗/布偶等）用 PawTip，否则用肚皮色（如黄粽子爪=白，黑猫爪=深色）
    public Color PawColor => PawTip ?? Belly;

    // 8 只猫（对齐 Clack Clack 阵容）
    public static CatPalette Black() => new()
    {
        Fur = Color.FromArgb(52, 52, 58),
        FurLight = Color.FromArgb(80, 80, 88),
        Belly = Color.FromArgb(58, 58, 64),
        EarInner = Color.FromArgb(220, 160, 150),
        Iris = Color.FromArgb(120, 200, 90),
        Iris2 = Color.FromArgb(120, 200, 90),
        Pupil = Color.FromArgb(20, 20, 22),
        Nose = Color.FromArgb(240, 140, 130),
        Blush = Color.FromArgb(255, 170, 160),
    };

    public static CatPalette Siamese() => new()
    {
        Fur = Color.FromArgb(242, 232, 218),
        FurLight = Color.FromArgb(250, 244, 236),
        Belly = Color.FromArgb(248, 240, 230),
        EarInner = Color.FromArgb(244, 180, 170),
        Iris = Color.FromArgb(96, 150, 210),
        Iris2 = Color.FromArgb(96, 150, 210),
        Pupil = Color.FromArgb(28, 24, 30),
        Nose = Color.FromArgb(220, 120, 115),
        Blush = Color.FromArgb(255, 190, 180),
        EarTip = Color.FromArgb(90, 70, 60),
        PawTip = Color.FromArgb(100, 78, 66),
    };

    public static CatPalette OrangeTabby() => new()
    {
        Fur = Color.FromArgb(215, 151, 84),
        FurLight = Color.FromArgb(235, 180, 118),
        Belly = Color.FromArgb(255, 244, 223),
        EarInner = Color.FromArgb(246, 176, 158),
        Iris = Color.FromArgb(183, 190, 115),
        Iris2 = Color.FromArgb(183, 190, 115),
        Pupil = Color.FromArgb(35, 34, 38),
        Nose = Color.FromArgb(232, 120, 112),
        Blush = Color.FromArgb(255, 190, 170),
        Tabby = Color.FromArgb(170, 99, 47),
    };

    public static CatPalette Wangcai() => new()
    {
        Fur = Color.FromArgb(250, 248, 244),
        FurLight = Color.FromArgb(255, 255, 255),
        Belly = Color.FromArgb(255, 255, 255),
        EarInner = Color.FromArgb(246, 190, 180),
        Iris = Color.FromArgb(96, 150, 210),
        Iris2 = Color.FromArgb(214, 168, 80),
        Pupil = Color.FromArgb(30, 28, 32),
        Nose = Color.FromArgb(236, 140, 130),
        Blush = Color.FromArgb(255, 200, 190),
        Heterochromia = true,
    };

    public static CatPalette Cow() => new()
    {
        Fur = Color.FromArgb(245, 246, 248),
        FurLight = Color.FromArgb(255, 255, 255),
        Belly = Color.FromArgb(255, 255, 255),
        EarInner = Color.FromArgb(240, 180, 170),
        Iris = Color.FromArgb(150, 175, 80),
        Iris2 = Color.FromArgb(150, 175, 80),
        Pupil = Color.FromArgb(28, 26, 30),
        Nose = Color.FromArgb(230, 130, 122),
        Blush = Color.FromArgb(255, 200, 190),
        Tabby = Color.FromArgb(40, 40, 46),
    };

    public static CatPalette Ragdoll() => new()
    {
        Fur = Color.FromArgb(238, 230, 222),
        FurLight = Color.FromArgb(250, 246, 242),
        Belly = Color.FromArgb(252, 248, 244),
        EarInner = Color.FromArgb(244, 186, 176),
        Iris = Color.FromArgb(88, 140, 208),
        Iris2 = Color.FromArgb(88, 140, 208),
        Pupil = Color.FromArgb(30, 26, 32),
        Nose = Color.FromArgb(220, 122, 116),
        Blush = Color.FromArgb(255, 196, 188),
        EarTip = Color.FromArgb(130, 108, 98),
        PawTip = Color.FromArgb(140, 118, 108),
    };

    public static CatPalette Bengal() => new()
    {
        Fur = Color.FromArgb(196, 150, 96),
        FurLight = Color.FromArgb(218, 176, 122),
        Belly = Color.FromArgb(240, 224, 200),
        EarInner = Color.FromArgb(232, 170, 150),
        Iris = Color.FromArgb(90, 180, 110),
        Iris2 = Color.FromArgb(90, 180, 110),
        Pupil = Color.FromArgb(30, 26, 26),
        Nose = Color.FromArgb(220, 116, 108),
        Blush = Color.FromArgb(250, 180, 160),
        Tabby = Color.FromArgb(96, 62, 40),
    };

    public static CatPalette TabbyCat() => new()
    {
        Fur = Color.FromArgb(150, 148, 150),
        FurLight = Color.FromArgb(178, 176, 178),
        Belly = Color.FromArgb(224, 222, 220),
        EarInner = Color.FromArgb(236, 180, 170),
        Iris = Color.FromArgb(150, 175, 80),
        Iris2 = Color.FromArgb(150, 175, 80),
        Pupil = Color.FromArgb(28, 26, 28),
        Nose = Color.FromArgb(224, 126, 118),
        Blush = Color.FromArgb(250, 190, 178),
        Tabby = Color.FromArgb(70, 68, 72),
    };

    public static CatPalette For(string type) => type switch
    {
        "黑猫" => Black(),
        "暹罗猫" => Siamese(),
        "黄粽子" => OrangeTabby(),
        "旺财" => Wangcai(),
        "奶牛猫" => Cow(),
        "布偶猫" => Ragdoll(),
        "豹猫" => Bengal(),
        "狸花猫" => TabbyCat(),
        _ => OrangeTabby(),
    };
}

/// <summary>猫的姿态参数（由键鼠同步驱动，逐帧更新）。</summary>
public sealed class CatPose
{
    public float HeadAngle;    // 头左右转（弧度）
    public float EyeX, EyeY;   // 瞳孔偏移（-1..1）
    public float LeftPaw;      // 左前爪抬升（0..1，敲键盘用）
    public float RightPaw;     // 右前爪抬升
    public float TailSway;     // 尾巴摆动（-1..1）
    public float Blink;        // 眨眼程度（0..1，1=闭眼）
    public float ReachX;       // 抓鼠标：爪伸向水平偏移（-1..1，0=居中）
    public float ReachY;       // 抓鼠标：爪伸向垂直偏移（-1..1，0=搭在桌面）
    public float Reach;        // 抓鼠标：伸爪幅度（0..1，0=收起 1=完全伸出）
}
