namespace XhaiScreenCapture.Core.Selection;

/// <summary>工具栏逻辑分组标识（v0.10：换行以组为单位，组内按钮不可拆行；v0.11 增加两行锚定布局）。</summary>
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

/// <summary>
/// 分组在工具栏内容区内的位置（内容区坐标，单位 DIP；Row 从 0 开始，XDip 从左侧内容边缘起算）。
/// 分组宽度始终为整组宽度，不可拆分；右侧锚定分组的 XDip 满足 XDip + WidthDip = InnerWidthDip。
/// </summary>
public sealed record ToolbarGroupPlacement(
    ToolbarGroupId Id,
    string Key,
    double WidthDip,
    int Row,
    double XDip);

/// <summary>
/// 工具栏分组布局结果：用于纯逻辑单测与 WPF 实际布局核对。
/// ToolbarMaxWidthDip 为传入的最大可用宽（如 1460）；ToolbarWidthDip 为实际工具栏宽（默认标签两行时按内容收缩为
/// max(两行自然内容宽)+边框内边距，约 1266 DIP 模型/约 1306 DIP 实测；纯图标与窄屏回退保持最大可用宽）。
/// InnerWidthDip 为实际内容区宽（ToolbarWidthDip - 22）。RowWidthsDip 为每行全部分组（含操作组）宽度之和；
/// WrapWidthDip 在流式回退时为左侧流换行宽度、在两行布局时为 InnerWidthDip。
/// </summary>
public sealed record ToolbarWrapResult(
    IReadOnlyList<ToolbarGroupPlacement> Groups,
    IReadOnlyList<double> RowWidthsDip,
    int RowCount,
    double ToolbarMaxWidthDip,
    double ToolbarWidthDip,
    double InnerWidthDip,
    double WrapWidthDip,
    double ActionsWidthDip,
    double MainContentWidthDip,
    double FullContentWidthDip,
    double HeightDip,
    bool IsTwoRowLayout)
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
/// - v0.10：逻辑组（子 StackPanel，内部不换行）为单位换行，颜色组 5 色始终整组同一行；工具拆为 4 个不可拆子组；
/// - v0.11：默认标签模式在 1460 DIP 下为两行锚定布局——第 1 行：工具子组左对齐 + 捕获扩展组（长截图/贴图/提取文字）
///   右对齐；第 2 行：颜色/线宽/撤销重做左对齐 + 操作组（保存/完成/取消）右对齐；两行之间垂直间距 8 DIP
///   （总高 44×2 + 8 + 上下内边距 14 + 边框 2 = 112 DIP）；纯图标模式保持单行（60 DIP，1402 DIP 估算）顺序不变；
///   窄于两行所需宽度（工具+捕获扩展超出内容宽度）时回退为按组流式换行（标签模式顺序：工具子组→捕获扩展→颜色→线宽→
///   撤销重做，捕获扩展放不下第一行右侧即以整组出现在下一行；操作组固定在最后一行右侧），行间距同样为 8 DIP。
/// - v0.24（最终版）：修复默认标签两行第二行 space-between 均布造成的组间大留白——不做任何 space-between 均布；
///   第 1 行 = 11 个工具 + 分隔线 + 长截图/贴图/提取文字/自动打码/识别二维码，从左到右紧挨排列（不贴右端）；
///   第 2 行左侧 = 红黄绿蓝白 | 细中粗 | 撤销/重做，从左到右紧挨排列；「保存/完成/取消」操作组默认右对齐，
///   贴第二行右端（与第一行右端对齐）；左侧组与操作组之间的空白保留（供后续功能逐步填充）。
///   工具栏宽度 = 两行中较宽者（第 1 行）的内容宽 + 边框内边距（模型 1578 + 22 = 1600 DIP / 实测约 1646 DIP）。
///   纯图标单行顺序/宽度保持 v0.17 不变。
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

    /// <summary>工具栏按钮总数（v0.24：工具 11 + 颜色 6（5 色 + 自定义）+ 线宽 3 + 撤销/重做 2 + 保存/完成 2 + 长截图/贴图/提取文字/自动打码/识别二维码 5 + 取消 1 = 30）。</summary>
    public const int ButtonCount = 30;

    /// <summary>分隔组数量（主工具栏：工具/颜色/线宽/撤销重做/捕获扩展组之间共 4 个 + 保存/完成/取消操作组左侧 1 个）。</summary>
    public const int SeparatorCount = 5;

    /// <summary>v0.8 起工具栏默认显示中文文字标签（图标 + 中文名）。</summary>
    public const bool DefaultLabels = true;

    /// <summary>带标签按钮的基础宽度估算（图标 26 + 标签间距 7 + 左右内边距 10/13，不含文字与左右外边距）。</summary>
    public const double LabelButtonBaseWidthDip = IconSizeDip + LabelMarginDip + LabelPaddingLeftDip + LabelPaddingRightDip;

    /// <summary>全部 30 个按钮的标签字符总数估算（v0.17 为 62；v0.24 颜色组新增「自定义」3 字 → 65）。</summary>
    public const int EstimatedLabelCharsTotal = 65;

    /// <summary>纯图标单行估算宽度（按钮含左右外边距 + 分隔线含左右间距 + 面板内边距 + 左右 1 DIP 边框）。</summary>
    public const double EstimatedIconsOnlyWidthDip =
        ButtonCount * (ButtonMinWidthDip + ButtonHorizontalMarginDip * 2)
        + SeparatorCount * (SeparatorWidthDip + SeparatorHorizontalMarginDip * 2)
        + PanelPaddingHorizontalDip * 2 + 2;

    /// <summary>带中文标签单行估算宽度（按每字 14 DIP 估算）：v0.24 为 2812 DIP（30 按钮 + 65 字 + 5 分隔线；仍超过 1680 下限，自然换行 2 行）。</summary>
    public const double EstimatedLabelsWidthDip =
        ButtonCount * (LabelButtonBaseWidthDip + ButtonHorizontalMarginDip * 2)
        + EstimatedLabelCharsTotal * LabelFontSizeDip
        + SeparatorCount * (SeparatorWidthDip + SeparatorHorizontalMarginDip * 2)
        + PanelPaddingHorizontalDip * 2 + 2;

    /// <summary>
    /// 工具栏最大宽度下限（v0.17：1520 → 1680 DIP；v0.24 纯图标单行 30 按钮估算 1602 DIP 仍 <= 1680）：大于纯图标单行估算 1602 DIP（30 按钮 + 5 分隔线），
    /// 也大于标签两行自然内容宽 1578 DIP + 22 边框 = 1600 DIP（含捕获扩展 5 按钮 552）及 WPF 实际文本宽度约 1644 DIP，
    /// 使 658 选区关闭标签时可单行、默认标签模式在 1680 DIP 内自然换行为两行（收纳为约 1644 DIP）且不溢出屏幕。
    /// </summary>
    public const double MaxWidthFloorDip = 1680;

    /// <summary>显示器左右边缘安全边距与最小可用宽度。</summary>
    public const double ScreenEdgeMarginDip = 16;
    public const double MinAvailableWidthDip = 200;

    /// <summary>工具栏左右边框与内边距合计：边框 1×2 + 内边距 10×2 = 22 DIP。</summary>
    public const double ChromeHorizontalWidthDip = 2 + PanelPaddingHorizontalDip * 2;

    /// <summary>v0.11 多行之间的垂直间距（DIP）：两行标签工具栏总高 44×2 + 8 + 14 + 2 = 112 DIP。</summary>
    public const double RowGapDip = 8;

    /// <summary>按行数计算工具栏总高度：行高 44×行数 + 行间距 8×(行数-1) + 上下内边距 14 + 边框 2（1 行 60、2 行 112、3 行 164）。</summary>
    public static double ComputeHeightDip(int rowCount) =>
        rowCount <= 0
            ? 0
            : rowCount * ButtonHeightDip + (rowCount - 1) * RowGapDip + PanelPaddingVerticalDip * 2 + 2;

    // ------------------------------------------------------------------ v0.10 分组换行模型

    /// <summary>主工具栏 8 个不可拆分组（按真实创建顺序；操作组单独位于第二行尾部）。</summary>
    public static IReadOnlyList<ToolbarGroupSpec> MainGroups { get; } = Array.AsReadOnly(new[]
    {
        new ToolbarGroupSpec(ToolbarGroupId.ToolShapes, "tool-shapes", 5, 10, HasSeparator: false),
        new ToolbarGroupSpec(ToolbarGroupId.ToolBrush, "tool-brush", 2, 4, HasSeparator: false),
        new ToolbarGroupSpec(ToolbarGroupId.ToolText, "tool-text", 2, 4, HasSeparator: false),
        new ToolbarGroupSpec(ToolbarGroupId.ToolMosaic, "tool-mosaic", 2, 7, HasSeparator: true),
        new ToolbarGroupSpec(ToolbarGroupId.Colors, "colors", 6, 8, HasSeparator: true),
        new ToolbarGroupSpec(ToolbarGroupId.Widths, "widths", 3, 3, HasSeparator: true),
        new ToolbarGroupSpec(ToolbarGroupId.History, "history", 2, 4, HasSeparator: true),
        new ToolbarGroupSpec(ToolbarGroupId.Capture, "capture", 5, 18, HasSeparator: false),
    });

    /// <summary>保存/完成/取消操作组（含其左侧分隔线，固定在工具栏右下侧）。</summary>
    public static ToolbarGroupSpec ActionGroup { get; } =
        new(ToolbarGroupId.Actions, "actions", 3, 6, HasSeparator: true);

    /// <summary>主工具栏 8 组标签字符总数（v0.17 为 55；v0.24 颜色组 5→8（新增「自定义」3 字）→ 58；操作组 6 字，全部共 64）。</summary>
    public const int MainLabelCharsTotal = 58;

    /// <summary>全部 9 组（主工具栏 8 组 + 操作组）标签字符总数：64。</summary>
    public const int GroupedLabelCharsTotal = 64;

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

    /// <summary>按真实按钮/标签分组合计的整行总内容宽度（含面板内边距与左右边框）：v0.17 纯图标 1552 DIP（与单行估算一致）、标签 2696 DIP。</summary>
    public static double EstimatedGroupedWidthDip(bool showLabels)
    {
        double buttons = ButtonCount * ButtonSlotWidthDip(showLabels);
        double labelChars = MainGroups.Concat(new[] { ActionGroup }).Sum(group => group.LabelChars);
        double labels = showLabels ? labelChars * LabelFontSizeDip : 0;
        double separators = SeparatorCount * SeparatorSlotWidthDip;
        return buttons + labels + separators + PanelPaddingHorizontalDip * 2 + 2;
    }

    /// <summary>
    /// 计算分组布局（v0.24）：
    /// - 标签模式且最大可用内容宽度足以同时容纳两行时，使用两行布局且工具栏宽度按内容收缩到
    ///   max(第 1 行自然宽, 第 2 行自然宽) + 边框内边距（模型 1578 + 22 = 1600）：
    ///   第 1 行：11 个工具子组 + 捕获扩展组（长截图/贴图/提取文字/自动打码/识别二维码）紧挨工具组从左到右排列（不贴右端）；
    ///   第 2 行左侧：颜色/线宽/撤销重做按正常组间距紧挨着从左到右排列；「保存/完成/取消」操作组默认右对齐贴第二行右端
    ///   （与第一行右端对齐），左侧组与操作组之间的空白保留。两行之间间距 RowGapDip=8；分组永不拆开。
    /// - 否则（纯图标模式或窄宽度回退）：工具栏保持最大可用宽，按组流式装箱（标签顺序为工具子组→捕获扩展→颜色→
    ///   线宽→撤销重做；纯图标顺序保持 v0.10/v0.17：工具→颜色→线宽→撤销重做→捕获扩展），操作组固定最后一行右侧。
    /// - 高度 = 行数×44 + (行数-1)×8 + 上下内边距 14 + 边框 2（单行 60、两行 112）。
    /// </summary>
    public static ToolbarWrapResult ComputeLayout(double toolbarMaxWidthDip, bool showLabels)
    {
        double maxWidth = Math.Max(0, toolbarMaxWidthDip);
        double maxInnerWidth = Math.Max(0, maxWidth - ChromeHorizontalWidthDip);
        double actionsWidth = GroupWidthDip(ActionGroup, showLabels);
        var specs = MainGroups.ToDictionary(group => group.Id);

        double WidthOf(ToolbarGroupId id) => GroupWidthDip(specs[id], showLabels);
        string KeyOf(ToolbarGroupId id) => specs[id].Key;

        double toolsWidth = WidthOf(ToolbarGroupId.ToolShapes) + WidthOf(ToolbarGroupId.ToolBrush)
            + WidthOf(ToolbarGroupId.ToolText) + WidthOf(ToolbarGroupId.ToolMosaic);
        double captureWidth = WidthOf(ToolbarGroupId.Capture);
        double row1NaturalWidth = toolsWidth + captureWidth;
        double secondLeftWidth = WidthOf(ToolbarGroupId.Colors) + WidthOf(ToolbarGroupId.Widths) + WidthOf(ToolbarGroupId.History);
        double row2NaturalWidth = secondLeftWidth + actionsWidth;
        double naturalContentWidth = Math.Max(row1NaturalWidth, row2NaturalWidth);

        bool twoRow = showLabels
            && maxInnerWidth + 0.0001 >= row1NaturalWidth
            && maxInnerWidth + 0.0001 >= row2NaturalWidth;

        double toolbarWidth;
        double innerWidth;
        var placements = new List<ToolbarGroupPlacement>(MainGroups.Count + 1);
        var rowWidths = new List<double>();
        double wrapWidth;
        if (twoRow)
        {
            // v0.12：工具栏按内容收缩（不再铺满 maxWidth）；保持边框/内边距不变。
            innerWidth = naturalContentWidth;
            toolbarWidth = Math.Min(maxWidth, innerWidth + ChromeHorizontalWidthDip);
            innerWidth = Math.Max(0, toolbarWidth - ChromeHorizontalWidthDip);
            wrapWidth = innerWidth;

            double x = 0;
            foreach (ToolbarGroupId id in new[]
            {
                ToolbarGroupId.ToolShapes, ToolbarGroupId.ToolBrush, ToolbarGroupId.ToolText, ToolbarGroupId.ToolMosaic,
            })
            {
                double width = WidthOf(id);
                placements.Add(new ToolbarGroupPlacement(id, KeyOf(id), width, 0, x));
                x += width;
            }

            // 第一行：捕获扩展组（长截图/贴图/提取文字/自动打码/识别二维码）紧接工具组从左到右排列（不贴右端）。
            placements.Add(new ToolbarGroupPlacement(
                ToolbarGroupId.Capture,
                KeyOf(ToolbarGroupId.Capture),
                captureWidth,
                0,
                toolsWidth));

            // 第二行左侧：颜色/线宽/撤销重做按正常组间距从左到右紧挨排列（不拉伸）；操作组默认右对齐贴第二行右端。
            x = 0;
            foreach (ToolbarGroupId id in new[] { ToolbarGroupId.Colors, ToolbarGroupId.Widths, ToolbarGroupId.History })
            {
                double width = WidthOf(id);
                placements.Add(new ToolbarGroupPlacement(id, KeyOf(id), width, 1, x));
                x += width;
            }

            placements.Add(new ToolbarGroupPlacement(
                ToolbarGroupId.Actions,
                ActionGroup.Key,
                actionsWidth,
                1,
                Math.Max(x, innerWidth - actionsWidth)));

            rowWidths.Add(row1NaturalWidth);
            rowWidths.Add(row2NaturalWidth);
        }
        else
        {
            toolbarWidth = maxWidth;
            innerWidth = maxInnerWidth;
            double leftWrap = Math.Max(0, innerWidth - actionsWidth);
            wrapWidth = leftWrap;
            ToolbarGroupId[] order = showLabels
                ? new[]
                {
                    ToolbarGroupId.ToolShapes, ToolbarGroupId.ToolBrush, ToolbarGroupId.ToolText, ToolbarGroupId.ToolMosaic,
                    ToolbarGroupId.Capture,
                    ToolbarGroupId.Colors, ToolbarGroupId.Widths, ToolbarGroupId.History,
                }
                : new[]
                {
                    ToolbarGroupId.ToolShapes, ToolbarGroupId.ToolBrush, ToolbarGroupId.ToolText, ToolbarGroupId.ToolMosaic,
                    ToolbarGroupId.Colors, ToolbarGroupId.Widths, ToolbarGroupId.History,
                    ToolbarGroupId.Capture,
                };

            int row = 0;
            double rowWidth = 0;
            double x = 0;
            foreach (ToolbarGroupId id in order)
            {
                double width = WidthOf(id);
                if (rowWidth > 0 && rowWidth + width > leftWrap + 0.0001)
                {
                    rowWidths.Add(rowWidth);
                    row++;
                    rowWidth = 0;
                    x = 0;
                }

                placements.Add(new ToolbarGroupPlacement(id, KeyOf(id), width, row, x));
                x += width;
                rowWidth += width;
            }

            placements.Add(new ToolbarGroupPlacement(
                ToolbarGroupId.Actions,
                ActionGroup.Key,
                actionsWidth,
                row,
                Math.Max(0, innerWidth - actionsWidth)));
            rowWidths.Add(rowWidth + actionsWidth);
        }

        int rowCount = rowWidths.Count;
        double mainContentWidth = MainGroups.Sum(group => GroupWidthDip(group, showLabels));
        double height = ComputeHeightDip(rowCount);
        return new ToolbarWrapResult(
            placements.AsReadOnly(),
            rowWidths.AsReadOnly(),
            rowCount,
            maxWidth,
            toolbarWidth,
            innerWidth,
            wrapWidth,
            actionsWidth,
            mainContentWidth,
            mainContentWidth + actionsWidth,
            height,
            twoRow);
    }

    /// <summary>
    /// 计算工具栏最大宽度（DIP）：min(显示器可用宽度, max(选区宽, 1680))；
    /// 可用宽度不足时以显示器可用宽度为上限（WrapPanel 换行），确保不溢出屏幕。
    /// </summary>
    public static double ComputeMaxWidth(double monitorWidthDip, double selectionWidthDip)
    {
        double available = Math.Max(MinAvailableWidthDip, monitorWidthDip - ScreenEdgeMarginDip);
        return Math.Min(available, Math.Max(selectionWidthDip, MaxWidthFloorDip));
    }
}
