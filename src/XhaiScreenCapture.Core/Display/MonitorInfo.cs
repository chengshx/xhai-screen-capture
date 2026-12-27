using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Display;

/// <summary>单个显示器的物理像素几何与 DPI 信息。</summary>
public sealed record MonitorInfo(
    string DeviceName,
    PixelRect Bounds,
    PixelRect WorkArea,
    uint DpiX,
    uint DpiY,
    bool IsPrimary)
{
    /// <summary>水平缩放比例（96 DPI = 1.0）。</summary>
    public double ScaleX => DpiX / 96.0;

    /// <summary>垂直缩放比例（96 DPI = 1.0）。</summary>
    public double ScaleY => DpiY / 96.0;
}
