using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Gif;

/// <summary>
/// v0.22：GIF 录制选区边框（仅绘制在选区外侧 8px 环带内，不遮挡选区内部内容；点击穿透、置顶、不抢焦点）。
/// 尝试设置 WDA_EXCLUDEFROMCAPTURE，进一步保证边框不会进入录制帧。
/// </summary>
internal sealed class GifRecorderBorderWindow : Window
{
    private readonly PixelRect _selection;
    private readonly MonitorInfo _monitor;
    private IntPtr _hwnd;

    public GifRecorderBorderWindow(PixelRect selection, MonitorInfo monitor)
    {
        _selection = selection;
        _monitor = monitor;
        Title = "xhai-gif-border";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Focusable = false;
        IsHitTestVisible = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = 0;
        Top = 0;
        Width = 100;
        Height = 100;
        Content = new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x38, 0xBD, 0xF8)),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(2),
            IsHitTestVisible = false,
        };
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        long exStyle = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE));
        try
        {
            NativeMethods.SetWindowDisplayAffinity(_hwnd, NativeMethods.WDA_EXCLUDEFROMCAPTURE);
        }
        catch
        {
            // 旧系统不支持时忽略：边框已位于选区外侧环带。
        }

        const int expand = 8;
        int x = _selection.X - expand;
        int y = _selection.Y - expand;
        int width = _selection.Width + expand * 2;
        int height = _selection.Height + expand * 2;
        NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, x, y, width, height, NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
    }
}
