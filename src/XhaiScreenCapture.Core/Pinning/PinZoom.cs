using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Pinning;

/// <summary>一次滚轮缩放后的贴图物理矩形与缩放倍数；Changed=false 表示已在上下限、未变化。</summary>
public readonly record struct PinZoomResult(PixelRect Bounds, double Zoom, bool Changed);

/// <summary>
/// 贴图窗口缩放/透明度纯数学：
/// - 范围 10%–800%，步进 10%；
/// - 以鼠标位置为锚点：缩放前后鼠标下的图像内容点保持不动；
/// - 只改变显示用的物理矩形，贴图原始位图分辨率不变（复制/另存为仍输出原始像素）。
/// </summary>
public static class PinZoom
{
    public const double MinZoom = 0.10;
    public const double MaxZoom = 8.0;
    public const double DefaultZoomStep = 0.10;

    public const double MinOpacity = 0.30;
    public const double DefaultOpacity = 1.0;
    public const double OpacityStep = 0.10;

    /// <summary>100% 缩放时的窗口物理尺寸：宽高与图像像素尺寸相同（选区物理像素）。</summary>
    public static PixelRect InitialBounds(PixelRect selection)
    {
        if (selection.Width <= 0 || selection.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(selection), "贴图选区尺寸必须大于 0。");
        }

        return selection;
    }

    /// <summary>给定原始图像像素尺寸与缩放倍数，计算显示物理像素尺寸（四舍五入，至少 1px）。</summary>
    public static (int Width, int Height) ComputePixelSize(int imageWidth, int imageHeight, double zoom)
    {
        if (imageWidth <= 0 || imageHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(imageWidth), "图像尺寸必须大于 0。");
        }

        double clamped = Math.Clamp(zoom, MinZoom, MaxZoom);
        int w = Math.Max(1, (int)Math.Round(imageWidth * clamped, MidpointRounding.AwayFromZero));
        int h = Math.Max(1, (int)Math.Round(imageHeight * clamped, MidpointRounding.AwayFromZero));
        return (w, h);
    }

    /// <summary>
    /// 处理一次滚轮事件（wheelDelta &gt; 0 放大，&lt; 0 缩小）。anchor 为全局物理像素的光标位置；
    /// 缩放以 anchor 下的图像内容点为锚点，结果越界时夹在 10%–800%。
    /// </summary>
    public static PinZoomResult ZoomAt(
        PixelRect bounds,
        int imageWidth,
        int imageHeight,
        double currentZoom,
        int wheelDelta,
        PixelPoint anchor,
        double step = DefaultZoomStep)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bounds), "贴图窗口尺寸必须大于 0。");
        }

        if (imageWidth <= 0 || imageHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(imageWidth), "图像尺寸必须大于 0。");
        }

        if (step <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(step), "缩放步进必须大于 0。");
        }

        if (wheelDelta == 0)
        {
            return new PinZoomResult(bounds, currentZoom, false);
        }

        double direction = wheelDelta > 0 ? 1.0 : -1.0;
        double nextZoom = Math.Clamp((Math.Round(currentZoom / step, 6) + direction) * step, MinZoom, MaxZoom);
        nextZoom = Math.Round(nextZoom, 6);

        if (Math.Abs(nextZoom - currentZoom) < 1e-9)
        {
            return new PinZoomResult(bounds, currentZoom, false);
        }

        (int newWidth, int newHeight) = ComputePixelSize(imageWidth, imageHeight, nextZoom);

        // 锚点在窗口内的相对位置（0..1）；缩放后保持该相对位置仍位于 anchor 处。
        double fractionX = Math.Clamp((anchor.X - bounds.X) / (double)bounds.Width, 0.0, 1.0);
        double fractionY = Math.Clamp((anchor.Y - bounds.Y) / (double)bounds.Height, 0.0, 1.0);
        int newX = anchor.X - (int)Math.Round(fractionX * newWidth, MidpointRounding.AwayFromZero);
        int newY = anchor.Y - (int)Math.Round(fractionY * newHeight, MidpointRounding.AwayFromZero);

        return new PinZoomResult(new PixelRect(newX, newY, newWidth, newHeight), nextZoom, true);
    }

    /// <summary>Ctrl+滚轮调整不透明度：上滚更不透明，下滚更透明，范围 30%–100%，步进 10%。</summary>
    public static (double Opacity, bool Changed) AdjustOpacity(double currentOpacity, int wheelDelta, double step = OpacityStep)
    {
        if (step <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(step), "透明度步进必须大于 0。");
        }

        double clampedCurrent = Math.Clamp(currentOpacity, MinOpacity, DefaultOpacity);
        if (wheelDelta == 0)
        {
            return (clampedCurrent, false);
        }

        double direction = wheelDelta > 0 ? 1.0 : -1.0;
        double next = Math.Clamp((Math.Round(clampedCurrent / step, 6) + direction) * step, MinOpacity, DefaultOpacity);
        next = Math.Round(next, 6);
        return (next, Math.Abs(next - clampedCurrent) > 1e-9);
    }
}
