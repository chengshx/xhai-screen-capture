using System.Windows;
using XhaiScreenCapture.Core.Ui;
using System.Windows.Interop;
using System.Windows.Media;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.LongCapture;

/// <summary>
/// 长截图提示框：覆盖整个显示器但完全鼠标穿透（WS_EX_TRANSPARENT + WS_EX_NOACTIVATE + 不透明中心），
/// 只在固定选区外绘制半透明暗遮罩，并在选区外沿画蓝色边框；选区内部完全透明，用户可直接看到并操作真实页面。
/// 分层窗口不会被长截图的 SRCCOPY 区域截取捕获。
/// </summary>
internal sealed class LongCaptureFrameWindow : Window
{
    private static readonly Brush DimBrush = FrozenBrush(0x66, 0x00, 0x00, 0x00);
    // v0.8 覆盖/长截图浮层使用与风格 A 协调的蓝青强调色 #38BDF8。
    private static readonly Brush AccentBrush = AppTheme.OverlayAccentBrush;
    private static readonly Brush ShadowBrush = FrozenBrush(0x80, 0x00, 0x00, 0x00);

    private readonly PixelRect _selection;
    private readonly MonitorInfo _monitor;
    private readonly LongCaptureFrameView _view;
    private IntPtr _hwnd;
    private double _scaleX = 1.0;
    private double _scaleY = 1.0;
    private bool _closed;

    public LongCaptureFrameWindow(PixelRect selection, MonitorInfo monitor)
    {
        _selection = selection;
        _monitor = monitor;

        Title = AppBrand.WindowTitle(Loc.T("长截图提示框"));
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        ShowActivated = false;
        Focusable = false;
        IsHitTestVisible = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = 0;
        Top = 0;
        Width = 100;
        Height = 100;

        _view = new LongCaptureFrameView(this) { IsHitTestVisible = false, Focusable = false };
        Content = _view;

        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            long exStyle = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
            NativeMethods.SetWindowLongPtr(
                _hwnd,
                NativeMethods.GWL_EXSTYLE,
                new IntPtr(exStyle | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE));
            RefreshScale();
            ApplyPhysicalBounds();
        };
        Loaded += (_, _) =>
        {
            RefreshScale();
            ApplyPhysicalBounds();
            _view.InvalidateVisual();
        };
        DpiChanged += (_, _) =>
        {
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
            {
                if (!_closed)
                {
                    RefreshScale();
                    ApplyPhysicalBounds();
                    _view.InvalidateVisual();
                }
            }));
        };
        Closed += (_, _) => _closed = true;
    }

    public PixelRect BoundsPhysical => new(_monitor.Bounds.X, _monitor.Bounds.Y, _monitor.Bounds.Width, _monitor.Bounds.Height);

    private void RefreshScale()
    {
        _scaleX = _monitor.ScaleX > 0.1 ? _monitor.ScaleX : 1.0;
        _scaleY = _monitor.ScaleY > 0.1 ? _monitor.ScaleY : 1.0;
        try
        {
            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            if (dpi.DpiScaleX > 0.1 && dpi.DpiScaleY > 0.1)
            {
                _scaleX = dpi.DpiScaleX;
                _scaleY = dpi.DpiScaleY;
            }
        }
        catch
        {
            // 使用 MonitorInfo 的比例。
        }
    }

    private void ApplyPhysicalBounds()
    {
        if (_hwnd == IntPtr.Zero || _closed)
        {
            return;
        }

        PixelRect b = _monitor.Bounds;
        Width = b.Width / _scaleX;
        Height = b.Height / _scaleY;
        NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, b.X, b.Y, b.Width, b.Height, NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
    }

    public void RenderView(DrawingContext dc)
    {
        if (_closed)
        {
            return;
        }

        double width = _monitor.Bounds.Width / _scaleX;
        double height = _monitor.Bounds.Height / _scaleY;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        double left = (_selection.Left - _monitor.Bounds.Left) / _scaleX;
        double top = (_selection.Top - _monitor.Bounds.Top) / _scaleY;
        double right = (_selection.Right - _monitor.Bounds.Left) / _scaleX;
        double bottom = (_selection.Bottom - _monitor.Bounds.Top) / _scaleY;
        left = Math.Clamp(left, 0, width);
        right = Math.Clamp(right, left, width);
        top = Math.Clamp(top, 0, height);
        bottom = Math.Clamp(bottom, top, height);

        // 选区外暗遮罩（选区内部保持完全透明，可看到实时页面）
        if (left > 0) dc.DrawRectangle(DimBrush, null, new Rect(0, 0, left, height));
        if (right < width) dc.DrawRectangle(DimBrush, null, new Rect(right, 0, width - right, height));
        if (top > 0) dc.DrawRectangle(DimBrush, null, new Rect(left, 0, right - left, top));
        if (bottom < height) dc.DrawRectangle(DimBrush, null, new Rect(left, bottom, right - left, height - bottom));

        // 选区外沿边框与角标：全部严格画在选区外侧（距选区至少 2 DIP），
        // 不占用选区内部任何像素——即使分层提示框被屏幕 BitBlt 合成进去，也不会污染拼接帧。
        const double offset = 4.0;
        var shadowPen = new Pen(ShadowBrush, 5.0);
        shadowPen.Freeze();
        var borderPen = new Pen(AccentBrush, 2.4);
        borderPen.Freeze();
        var borderRect = new Rect(left - offset, top - offset, right - left + offset * 2, bottom - top + offset * 2);
        dc.DrawRectangle(null, shadowPen, borderRect);
        dc.DrawRectangle(null, borderPen, borderRect);

        // 四角加粗角标（更易辨认固定视口），同样位于选区外侧
        double corner = 16;
        var cornerPen = new Pen(AccentBrush, 4.0) { StartLineCap = PenLineCap.Square, EndLineCap = PenLineCap.Square };
        cornerPen.Freeze();
        DrawCorner(dc, cornerPen, left - offset, top - offset, 1, 1, corner);
        DrawCorner(dc, cornerPen, right + offset, top - offset, -1, 1, corner);
        DrawCorner(dc, cornerPen, right + offset, bottom + offset, -1, -1, corner);
        DrawCorner(dc, cornerPen, left - offset, bottom + offset, 1, -1, corner);
    }

    private static void DrawCorner(DrawingContext dc, Pen pen, double x, double y, int dx, int dy, double length)
    {
        dc.DrawLine(pen, new Point(x, y), new Point(x + dx * length, y));
        dc.DrawLine(pen, new Point(x, y), new Point(x, y + dy * length));
    }

    private static Brush FrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}

internal sealed class LongCaptureFrameView : FrameworkElement
{
    private readonly LongCaptureFrameWindow _owner;

    public LongCaptureFrameView(LongCaptureFrameWindow owner)
    {
        _owner = owner;
        IsHitTestVisible = false;
        Focusable = false;
        ClipToBounds = true;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        _owner.RenderView(drawingContext);
    }

    protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters) => null;
}
