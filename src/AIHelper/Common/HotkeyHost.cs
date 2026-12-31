using System.Runtime.InteropServices;

namespace AIHelper.Common;

/// <summary>
/// 全局热键：用 RegisterHotKey 登记，不走桌宠低级钩子。
/// 消息走隐藏 NativeWindow，托盘进程在就能用。
/// </summary>
internal sealed class HotkeyHost : NativeWindow, IDisposable
{
    public event Action? Pressed;

    public bool Registered { get; private set; }

    private const int HotkeyId = 0x4151; // 'AQ'
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_NOREPEAT = 0x4000;
    private const uint VK_Q = 0x51;

    public HotkeyHost()
    {
        try
        {
            CreateHandle(new CreateParams { Caption = "AIHelperHotkey", Parent = new IntPtr(-3) });
        }
        catch
        {
            CreateHandle(new CreateParams { Caption = "AIHelperHotkey" });
        }
        Registered = RegisterHotKey(Handle, HotkeyId, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, VK_Q);
        if (!Registered)
            Registered = RegisterHotKey(Handle, HotkeyId, MOD_CONTROL | MOD_SHIFT, VK_Q);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            Pressed?.Invoke();
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        try
        {
            if (Handle != IntPtr.Zero)
                UnregisterHotKey(Handle, HotkeyId);
        }
        catch { }
        try { DestroyHandle(); } catch { }
        Registered = false;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
