using System.Runtime.InteropServices;

namespace AIHelper.Pet;

/// <summary>全局低级键盘钩子：按下 / 抬起（参数为虚拟键码）。</summary>
public static class KeyboardHook
{
    public static event Action<int>? KeyDown;
    public static event Action<int>? KeyUp;

    private static IntPtr _hook = IntPtr.Zero;
    private static bool _running;
    private static readonly LowLevelKeyboardProc _proc = Callback;
    private static SynchronizationContext? _ui;

    public static bool IsRunning => _running;

    public static void Start()
    {
        if (_running) return;
        _ui = SynchronizationContext.Current;
        _hook = SetWindowsHookEx(13, _proc, IntPtr.Zero, 0);
        if (_hook == IntPtr.Zero)
            _hook = SetWindowsHookEx(13, _proc, GetModuleHandle("user32"), 0);
        _running = _hook != IntPtr.Zero;
    }

    public static void Stop()
    {
        _running = false;
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }

    private static IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            int vk = Marshal.ReadInt32(lParam);
            if (msg == 0x0100 || msg == 0x0104) Post(() => KeyDown?.Invoke(vk));
            else if (msg == 0x0101 || msg == 0x0105) Post(() => KeyUp?.Invoke(vk));
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private static void Post(Action a)
    {
        if (_ui != null) _ui.Post(_ => a(), null);
        else a();
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);
}
