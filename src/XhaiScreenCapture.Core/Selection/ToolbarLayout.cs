namespace XhaiScreenCapture.Core.Selection;

/// <summary>工具栏逻辑分组标识（v0.10：换行以组为单位，组内按钮不可拆行）。</summary>
public enum ToolbarGroupId
{
    ToolShapes,
    ToolBrush,
    ToolText,
    ToolMosaic,
    Colors,
    Widths,
    History,
    Capture,
    Actions,
}

/// <summary>工具栏分组规格：按钮数、标签字符数（估算宽度）与所属分隔线。</summary>
public sealed record ToolbarGroupSpec(
    ToolbarGroupId Id,
    string Key,
    int ButtonCount,
    int LabelChars,
    bool HasSeparator);

/// <summary>分组在换行布局中的位置（Row 从 0 开始；分组宽度始终为整组宽度，不可拆分）。</summary>
public sealed record ToolbarGroupPlacement(ToolbarGroupId Id, string Key, double WidthDip, int Row);

/// <summary>工具栏分组换行结果：用于纯逻辑单测与与 WPF 实际布局核对。</summary>
public sealed record ToolbarWrapResult(
    IReadOnlyList<ToolbarGroupPlacement> Groups,
    IReadOnlyList<double> RowWidthsDip,
    int RowCount,
    double ToolbarMaxWidthDip,
    double InnerWidthDip,
    double WrapWidthDip,
    double ActionsWidthDip,
    double MainContentWidthDip,
    double FullContentWidthDip,
    double HeightDip)
{
    public ToolbarGroupPlacement GetGroup(ToolbarGroupId id) => Groups.First(group => group.Id == id);

    public int RowOf(ToolbarGroupId id) => GetGroup(id).Row;
}

