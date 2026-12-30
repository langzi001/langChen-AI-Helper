using System.Runtime.InteropServices;

namespace AIHelper.Common;

/// <summary>
/// 多屏辅助：目标屏选择（排除虚拟屏；主屏左侧相邻优先，其次右侧相邻，都没有则主屏）、
/// 右下角初始点、位置可见性判断。供桌宠 / 工作钟初始点、位置记忆与断屏重定位使用。
/// </summary>
public static class ScreenHelper
{
    // 虚拟显示 / 远控虚拟屏特征词：向日葵 Oray、GameViewer、各类 Idd 间接显示驱动等
    private static readonly string[] VirtualKeywords =
    {
        "Oray", "GameViewer", "Idd", "Virtual", "ToDesk", "Sunlogin", "AnyDesk", "Splashtop"
    };

    /// <summary>目标屏：优先主屏左侧相邻的物理副屏，其次右侧相邻，都没有则主屏。</summary>
    public static Screen GetTargetScreen()
    {
        var primary = Screen.PrimaryScreen!;
        var candidates = Screen.AllScreens.Where(s => !s.Primary && !IsVirtualScreen(s)).ToList();

        // 左邻：副屏右缘贴主屏左缘，且纵向有重叠；多块时取重叠最大者
        var left = candidates
            .Where(s => Math.Abs(s.Bounds.Right - primary.Bounds.Left) <= 2 && VerticalOverlap(s, primary) > 0)
            .OrderByDescending(s => VerticalOverlap(s, primary))
            .ToList();
        if (left.Count > 0) return left[0];

        // 右邻：副屏左缘贴主屏右缘
        var right = candidates
            .Where(s => Math.Abs(s.Bounds.Left - primary.Bounds.Right) <= 2 && VerticalOverlap(s, primary) > 0)
            .OrderByDescending(s => VerticalOverlap(s, primary))
            .ToList();
        if (right.Count > 0) return right[0];

        return primary;
    }

    /// <summary>目标屏右下角初始点（margin 为窗口右/下缘距工作区右/下缘的距离）。</summary>
    public static Point GetSpawnPoint(int width, int height, int marginRight, int marginBottom)
    {
        var wa = GetTargetScreen().WorkingArea;
        return new Point(wa.Right - width - marginRight, wa.Bottom - height - marginBottom);
    }

    /// <summary>窗口矩形是否仍与某块物理屏工作区相交（断屏/改分辨率后判断是否需要搬回）。</summary>
    public static bool IsVisiblePosition(Point location, int width, int height)
    {
        var rect = new Rectangle(location.X, location.Y, width, height);
        return Screen.AllScreens.Any(s => !IsVirtualScreen(s) && s.WorkingArea.IntersectsWith(rect));
    }

    private static int VerticalOverlap(Screen a, Screen b)
        => Math.Min(a.Bounds.Bottom, b.Bounds.Bottom) - Math.Max(a.Bounds.Top, b.Bounds.Top);

    /// <summary>虚拟屏识别：检查显示器 DeviceID 与显卡适配器 DeviceString 是否含虚拟显示/远控驱动特征。</summary>
    public static bool IsVirtualScreen(Screen screen)
    {
        try
        {
            // 显示器级：物理屏 DeviceID 形如 \\?\DISPLAY#HKM2700#...；虚拟屏为 ROOT\... 或含虚拟驱动名
            var dd = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
            if (EnumDisplayDevices(screen.DeviceName, 0, ref dd, EDD_GET_DEVICE_INTERFACE_NAME))
            {
                if (MatchesVirtual(dd.DeviceID)) return true;
            }

            // 适配器级：DeviceString 为显卡名（如 OrayIddDriver Device / GameViewer Virtual Display Adapter）
            for (uint i = 0; ; i++)
            {
                var ad = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
                if (!EnumDisplayDevices(null, i, ref ad, 0)) break;
                if (string.Equals(ad.DeviceName, screen.DeviceName, StringComparison.OrdinalIgnoreCase))
                {
                    if (MatchesVirtual(ad.DeviceString)) return true;
                    break;
                }
            }
        }
        catch { /* 识别失败按物理屏处理，避免误排除 */ }
        return false;
    }

    private static bool MatchesVirtual(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        if (text.StartsWith("ROOT", StringComparison.OrdinalIgnoreCase)) return true;
        return VirtualKeywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase));
    }

    private const uint EDD_GET_DEVICE_INTERFACE_NAME = 1;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);
}