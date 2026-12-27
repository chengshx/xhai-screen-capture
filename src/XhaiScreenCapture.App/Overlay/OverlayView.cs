using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace XhaiScreenCapture.App.Overlay;

/// <summary>覆盖窗口内的自绘画布：把渲染与鼠标事件转发给所属 OverlayWindow。</summary>
internal sealed class OverlayView : FrameworkElement
{
    private readonly OverlayWindow _owner;

    public OverlayView(OverlayWindow owner)
    {
        _owner = owner;
        Focusable = true;
        FocusVisualStyle = null;
        ClipToBounds = true;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        _owner.RenderView(drawingContext);
    }

    protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters) =>
        new PointHitTestResult(this, hitTestParameters.HitPoint);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _owner.HandleMouseMove(e);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        _owner.HandleMouseLeftButtonDown(e);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        _owner.HandleMouseLeftButtonUp(e);
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonDown(e);
        _owner.HandleMouseRightButtonDown(e);
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        _owner.HandleLostMouseCapture();
    }
}
