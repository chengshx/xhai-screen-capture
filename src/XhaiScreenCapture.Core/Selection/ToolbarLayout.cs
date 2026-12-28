namespace XhaiScreenCapture.Core.Selection;

/// <summary>
/// 覆盖层标注工具栏统一尺寸与最大宽度策略，单位均为 DIP（按显示器 DPI 由 WPF 自动缩放）：
/// - v0.6 放大版：按钮命中区 46×44 DIP；图标 26 DIP、颜色块 20 DIP、文字标签 14 DIP、标签内边距 10/13 DIP、
///   分隔线 2×26 DIP、面板圆角 16/10 DIP；
/// - v0.8：新增 5 个按钮（区域马赛克、序号、直线、高亮、取消）后共 26 个按钮；保存/完成/取消作为一组置于工具栏右下侧，
///   主工具栏 23 个按钮自动换行；含操作组 1 条分隔线共 5 条分隔线；默认显示「图标 + 中文名」，
///   纯图标估算 1418 DIP、带标签估算约 2392 DIP；最大宽度下限提高到 1460 DIP（纯图标可单行，658 宽选区默认标签模式
///   在 2560×1440 下自然换行为 2 行左右），显示器可用宽度不足时仍收紧到可用宽度且不溢出屏幕。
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

    /// <summary>工具栏按钮总数（工具 10 + 颜色 5 + 线宽 3 + 撤销/重做 2 + 保存/完成 2 + 长截图/贴图/提取文字 3 + 取消 1）。</summary>
    public const int ButtonCount = 26;

    /// <summary>分隔组数量（主工具栏：工具/颜色/线宽/撤销重做/长截图贴图OCR 之间共 4 个 + 保存/完成/取消操作组左侧 1 个）。</summary>
    public const int SeparatorCount = 5;

    /// <summary>v0.8 起工具栏默认显示中文文字标签（图标 + 中文名）。</summary>
    public const bool DefaultLabels = true;

    /// <summary>带标签按钮的基础宽度估算（图标 26 + 标签间距 7 + 左右内边距 10/13，不含文字与左右外边距）。</summary>
    public const double LabelButtonBaseWidthDip = IconSizeDip + LabelMarginDip + LabelPaddingLeftDip + LabelPaddingRightDip;

    /// <summary>全部 26 个按钮的标签字符总数估算（工具 24 + 颜色 5 + 线宽 3 + 撤销/重做 4 + 保存/完成 4 + 长截图/贴图/OCR 9 + 取消 2）。</summary>
    public const int EstimatedLabelCharsTotal = 51;

    /// <summary>纯图标单行估算宽度（按钮含左右外边距 + 分隔线含左右间距 + 面板内边距 + 左右 1 DIP 边框）。</summary>
    public const double EstimatedIconsOnlyWidthDip =
        ButtonCount * (ButtonMinWidthDip + ButtonHorizontalMarginDip * 2)
        + SeparatorCount * (SeparatorWidthDip + SeparatorHorizontalMarginDip * 2)
        + PanelPaddingHorizontalDip * 2 + 2;

    /// <summary>带中文标签单行估算宽度（按每字 14 DIP 估算）：2376 DIP（操作组固定右侧后仍超过 1460 下限，自然换行 2 行）。</summary>
    public const double EstimatedLabelsWidthDip =
        ButtonCount * (LabelButtonBaseWidthDip + ButtonHorizontalMarginDip * 2)
        + EstimatedLabelCharsTotal * LabelFontSizeDip
        + SeparatorCount * (SeparatorWidthDip + SeparatorHorizontalMarginDip * 2)
        + PanelPaddingHorizontalDip * 2 + 2;

    /// <summary>
    /// 工具栏最大宽度下限（v0.8：1180 → 1460 DIP）：略大于纯图标单行估算 1418 DIP，使 658 选区关闭标签时可单行；
    /// 默认标签模式 2392 DIP 超过该下限，会在 1460 DIP 内自然换行为 2 行左右，仍然居中/夹紧不溢出屏幕。
    /// </summary>
    public const double MaxWidthFloorDip = 1460;

    /// <summary>显示器左右边缘安全边距与最小可用宽度。</summary>
    public const double ScreenEdgeMarginDip = 16;
    public const double MinAvailableWidthDip = 200;

    /// <summary>
    /// 计算工具栏最大宽度（DIP）：min(显示器可用宽度, max(选区宽, 1460))；
    /// 可用宽度不足时以显示器可用宽度为上限（WrapPanel 换行），确保不溢出屏幕。
    /// </summary>
    public static double ComputeMaxWidth(double monitorWidthDip, double selectionWidthDip)
    {
        double available = Math.Max(MinAvailableWidthDip, monitorWidthDip - ScreenEdgeMarginDip);
        return Math.Min(available, Math.Max(selectionWidthDip, MaxWidthFloorDip));
    }
}
