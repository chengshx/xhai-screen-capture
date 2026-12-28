using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Interop;

/// <summary>
/// 向指定屏幕物理坐标处的窗口投递 WM_MOUSEWHEEL（不移动系统光标、不依赖窗口焦点）。
/// 用于长截图的“自动滚动”以及 HUD 收到滚轮时的回退转发。
/// 注意：目标窗口需自行处理 WM_MOUSEWHEEL（绝大多数可滚动控件/浏览器/编辑框都支持）。
/// </summary>
internal static class WheelSender
{
    private const uint WM_MOUSEWHEEL = 0x020A;
    private const int WheelDeltaUnit = 120;

    /// <summary>向 point 处窗口发送滚轮：notches &gt; 0 向下滚动（负 delta），&lt; 0 向上滚动。</summary>
    public static bool PostWheelAtPoint(PixelPoint point, int notches)
    {
        if (notches == 0)
        {
            return false;
        }

        IntPtr hwnd = NativeMethods.WindowFromPoint(new NativeMethods.POINT { X = point.X, Y = point.Y });
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        int delta = -Math.Sign(notches) * WheelDeltaUnit * Math.Abs(notches);
        int wParam = unchecked((ushort)(short)delta) << 16;
        int lParam = unchecked((((ushort)(short)point.Y) << 16) | ((ushort)point.X));
        return NativeMethods.PostMessage(hwnd, WM_MOUSEWHEEL, new IntPtr(wParam), new IntPtr(lParam));
    }
}
