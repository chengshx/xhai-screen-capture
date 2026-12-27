namespace XhaiScreenCapture.Core.Magnifier;

/// <summary>放大镜尺寸基准（DIP）。</summary>
public static class MagnifierMetrics
{
    /// <summary>采样半径：7 → 15×15 物理像素。</summary>
    public const int SampleRadius = 7;

    public const int SampleSize = SampleRadius * 2 + 1;

    /// <summary>单个放大像素格边长（DIP）：15 格 → 165 DIP 方块（约 150–200 DIP）。</summary>
    public const double CellDip = 11.0;

    public const double GridSizeDip = SampleSize * CellDip;

    public const double PanelPaddingDip = 7.0;

    public const double GridInfoGapDip = 6.0;

    /// <summary>信息区高度：坐标、色值、提示/反馈三行。</summary>
    public const double InfoHeightDip = 52.0;

    public const double PanelWidthDip = GridSizeDip + PanelPaddingDip * 2;

    public const double PanelHeightDip = PanelPaddingDip + GridSizeDip + GridInfoGapDip + InfoHeightDip + PanelPaddingDip;

    /// <summary>放大镜与光标的默认偏移（DIP）：默认出现在光标右上方。</summary>
    public const double CursorOffsetDip = 20.0;

    public const double EdgeMarginDip = 8.0;

    public const double InfoFontSizeDip = 11.5;

    public const double InfoLineHeightDip = 16.5;

    public const double GridLineDip = 0.5;

    public const double CenterHighlightDip = 2.0;
}

/// <summary>放大镜面板在覆盖窗口内的 DIP 位置；Left/Top 为面板左上角，GridLeft/GridTop 为采样网格左上角。</summary>
public readonly record struct MagnifierPlacement(
    double LeftDip,
    double TopDip,
    double GridLeftDip,
    double GridTopDip,
    bool FlippedX,
    bool FlippedY);

/// <summary>
/// 放大镜定位：默认在光标右上方；靠近屏幕上边缘时翻到下方，靠近右边缘时翻到左侧，
/// 最后夹紧到窗口内，保证面板完整可见、不随光标移出屏幕。
/// </summary>
public static class MagnifierLayout
{
    public static MagnifierPlacement Compute(
        double cursorXDip,
        double cursorYDip,
        double viewportWidthDip,
        double viewportHeightDip,
        double offsetDip = MagnifierMetrics.CursorOffsetDip,
        double marginDip = MagnifierMetrics.EdgeMarginDip)
    {
        if (double.IsNaN(cursorXDip) || double.IsNaN(cursorYDip) || double.IsNaN(viewportWidthDip) || double.IsNaN(viewportHeightDip))
        {
            throw new ArgumentException("放大镜定位参数不能为 NaN。");
        }

        const double panelW = MagnifierMetrics.PanelWidthDip;
        const double panelH = MagnifierMetrics.PanelHeightDip;
        double offset = Math.Max(0, offsetDip);
        double margin = Math.Max(0, marginDip);

        // 水平：默认光标右侧；放不下则翻到左侧。
        double x = cursorXDip + offset;
        bool flippedX = false;
        if (x + panelW > viewportWidthDip - margin)
        {
            x = cursorXDip - offset - panelW;
            flippedX = true;
        }

        double maxX = viewportWidthDip - panelW - margin;
        x = maxX < margin ? margin : Math.Clamp(x, margin, maxX);

        // 垂直：默认光标上方；放不下（靠近屏幕上边缘）则翻到下方。
        double y = cursorYDip - offset - panelH;
        bool flippedY = false;
        if (y < margin)
        {
            y = cursorYDip + offset;
            flippedY = true;
        }

        double maxY = viewportHeightDip - panelH - margin;
        y = maxY < margin ? margin : Math.Clamp(y, margin, maxY);

        return new MagnifierPlacement(
            x,
            y,
            x + MagnifierMetrics.PanelPaddingDip,
            y + MagnifierMetrics.PanelPaddingDip,
            flippedX,
            flippedY);
    }
}
