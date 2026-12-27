namespace XhaiScreenCapture.Core.Geometry;

/// <summary>WPF 设备无关单位（DIP）坐标，按所在显示器缩放比例由物理像素换算得到。</summary>
public readonly record struct DipPoint(double X, double Y);
