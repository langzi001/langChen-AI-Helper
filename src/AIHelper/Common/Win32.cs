using System.Runtime.InteropServices;

namespace AIHelper.Common;

/// <summary>
/// Win32 辅助：让窗体成为「工具窗口」(tool window)，
/// 既不占用任务栏、也不出现在 Alt+Tab 切换列表里（对标 Clack-Clack 的桌宠体验）。
/// </summary>
public static class Win32
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;   // 工具窗口：不在任务栏 & 不进 Alt+Tab
    private const int WS_EX_APPWINDOW = 0x00040000;    // 强制出现在任务栏的位（需清除）

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    /// <summary>
    /// 把窗体标记为工具窗口：显示后即从任务栏和 Alt+Tab 中隐藏。
    /// 主窗口 (MainForm) 不要调用此方法。
    /// </summary>
    public static void MarkToolWindow(Form form)
    {
        form.ShowInTaskbar = false;
        form.Shown += (s, e) => ApplyToolWindow(form.Handle);
    }

    private static void ApplyToolWindow(IntPtr hWnd)
    {
        try
        {
            int ex = GetWindowLong(hWnd, GWL_EXSTYLE);
            ex |= WS_EX_TOOLWINDOW;
            ex &= ~WS_EX_APPWINDOW;
            SetWindowLong(hWnd, GWL_EXSTYLE, ex);
        }
        catch
        {
            // 忽略：窗口可能已销毁
        }
    }
}
