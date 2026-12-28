namespace XhaiScreenCapture.Core.Selection;

/// <summary>
/// 覆盖层标注工具栏（v0.6 放大版）统一尺寸与最大宽度策略，单位均为 DIP（按显示器 DPI 由 WPF 自动缩放）：
/// - 按钮命中区 46×44 DIP（v0.5 为 32×30）；图标 26 DIP（原 18）、颜色块 20 DIP（原 14）；
/// - 文字标签字号 14 DIP、标签内边距 10/13 DIP；分隔线 2×26 DIP、圆角 16/10 DIP；
/// - 单行纯图标工具栏估算总宽 1152 DIP，最大宽度下限 1180 DIP（原 800）：常见 658 DIP 宽选区纯图标保持单行；
///   只有显示器可用宽度不足（或选区更宽）时才收紧/放宽上限，由 WrapPanel 自动换行且不溢出屏幕。
/// </summary>
public static class ToolbarLayout
{
    public const double ButtonHeightDip = 44;
    public const double ButtonMinWidthDip = 46;
    public const double ButtonHorizontalMarginDip = 2;
    public const double IconBaseSizeDip = 18;
    public const double IconSizeDip = 26;
    public const double ColorSwatchSizeDip = 20;
    public const double SeparatorWidthDip = 2;
    public const double SeparatorHeightDip = 26;
    public const double SeparatorHorizontalMarginDip = 7;
    public const double SeparatorVerticalMarginDip = 9;
    public const double PanelPaddingHorizontalDip = 10;
    public const double PanelPaddingVerticalDip = 7;
    public const double PanelCornerRadiusDip = 16;
    public const double ButtonCornerRadiusDip = 10;
    public const double LabelFontSizeDip = 14;
    public const double LabelMarginDip = 7;
    public const double LabelPaddingLeftDip = 10;
    public const double LabelPaddingRightDip = 13;
    public const double DefaultSwatchBorderDip = 1.0;
    public const double ActiveSwatchBorderDip = 2.0;

    /// <summary>工具栏按钮总数（工具 6 + 颜色 5 + 线宽 3 + 撤销/重做 2 + 保存/完成 2 + 长截图/贴图/提取文字 3）。</summary>
    public const int ButtonCount = 21;

    /// <summary>分隔组数量（工具/颜色/线宽/撤销重做/保存完成 之后各 1 个）。</summary>
    public const int SeparatorCount = 5;

    /// <summary>纯图标单行估算宽度（按钮含左右外边距 + 分隔线含左右间距 + 面板内边距 + 左右 1 DIP 边框）。</summary>
    public const double EstimatedIconsOnlyWidthDip =
        ButtonCount * (ButtonMinWidthDip + ButtonHorizontalMarginDip * 2)
        + SeparatorCount * (SeparatorWidthDip + SeparatorHorizontalMarginDip * 2)
        + PanelPaddingHorizontalDip * 2 + 2;

    /// <summary>工具栏最大宽度下限（原 800 DIP）：大于单行纯图标估算宽度，使常见 658 DIP 选区纯图标不换行。</summary>
    public const double MaxWidthFloorDip = 1180;

    /// <summary>显示器左右边缘安全边距与最小可用宽度。</summary>
    public const double ScreenEdgeMarginDip = 16;
    public const double MinAvailableWidthDip = 200;

    /// <summary>
    /// 计算工具栏最大宽度（DIP）：min(显示器可用宽度, max(选区宽, 1180))；
    /// 可用宽度不足时以显示器可用宽度为上限（WrapPanel 换行），确保不溢出屏幕。
    /// </summary>
    public static double ComputeMaxWidth(double monitorWidthDip, double selectionWidthDip)
    {
        double available = Math.Max(MinAvailableWidthDip, monitorWidthDip - ScreenEdgeMarginDip);
        return Math.Min(available, Math.Max(selectionWidthDip, MaxWidthFloorDip));
    }
}
