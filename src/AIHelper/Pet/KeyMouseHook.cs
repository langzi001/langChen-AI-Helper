using System.Runtime.InteropServices;

namespace AIHelper.Pet;

/// <summary>
/// 全局低级键鼠钩子（WH_KEYBOARD_LL / WH_MOUSE_LL），对标 Clack Clack 的键鼠同步。
/// 在独立后台线程安装钩子并跑消息循环，事件通过同步上下文派发回 UI 线程。
/// </summary>
public static class KeyMouseHook
{
    /// <summary>按下某个键（参数为键名，如 "A" / "空格" / "回车"）。</summary>
    public static event Action<string>? KeyDown;

    /// <summary>按下某个键（参数为虚拟键码）。用于键盘场景键帽下压。</summary>
    public static event Action<uint>? KeyDownVk;

    /// <summary>抬起某个键（参数为虚拟键码）。用于键盘场景键帽回弹。</summary>
    public static event Action<uint>? KeyUpVk;

    /// <summary>鼠标移动（参数为屏幕坐标）。</summary>
    public static event Action<int, int>? MouseMove;

    /// <summary>鼠标按下/释放（参数为 true=按下）。</summary>
    public static event Action<bool>? MouseClick;

    private static IntPtr _keyboardHook = IntPtr.Zero;
    private static IntPtr _mouseHook = IntPtr.Zero;
    private static Thread? _thread;
    private static bool _running;

    private static readonly LowLevelKeyboardProc _keyboardProc = KeyboardCallback;
    private static readonly LowLevelMouseProc _mouseProc = MouseCallback;

    private static SynchronizationContext? _uiContext;

    public static bool IsRunning => _running;

    // ---- Win32 ----
    private const int WH_KEYBOARD_LL = 13;
    private const int WH_MOUSE_LL = 14;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYUP = 0x0105;
    private const int WM_MOUSEMOVE = 0x0200;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_RBUTTONDOWN = 0x0204;
    private const int WM_RBUTTONUP = 0x0205;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int x;
        public int y;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern bool DispatchMessage(ref MSG lpMsg);

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
    }

    /// <summary>启动钩子（幂等）。</summary>
    public static void Start()
    {
        if (_running) return;
        _uiContext = SynchronizationContext.Current;
        _running = true;
        _thread = new Thread(Run) { IsBackground = true, Name = "KeyMouseHook" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    /// <summary>停止钩子（幂等）。</summary>
    public static void Stop()
    {
        _running = false;
        try
        {
            if (_keyboardHook != IntPtr.Zero) UnhookWindowsHookEx(_keyboardHook);
            if (_mouseHook != IntPtr.Zero) UnhookWindowsHookEx(_mouseHook);
        }
        catch { }
        _keyboardHook = IntPtr.Zero;
        _mouseHook = IntPtr.Zero;
    }

    private static void Run()
    {
        var hMod = GetModuleHandle(null);
        _keyboardHook = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, hMod, 0);
        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, hMod, 0);

        // 消息循环（钩子回调依赖此线程的消息泵）
        while (_running)
        {
            if (GetMessage(out var msg, IntPtr.Zero, 0, 0) <= 0) break;
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }
    }

    private static IntPtr KeyboardCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var kb = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            if (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN)
            {
                var name = GetKeyName(kb.vkCode);
                if (name != null)
                    Raise(() => KeyDown?.Invoke(name));
                Raise(() => KeyDownVk?.Invoke(kb.vkCode));
            }
            else if (wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP)
            {
                Raise(() => KeyUpVk?.Invoke(kb.vkCode));
            }
        }
        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }

    private static IntPtr MouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var ms = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
            switch ((int)wParam)
            {
                case WM_MOUSEMOVE:
                    Raise(() => MouseMove?.Invoke(ms.pt.x, ms.pt.y));
                    break;
                case WM_LBUTTONDOWN:
                case WM_RBUTTONDOWN:
                    Raise(() => MouseClick?.Invoke(true));
                    break;
                case WM_LBUTTONUP:
                case WM_RBUTTONUP:
                    Raise(() => MouseClick?.Invoke(false));
                    break;
            }
        }
        return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    private static void Raise(Action a)
    {
        var ctx = _uiContext;
        if (ctx != null)
            ctx.Post(_ => a(), null);
        else
            a();
    }

    /// <summary>把虚拟键码映射为可读键名；无法识别返回 null。
    /// 纯查表实现：绝不在低级键盘钩子回调里调用 ToUnicodeEx / GetKeyboardState，
    /// 否则会破坏全局键盘状态与中文输入法（IME），导致其它窗口（含本程序的输入框）无法正常输入。</summary>
    private static string? GetKeyName(uint vk)
    {
        // 常用特殊键
        switch (vk)
        {
            case 0x20: return "空格";
            case 0x0D: return "回车";
            case 0x08: return "退格";
            case 0x09: return "Tab";
            case 0x1B: return "Esc";
            case 0x2E: return "删除";
            case 0x25: return "←";
            case 0x27: return "→";
            case 0x26: return "↑";
            case 0x28: return "↓";
            case 0x24: return "Home";
            case 0x23: return "End";
            case 0x21: return "PageUp";
            case 0x22: return "PageDown";
            case 0x10: case 0xA0: case 0xA1: return "Shift";
            case 0x11: case 0xA2: case 0xA3: return "Ctrl";
            case 0x12: case 0xA4: case 0xA5: return "Alt";
            case 0x5B: case 0x5C: return "Win";
            case 0x70: return "F1"; case 0x71: return "F2"; case 0x72: return "F3"; case 0x73: return "F4";
            case 0x74: return "F5"; case 0x75: return "F6"; case 0x76: return "F7"; case 0x77: return "F8";
            case 0x78: return "F9"; case 0x79: return "F10"; case 0x7A: return "F11"; case 0x7B: return "F12";
        }

        // 字母 A-Z
        if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
        // 主键盘数字 0-9
        if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
        // 小键盘数字 0-9
        if (vk >= 0x60 && vk <= 0x69) return "小键盘" + (vk - 0x60).ToString();
        // 小键盘运算符
        switch (vk)
        {
            case 0x6A: return "小键盘*";
            case 0x6B: return "小键盘+";
            case 0x6D: return "小键盘-";
            case 0x6E: return "小键盘.";
            case 0x6F: return "小键盘/";
        }
        // 符号键（美式布局近似，仅用于气泡显示）
        switch (vk)
        {
            case 0xBA: return ";";
            case 0xBB: return "=";
            case 0xBC: return ",";
            case 0xBD: return "-";
            case 0xBE: return ".";
            case 0xBF: return "/";
            case 0xC0: return "`";
            case 0xDB: return "[";
            case 0xDC: return "\\";
            case 0xDD: return "]";
            case 0xDE: return "'";
        }
        return null;
    }
}