/// <summary>
/// 覆盖层标注工具栏统一尺寸与最大宽度策略，单位均为 DIP（按显示器 DPI 由 WPF 自动缩放）：
/// - v0.6 放大版：按钮命中区 46×44 DIP；图标 26 DIP、颜色块 20 DIP、文字标签 14 DIP、标签内边距 10/13 DIP、
///   分隔线 2×26 DIP、面板圆角 16/10 DIP；
/// - v0.8：新增 5 个按钮（区域马赛克、序号、直线、高亮、取消）后共 26 个按钮；保存/完成/取消作为一组置于工具栏右下侧；
///   含操作组 1 条分隔线共 5 条分隔线；默认显示「图标 + 中文名」；最大宽度下限 1460 DIP；
/// - v0.10：外层 WrapPanel 以逻辑组（子 StackPanel，内部不换行）为单位换行，换行只发生在组与组之间；
///   颜色组（红/黄/绿/蓝/白 5 色）始终整组位于同一行；工具拆为形状/画笔高亮/序号文字/马赛克四个不可拆子组，
///   分隔线归属前一个分组（操作组单独持有其左侧分隔线）。658×216 与 860 选区在 2560×1440 @100% 下默认标签模式
///   稳定为 2 行（第 1 行 10 个工具，第 2 行颜色/线宽/撤销重做/捕获扩展），纯图标模式仍为单行（1402 DIP）。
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

    // ------------------------------------------------------------------ v0.10 分组换行模型

    /// <summary>主工具栏 8 个不可拆分组（按真实创建顺序；操作组单独固定在右下侧）。</summary>
    public static IReadOnlyList<ToolbarGroupSpec> MainGroups { get; } = Array.AsReadOnly(new[]
    {
        new ToolbarGroupSpec(ToolbarGroupId.ToolShapes, "tool-shapes", 4, 8, HasSeparator: false),
        new ToolbarGroupSpec(ToolbarGroupId.ToolBrush, "tool-brush", 2, 4, HasSeparator: false),
        new ToolbarGroupSpec(ToolbarGroupId.ToolText, "tool-text", 2, 4, HasSeparator: false),
        new ToolbarGroupSpec(ToolbarGroupId.ToolMosaic, "tool-mosaic", 2, 7, HasSeparator: true),
        new ToolbarGroupSpec(ToolbarGroupId.Colors, "colors", 5, 5, HasSeparator: true),
        new ToolbarGroupSpec(ToolbarGroupId.Widths, "widths", 3, 3, HasSeparator: true),
        new ToolbarGroupSpec(ToolbarGroupId.History, "history", 2, 4, HasSeparator: true),
        new ToolbarGroupSpec(ToolbarGroupId.Capture, "capture", 3, 9, HasSeparator: false),
    });

    /// <summary>保存/完成/取消操作组（含其左侧分隔线，固定在工具栏右下侧）。</summary>
    public static ToolbarGroupSpec ActionGroup { get; } =
        new(ToolbarGroupId.Actions, "actions", 3, 6, HasSeparator: true);

    /// <summary>主工具栏 8 组标签字符总数（4×2 + 2×2 + 2×2 + 3+4 + 5 + 3 + 2×2 + 3+2+4 = 44；操作组 6 字，全部共 50）。</summary>
    public const int MainLabelCharsTotal = 44;

    /// <summary>全部 9 组（主工具栏 8 组 + 操作组）标签字符总数：50。</summary>
    public const int GroupedLabelCharsTotal = 50;

    /// <summary>工具栏单个按钮在分组估算中的宽度（含左右外边距）：标签模式 60 DIP、纯图标 50 DIP。</summary>
    public static double ButtonSlotWidthDip(bool showLabels) =>
        showLabels
            ? LabelButtonBaseWidthDip + ButtonHorizontalMarginDip * 2
            : ButtonMinWidthDip + ButtonHorizontalMarginDip * 2;

    /// <summary>单条分隔线占用宽度（含左右外边距）：2 + 7×2 = 16 DIP。</summary>
    public const double SeparatorSlotWidthDip = SeparatorWidthDip + SeparatorHorizontalMarginDip * 2;

    /// <summary>按分组估算单组宽度（整组宽度；HasSeparator 时包含该组分隔线）。</summary>
    public static double GroupWidthDip(ToolbarGroupSpec group, bool showLabels)
    {
        ArgumentNullException.ThrowIfNull(group);
        double width = group.ButtonCount * ButtonSlotWidthDip(showLabels);
        if (showLabels)
        {
            width += group.LabelChars * LabelFontSizeDip;
        }

        if (group.HasSeparator)
        {
            width += SeparatorSlotWidthDip;
        }

        return width;
    }

    /// <summary>按真实按钮/标签分组合计的整行总内容宽度（含面板内边距与左右边框）：纯图标 1402 DIP（与单行估算一致）、标签 2362 DIP。</summary>
    public static double EstimatedGroupedWidthDip(bool showLabels)
    {
        double buttons = ButtonCount * ButtonSlotWidthDip(showLabels);
        double labelChars = MainGroups.Concat(new[] { ActionGroup }).Sum(group => group.LabelChars);
        double labels = showLabels ? labelChars * LabelFontSizeDip : 0;
        double separators = SeparatorCount * SeparatorSlotWidthDip;
        return buttons + labels + separators + PanelPaddingHorizontalDip * 2 + 2;
    }

    /// <summary>
    /// 计算分组换行布局：工具栏按 maxWidth 固定宽度，内层可用宽度扣除左右边框 2 DIP、面板内边距 20 DIP 与
    /// 右侧操作组宽度后作为主 WrapPanel 换行宽度；主工具栏组按顺序整组放入当前行，放不下则整组换到下一行，
    /// 任何分组内部绝不会被拆开。行高 = 行数 × 44 + 上下内边距 14 + 边框 2。
    /// </summary>
    public static ToolbarWrapResult ComputeLayout(double toolbarMaxWidthDip, bool showLabels)
    {
        double maxWidth = Math.Max(0, toolbarMaxWidthDip);
        double innerWidth = Math.Max(0, maxWidth - 2 - PanelPaddingHorizontalDip * 2);
        double actionsWidth = GroupWidthDip(ActionGroup, showLabels);
        double wrapWidth = Math.Max(0, innerWidth - actionsWidth);

        var placements = new List<ToolbarGroupPlacement>(MainGroups.Count);
        var rowWidths = new List<double>();
        int row = 0;
        double rowWidth = 0;
        foreach (ToolbarGroupSpec group in MainGroups)
        {
            double width = GroupWidthDip(group, showLabels);
            if (rowWidth > 0 && rowWidth + width > wrapWidth + 0.0001)
            {
                rowWidths.Add(rowWidth);
                row++;
                rowWidth = 0;
            }

            placements.Add(new ToolbarGroupPlacement(group.Id, group.Key, width, row));
            rowWidth += width;
        }

        rowWidths.Add(rowWidth);
        int rowCount = row + 1;
        double mainContentWidth = MainGroups.Sum(group => GroupWidthDip(group, showLabels));
        double height = rowCount * ButtonHeightDip + PanelPaddingVerticalDip * 2 + 2;
        return new ToolbarWrapResult(
            placements.AsReadOnly(),
            rowWidths.AsReadOnly(),
            rowCount,
            maxWidth,
            innerWidth,
            wrapWidth,
            actionsWidth,
            mainContentWidth,
            mainContentWidth + actionsWidth,
            height);
    }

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
