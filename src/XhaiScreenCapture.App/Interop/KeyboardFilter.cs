using System.Runtime.InteropServices;

namespace XhaiScreenCapture.App.Interop;

/// <summary>
/// 覆盖层活动期间安装的 WH_KEYBOARD_LL 低级键盘过滤器：
/// 第三方中文输入法（如微信输入法）会无视 ImmAssociateContext，在覆盖层空闲态按字母键时弹组字候选窗。
/// 回调只对“非文字输入态、无 Ctrl/Alt/Win 修饰”的字母/数字键返回吞掉（返回 1），其中 C 交给会话取色；
/// Esc、Enter、方向键、Ctrl 组合键、Alt 组合键以及文字输入态/另存为对话框中的按键全部放行。
/// 回调在安装线程（WPF UI 线程）执行。
/// </summary>
internal sealed class KeyboardFilter : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint VkCode;
        public uint ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    private readonly Func<int, bool> _shouldSwallow;
    private readonly LowLevelKeyboardProc _proc;
    private IntPtr _hook;
    private bool _disposed;

    public KeyboardFilter(Func<int, bool> shouldSwallow)
    {
        _shouldSwallow = shouldSwallow;
        _proc = HookProc; // 保持委托强引用，防止被 GC 回收导致回调崩溃
    }

    public bool Install()
    {
        if (_hook != IntPtr.Zero)
        {
            return true;
        }

        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        return _hook != IntPtr.Zero;
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && !_disposed && ((int)wParam == WM_KEYDOWN || (int)wParam == WM_SYSKEYDOWN))
        {
            var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            bool swallow;
            try
            {
                swallow = _shouldSwallow((int)info.VkCode);
            }
            catch
            {
                swallow = false;
            }

            if (swallow)
            {
                return new IntPtr(1);
            }
        }

        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }
}
