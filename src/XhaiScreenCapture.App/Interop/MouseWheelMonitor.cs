using System.Runtime.InteropServices;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Interop;

/// <summary>
/// 长截图模式期间安装的 WH_MOUSE_LL 鼠标钩子：只观察滚轮事件（不改写、不吞掉，始终 CallNextHookEx），
/// 将 (屏幕物理坐标, 滚轮增量) 回调给长截图控制器用于“检测到滚动 → 等待稳定 → 截取新帧”。
/// 回调在安装线程（WPF UI 线程）执行。
/// </summary>
internal sealed class MouseWheelMonitor : IDisposable
{
    private const int WH_MOUSE_LL = 14;
    private const int WM_MOUSEWHEEL = 0x020A;

    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct MousePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public MousePoint Pt;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    private readonly Action<PixelPoint, int> _onWheel;
    private readonly LowLevelMouseProc _proc;
    private IntPtr _hook;
    private bool _disposed;

    public MouseWheelMonitor(Action<PixelPoint, int> onWheel)
    {
        _onWheel = onWheel;
        _proc = HookProc; // 保持委托强引用
    }

    public bool Install()
    {
        if (_hook != IntPtr.Zero)
        {
            return true;
        }

        _hook = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        return _hook != IntPtr.Zero;
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && !_disposed && (int)wParam == WM_MOUSEWHEEL)
        {
            var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
            int delta = unchecked((short)((info.MouseData >> 16) & 0xFFFF));
            if (delta != 0)
            {
                try
                {
                    _onWheel(new PixelPoint(info.Pt.X, info.Pt.Y), delta);
                }
                catch
                {
                    // 观察者异常不能影响滚轮事件继续传递。
                }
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
