using System.Drawing;

namespace AIHelper.Common;

/// <summary>
/// 主题配色与字体常量（与原 PowerShell 脚本 $cXxx / $fontXxx 精确对齐）。
/// </summary>
public static class Theme
{
    // ---- 颜色 ----
    public static readonly Color Bg      = Color.FromArgb(30, 41, 59);
    public static readonly Color Sub     = Color.FromArgb(148, 163, 184);
    public static readonly Color Blue    = Color.FromArgb(59, 130, 246);
    public static readonly Color BlueH   = Color.FromArgb(37, 99, 235);
    public static readonly Color Green   = Color.FromArgb(34, 197, 94);
    public static readonly Color GreenH  = Color.FromArgb(22, 163, 74);
    public static readonly Color Purple  = Color.FromArgb(139, 92, 246);
    public static readonly Color PurpleH = Color.FromArgb(124, 58, 237);
    public static readonly Color Pink    = Color.FromArgb(236, 72, 153);
    public static readonly Color PinkH   = Color.FromArgb(219, 39, 119);
    public static readonly Color Red     = Color.FromArgb(239, 68, 68);
    public static readonly Color RedH    = Color.FromArgb(220, 38, 38);
    public static readonly Color Amber   = Color.FromArgb(245, 158, 11);
    public static readonly Color AmberH  = Color.FromArgb(217, 119, 6);
    public static readonly Color Gray    = Color.FromArgb(100, 116, 139);
    public static readonly Color GrayH   = Color.FromArgb(71, 85, 105);
    public static readonly Color Cyan    = Color.FromArgb(20, 184, 166);
    public static readonly Color CyanH   = Color.FromArgb(13, 148, 136);
    public static readonly Color Input   = Color.FromArgb(15, 23, 42);
    public static readonly Color White   = Color.White;

    // ---- 字体 ----
    public static readonly Font FontTitle = new("微软雅黑", 22f, FontStyle.Bold);
    public static readonly Font FontPanel = new("微软雅黑", 16f, FontStyle.Bold);
    public static readonly Font FontSub   = new("微软雅黑", 10f);
    public static readonly Font FontBtn   = new("微软雅黑", 14f, FontStyle.Bold);
    public static readonly Font FontBtnM  = new("微软雅黑", 12f, FontStyle.Bold);
    public static readonly Font FontBtnS  = new("微软雅黑", 11f, FontStyle.Bold);
    public static readonly Font FontLbl   = new("微软雅黑", 10f);
    public static readonly Font FontTip   = new("微软雅黑", 9f);

    /// <summary>把 #RRGGBB 转成 Color；失败返回 null。</summary>
    public static Color? FromHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return null;
        var h = hex.Trim().TrimStart('#');
        if (h.Length != 6) return null;
        try
        {
            int r = Convert.ToInt32(h.Substring(0, 2), 16);
            int g = Convert.ToInt32(h.Substring(2, 2), 16);
            int b = Convert.ToInt32(h.Substring(4, 2), 16);
            return Color.FromArgb(255, r, g, b);
        }
        catch { return null; }
    }
}
