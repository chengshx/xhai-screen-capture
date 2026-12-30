using System.Windows;
using XhaiScreenCapture.Core.Ui;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Selection;
using ShapePath = System.Windows.Shapes.Path;

namespace XhaiScreenCapture.App.Overlay;

/// <summary>
/// 选区工具栏（v0.6 放大版，v0.10 逻辑分组，v0.11 两行锚定，v0.12 宽度收缩，v0.24 两行左对齐紧挨排列 + 操作组右对齐）：矢量图标按钮（工具 / 5 色 / 3 档线宽 / 撤销 / 重做 / 保存 / 完成 / 长截图 / 贴图 / 提取文字 / 自动打码 / 识别二维码）。
/// - v0.6 按 ToolbarLayout 统一放大：按钮 46×44 DIP、图标 26 DIP、颜色块 20 DIP、标签字号 14 DIP、
///   分隔线 2×26 DIP、圆角 16/10 DIP、面板内边距 10/7 DIP（相对 v0.5 约 1.4 倍，便于触控/点击）；
/// - 默认显示中文标签（图标 + 中文名），设置开关 toolbarLabels 可切回仅图标 + ToolTip；
/// - v0.10：每个逻辑组是独立水平 StackPanel（组内绝不换行）：工具拆为 形状（矩形/椭圆/箭头/直线）、
///   画笔高亮（画笔/高亮）、序号文字（序号/文字）、马赛克（马赛克/区域马赛克）四个子组；颜色（5 色 + 自定义）、线宽（3 档）、
///   撤销重做、捕获扩展（长截图/贴图/提取文字）各自整组；分隔线归属前一组（工具末尾、颜色、线宽、撤销重做尾随），
///   操作组（保存/完成/取消）含自身左侧分隔线；
/// - v0.11：默认标签模式两行锚定布局——第 1 行工具 + 捕获扩展组；第 2 行颜色/线宽/撤销重做 + 操作组；
///   行间距 ToolbarLayout.RowGapDip=8 DIP（总高 112 DIP），纯图标单行不变，窄宽度按组流式回退；
/// - v0.12：默认标签两行时工具栏宽度按内容收缩（不再固定 1460 铺满；取两行自然宽较大者 + 边框内边距，实测约 1306 DIP），
///   第 1 行工具组与捕获扩展组仅隔正常分隔线（无大空洞）；v0.24 两行均改为从左到右紧挨排列（不做两端对齐/均布/
///   右对齐）：第 1 行 11 工具 + 长截图/贴图/提取文字/自动打码/识别二维码左对齐紧挨排列；第 2 行颜色/线宽/撤销重做
///   左对齐紧挨排列，保存/完成/取消操作组默认右对齐贴第二行右端（与第一行右端对齐），中间空白保留；
///   纯图标单行宽度/布局保持 v0.17 不变；窄可用宽度回退流式换行。
///   由内部 ToolbarPanel 测量实际分组宽度并按 Core 同构算法排布；
/// - 保留所有原有 AutomationProperties.Name 与点击/快捷键行为。
/// </summary>
internal sealed class ToolbarControl : Border
{
    // v0.8 深色浮层与风格 A 协调：仍为 #202020 面板 / #2B2B2B 表面 / #3A3A3A 细描边，强调改为蓝青渐变 #2563EB→#0EA5E9（白字）。
    private static readonly Brush PanelBackground = FrozenBrush(0xF2, 0x20, 0x20, 0x20);
    private static readonly Brush PanelBorder = FrozenBrush(0xFF, 0x3A, 0x3A, 0x3A);
    private static readonly Brush TextBrush = FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Brush AccentGradientBrush = CreateAccentGradient();
    private static readonly Brush AccentRingBrush = FrozenBrush(0xFF, 0x60, 0xA5, 0xFA);
    private static readonly Brush OnAccentBrush = FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Brush DangerBrush = FrozenBrush(0xFF, 0xFF, 0x99, 0xA4);
    private static readonly Brush HoverBrush = FrozenBrush(0x24, 0xFF, 0xFF, 0xFF);
    private static readonly Brush PressedBrush = FrozenBrush(0x36, 0xFF, 0xFF, 0xFF);
    private static readonly Brush SelectedSwatchBackground = FrozenBrush(0xFF, 0x2B, 0x2B, 0x2B);
    private static readonly Brush SeparatorBrush = FrozenBrush(0xFF, 0x3A, 0x3A, 0x3A);

    private static readonly ControlTemplate ButtonTemplate = BuildButtonTemplate(ToolbarLayout.ButtonCornerRadiusDip);

    private sealed class ButtonEntry
    {
        public required Button Button { get; init; }
        public required FrameworkElement Icon { get; init; }
        public TextBlock? Label { get; init; }
        public ToolTip? Tip { get; set; }
    }

    /// <summary>
    /// v0.24 工具栏分组排布面板（子项固定 9 组：0..3 工具子组、4 颜色、5 线宽、6 撤销重做、7 捕获扩展（长截图/贴图/提取文字/自动打码/识别二维码）、8 操作组）。
    /// 默认标签模式在两行可容纳时：工具栏宽度按内容收缩到 max(第 1 行自然宽, 第 2 行自然宽)（实测约 1646 DIP，即第 1 行），
    /// 第 1 行工具子组、捕获扩展组从左到右紧挨排列（不贴右端）；第 2 行左侧颜色/线宽/撤销重做从左到右紧挨排列，
    /// 操作组默认右对齐贴第二行右端（与第一行右端对齐），左侧组与操作组之间空白保留；两行间距 RowGapDip=8。纯图标或窄宽度时保持最大可用宽
    /// 并按组流式换行（标签：工具→捕获扩展→颜色→线宽→撤销重做；纯图标：保持原顺序，工具栏宽度/布局与 v0.17 一致），
    /// 操作组固定最后一行右侧；组内绝不换行。使用子项实际 DesiredSize 宽度计算（与 Core ToolbarLayout.ComputeLayout 同构），
    /// 确保字体/文字宽度变化下不重叠。
    /// </summary>
    private sealed class ToolbarPanel : Panel
    {
        private const int GroupCount = 9;
        private readonly Rect[] _rects = new Rect[GroupCount];

        public bool ShowLabels { get; set; } = true;

        protected override Size MeasureOverride(Size availableSize)
        {
            int count = InternalChildren.Count;
            for (int i = 0; i < count; i++)
            {
                InternalChildren[i].Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            }

            if (count != GroupCount)
            {
                double fallbackWidth = 0;
                double fallbackHeight = 0;
                for (int i = 0; i < count; i++)
                {
                    fallbackWidth += InternalChildren[i].DesiredSize.Width;
                    fallbackHeight = Math.Max(fallbackHeight, InternalChildren[i].DesiredSize.Height);
                }

                return new Size(fallbackWidth, fallbackHeight);
            }

            double[] widths = MeasureGroupWidths();
            bool infinite = double.IsInfinity(availableSize.Width);
            if (ShowLabels)
            {
                double row1Natural = widths[0] + widths[1] + widths[2] + widths[3] + widths[7];
                double row2Natural = widths[4] + widths[5] + widths[6] + widths[8];
                double naturalContentWidth = Math.Max(row1Natural, row2Natural);
                bool canTwoRow = infinite || availableSize.Width + 0.01 >= naturalContentWidth;
                if (canTwoRow)
                {
                    // v0.12：按内容收缩宽度（不再铺满 MaxWidth），两行内分别按自然/均布排布。
                    double height = ComputeRects(naturalContentWidth, widths);
                    return new Size(naturalContentWidth, height);
                }

                double fallbackWidth = Math.Max(0, availableSize.Width);
                double fallbackHeight = ComputeRects(fallbackWidth, widths);
                return new Size(fallbackWidth, fallbackHeight);
            }

            // 纯图标/窄宽度：保持 v0.11 行为（有限宽度时使用可用宽；流式按组换行，操作组最后一行最右）。
            double iconsWidth = infinite ? NaturalWidth(widths) : Math.Max(0, availableSize.Width);
            double iconsHeight = ComputeRects(iconsWidth, widths);
            return new Size(infinite ? MaxRight() : iconsWidth, iconsHeight);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (InternalChildren.Count != GroupCount)
            {
                double x = 0;
                for (int i = 0; i < InternalChildren.Count; i++)
                {
                    double childWidth = InternalChildren[i].DesiredSize.Width;
                    InternalChildren[i].Arrange(new Rect(x, 0, childWidth, InternalChildren[i].DesiredSize.Height));
                    x += childWidth;
                }

                return finalSize;
            }

            double[] widths = MeasureGroupWidths();
            ComputeRects(finalSize.Width, widths);
            for (int i = 0; i < GroupCount; i++)
            {
                InternalChildren[i].Arrange(_rects[i]);
            }

            return finalSize;
        }

        private double[] MeasureGroupWidths()
        {
            var widths = new double[GroupCount];
            for (int i = 0; i < GroupCount; i++)
            {
                widths[i] = InternalChildren[i].DesiredSize.Width;
            }

            return widths;
        }

        private double NaturalWidth(double[] widths)
        {
            if (ShowLabels)
            {
                double tools = widths[0] + widths[1] + widths[2] + widths[3];
                double secondLeft = widths[4] + widths[5] + widths[6];
                return Math.Max(tools + widths[7], secondLeft + widths[8]);
            }

            double total = 0;
            for (int i = 0; i < GroupCount; i++)
            {
                total += widths[i];
            }

            return total;
        }

        private double MaxRight()
        {
            double right = 0;
            for (int i = 0; i < GroupCount; i++)
            {
                right = Math.Max(right, _rects[i].Right);
            }

            return right;
        }

        private double ComputeRects(double width, double[] w)
        {
            double rowHeight = ToolbarLayout.ButtonHeightDip;
            double rowGap = ToolbarLayout.RowGapDip;

            if (ShowLabels)
            {
                double tools = w[0] + w[1] + w[2] + w[3];
                double capture = w[7];
                double secondLeft = w[4] + w[5] + w[6];
                double actions = w[8];
                bool twoRow = width + 0.01 >= tools + capture && width + 0.01 >= secondLeft + actions;
                if (twoRow)
                {
                    // 第 1 行：工具子组与捕获扩展组从左到右紧挨排列（不贴右端）。
                    double x = 0;
                    for (int i = 0; i <= 3; i++)
                    {
                        _rects[i] = new Rect(x, 0, w[i], rowHeight);
                        x += w[i];
                    }

                    _rects[7] = new Rect(x, 0, capture, rowHeight);

                    // 第 2 行：左侧颜色/线宽/撤销重做从左到右紧挨排列；操作组默认右对齐贴第二行右端（中间空白保留）。
                    double row1Top = rowHeight + rowGap;
                    x = 0;
                    for (int i = 4; i <= 6; i++)
                    {
                        _rects[i] = new Rect(x, row1Top, w[i], rowHeight);
                        x += w[i];
                    }

                    _rects[8] = new Rect(Math.Max(x, width - actions), row1Top, actions, rowHeight);
                    return rowHeight * 2 + rowGap;
                }
            }

            // 流式回退：操作组预留右侧宽度并固定在最后一行右侧；其余组按顺序整组换行（组内不拆）。
            double actionsWidth = w[8];
            double leftWrap = Math.Max(0, width - actionsWidth);
            int[] order = ShowLabels
                ? new[] { 0, 1, 2, 3, 7, 4, 5, 6 }
                : new[] { 0, 1, 2, 3, 4, 5, 6, 7 };
            int row = 0;
            double rowWidth = 0;
            double cursor = 0;
            foreach (int index in order)
            {
                if (rowWidth > 0 && rowWidth + w[index] > leftWrap + 0.01)
                {
                    row++;
                    rowWidth = 0;
                    cursor = 0;
                }

                _rects[index] = new Rect(cursor, row * (rowHeight + rowGap), w[index], rowHeight);
                cursor += w[index];
                rowWidth += w[index];
            }

            _rects[8] = new Rect(Math.Max(0, width - actionsWidth), row * (rowHeight + rowGap), actionsWidth, rowHeight);
            return (row + 1) * rowHeight + row * rowGap;
        }
    }

    private readonly ToolbarPanel _panel;
    private readonly List<ButtonEntry> _entries = new();
    private readonly Dictionary<ToolKind, Button> _toolButtons = new();
    private readonly Dictionary<RgbColor, Button> _colorButtons = new();
    private readonly Dictionary<StrokeWidthTier, Button> _widthButtons = new();
    private readonly Button _undoButton;
    private readonly Button _redoButton;
    private readonly StackPanel _actionsPanel;
    private readonly Button _cancelButton;
    private Button _customColorButton = null!;
    private Border _customColorSwatch = null!;
    private RgbColor _customColor = CustomColorRules.DefaultCustomColor;
    private bool _showLabels;

    public ToolbarControl()
    {
        Background = PanelBackground;
        BorderBrush = PanelBorder;
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(ToolbarLayout.PanelCornerRadiusDip);
        Padding = new Thickness(ToolbarLayout.PanelPaddingHorizontalDip, ToolbarLayout.PanelPaddingVerticalDip, ToolbarLayout.PanelPaddingHorizontalDip, ToolbarLayout.PanelPaddingVerticalDip);
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        Focusable = false;

        _panel = new ToolbarPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Focusable = false,
        };

        // 子项顺序固定为 0..3 工具子组、4 颜色、5 线宽、6 撤销重做、7 捕获扩展（长截图/贴图/提取文字/自动打码/识别二维码）、
        // 8 操作组（ToolbarPanel 按此索引排布）。
        // v0.10：每个逻辑组是独立水平 StackPanel（组内不换行）；v0.11：标签模式两行锚定（第 1 行工具 + 捕获扩展，
        // 第 2 行颜色/线宽/撤销重做 + 操作组），行间距 RowGapDip=8；v0.24：两行左对齐紧挨排列、右侧留空。
        AddToolGroups(_panel);
        _panel.Children.Add(CreateColorGroup());
        _panel.Children.Add(CreateWidthGroup());
        (_undoButton, _redoButton) = CreateHistoryGroup(out StackPanel historyGroup);
        _panel.Children.Add(historyGroup);
        _panel.Children.Add(CreateCaptureGroup());

        // v0.8 补充：保存 / 完成 / 取消作为一组统一停在工具栏右下侧（v0.10/v0.11 保留）。
        _actionsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Focusable = false,
        };
        _actionsPanel.Children.Add(CreateSeparator());

        Button saveButton = CreateIconButton(CreateIconData("M9 3 V11.2 M5.6 7.8 L9 11.2 L12.4 7.8 M3.5 14.5 H14.5"), Loc.T("保存"), Loc.T("保存 PNG (Ctrl+S)"), Loc.T("保存 PNG (Ctrl+S)"));
        saveButton.Click += (_, _) => SaveClicked?.Invoke();
        _actionsPanel.Children.Add(saveButton);

        Button doneButton = CreateIconButton(CreateIconData("M3.5 9.4 L7.4 13.3 L14.5 4.8", 2.1), Loc.T("完成"), Loc.T("完成并复制到剪贴板 (Enter)"), Loc.T("完成并复制到剪贴板 (Enter)"), primary: true);
        doneButton.Click += (_, _) => DoneClicked?.Invoke();
        _actionsPanel.Children.Add(doneButton);

        _cancelButton = CreateIconButton(CreateIconData("M4.2 4.2 L13.8 13.8 M13.8 4.2 L4.2 13.8"), Loc.T("取消"), Loc.T("取消截图 (Esc)"), Loc.T("取消截图 (Esc)"), danger: true);
        _cancelButton.Click += (_, _) => CancelClicked?.Invoke();
        _actionsPanel.Children.Add(_cancelButton);
        _panel.Children.Add(_actionsPanel);

        Child = _panel;

        SetShowLabels(ToolbarLayout.DefaultLabels);
        UpdateState(ToolKind.Rectangle, RgbColor.Red, StrokeWidthTier.Medium, canUndo: false, canRedo: false);
    }

    /// <summary>v0.24：当前自定义颜色（工具栏「自定义」按钮显示的颜色）。</summary>
    public RgbColor CustomColor => _customColor;

    /// <summary>v0.24：更新自定义颜色按钮的色点与提示（选中态由 UpdateState 的 customSelected 决定）。</summary>
    public void SetCustomColor(RgbColor color)
    {
        _customColor = color;
        _customColorSwatch.Background = new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
        if (_customColorButton.ToolTip is ToolTip tip)
        {
            tip.Content = $"{Loc.T("自定义颜色")} {color.ToHex()}";
        }
        else
        {
            AppTheme.SetToolTip(_customColorButton, $"{Loc.T("自定义颜色")} {color.ToHex()}");
        }

        AutomationProperties.SetHelpText(_customColorButton, color.ToHex());
    }

    public event Action<ToolKind>? ToolSelected;

    public event Action<RgbColor>? ColorSelected;

    /// <summary>v0.24：点击「自定义」颜色按钮（由覆盖层打开自定义颜色选择器）。</summary>
    public event Action? CustomColorClicked;

    public event Action<StrokeWidthTier>? WidthSelected;

    public event Action? UndoClicked;

    public event Action? RedoClicked;

    public event Action? SaveClicked;

    public event Action? DoneClicked;

    public event Action? LongCaptureClicked;

    public event Action? PinClicked;

    public event Action? OcrClicked;

    public event Action? AutoRedactClicked;

    public event Action? QrClicked;

    public event Action? CancelClicked;

    public bool ShowLabels => _showLabels;

    /// <summary>切换是否在图标旁显示文字标签（默认 false：纯图标 + ToolTip）。</summary>
    public void SetShowLabels(bool showLabels)
    {
        _showLabels = showLabels;
        foreach (ButtonEntry entry in _entries)
        {
            bool visible = showLabels && entry.Label is not null;
            if (entry.Label is not null)
            {
                entry.Label.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            }

            entry.Button.MinWidth = showLabels ? 0 : ToolbarLayout.ButtonMinWidthDip;
            entry.Button.Padding = showLabels
                ? new Thickness(ToolbarLayout.LabelPaddingLeftDip, 0, ToolbarLayout.LabelPaddingRightDip, 0)
                : new Thickness(0);
            entry.Button.HorizontalContentAlignment = HorizontalAlignment.Center;
        }

        _panel.ShowLabels = showLabels;
        _panel.InvalidateMeasure();
        _panel.InvalidateArrange();
    }

    /// <summary>界面字体变化时刷新标签与 ToolTip 字体。</summary>
    public void RefreshTheme()
    {
        foreach (ButtonEntry entry in _entries)
        {
            if (entry.Label is not null)
            {
                entry.Label.FontFamily = AppTheme.FontFamily;
            }

            if (entry.Button.ToolTip is ToolTip tip)
            {
                tip.FontFamily = AppTheme.FontFamily;
            }
        }
    }

    public void UpdateState(ToolKind activeTool, RgbColor activeColor, StrokeWidthTier activeWidth, bool canUndo, bool canRedo, bool customSelected = false)
    {
        foreach ((ToolKind tool, Button button) in _toolButtons)
        {
            ApplyToggleStyle(button, tool == activeTool);
        }

        bool customActive = customSelected;
        foreach ((RgbColor color, Button button) in _colorButtons)
        {
            // v0.24：自定义色处于选中态时（即使数值恰与 5 色之一相同）只高亮「自定义」按钮，避免双高亮。
            bool active = !customActive && color == activeColor;
            button.Background = active ? SelectedSwatchBackground : Brushes.Transparent;
            button.BorderBrush = active ? AccentRingBrush : Brushes.Transparent;
            button.BorderThickness = new Thickness(active ? ToolbarLayout.ActiveSwatchBorderDip : ToolbarLayout.DefaultSwatchBorderDip);
        }

        _customColorButton.Background = customActive ? SelectedSwatchBackground : Brushes.Transparent;
        _customColorButton.BorderBrush = customActive ? AccentRingBrush : Brushes.Transparent;
        _customColorButton.BorderThickness = new Thickness(customActive ? ToolbarLayout.ActiveSwatchBorderDip : ToolbarLayout.DefaultSwatchBorderDip);

        foreach ((StrokeWidthTier tier, Button button) in _widthButtons)
        {
            ApplyToggleStyle(button, tier == activeWidth);
        }

        _undoButton.IsEnabled = canUndo;
        _redoButton.IsEnabled = canRedo;
    }

    private static StackPanel CreateGroupPanel() => new()
    {
        Orientation = Orientation.Horizontal,
        VerticalAlignment = VerticalAlignment.Center,
        Focusable = false,
    };

    private void AddToolGroups(Panel panel)
    {
        StackPanel shapes = CreateGroupPanel();
        StackPanel brush = CreateGroupPanel();
        StackPanel text = CreateGroupPanel();
        StackPanel mosaic = CreateGroupPanel();

        (ToolKind Tool, string Label, string PathData, string Tooltip, StackPanel Group)[] tools =
        {
            (ToolKind.Select, Loc.T("选择"), "M5 2.5 L13 9 L8.8 9.8 L7.2 14.5 Z", Loc.T("选择 / 移动"), shapes),
            (ToolKind.Rectangle, Loc.T("矩形"), "M3.5 4.5 H14.5 V13.5 H3.5 Z", Loc.T("矩形"), shapes),
            (ToolKind.Ellipse, Loc.T("椭圆"), "M9 4 C11.8 4 14 6.2 14 9 C14 11.8 11.8 14 9 14 C6.2 14 4 11.8 4 9 C4 6.2 6.2 4 9 4 Z", Loc.T("椭圆"), shapes),
            (ToolKind.Arrow, Loc.T("箭头"), "M4 4 L14 14 M14 8.5 V14 H8.5", Loc.T("箭头"), shapes),
            (ToolKind.Line, Loc.T("直线"), "M3.5 14.5 L14.5 3.5", Loc.T("直线"), shapes),
            (ToolKind.Pen, Loc.T("画笔"), "M3.5 14.5 L4.4 11.1 L11.5 4 C12.2 3.3 13.4 3.3 14.1 4 C14.8 4.7 14.8 5.9 14.1 6.6 L7 13.7 Z M4.4 11.1 L7 13.7", Loc.T("画笔"), brush),
            (ToolKind.Highlighter, Loc.T("高亮"), "M3.2 14.6 L4.8 11.2 L11.2 4.8 L14.2 7.8 L7.8 14.2 Z M11.2 4.8 L12.7 3.3 L15 5.6 L14.2 7.8 M3 15.5 H8", Loc.T("高亮笔（半透明宽笔迹）"), brush),
            (ToolKind.Counter, Loc.T("序号"), "M9 3.2 A5.8 5.8 0 1 1 8.99 3.2 Z M7.5 7.4 L9.1 6 V12.2 M7.5 12.2 H10.7", Loc.T("序号标注（1, 2, 3…）"), text),
            (ToolKind.Text, Loc.T("文字"), "M4 5.2 H14 M9 5.2 V14 M6.5 14 H11.5", Loc.T("文字"), text),
            (ToolKind.Mosaic, Loc.T("马赛克"), "M3.5 3.5 H8.3 V8.3 H3.5 Z M9.7 3.5 H14.5 V8.3 H9.7 Z M3.5 9.7 H8.3 V14.5 H3.5 Z M9.7 9.7 H14.5 V14.5 H9.7 Z", Loc.T("马赛克（涂抹）"), mosaic),
            (ToolKind.RegionMosaic, Loc.T("区域马赛克"), "M3 4 H15 V14 H3 Z M9 4 V14 M3 9 H14", Loc.T("区域马赛克（矩形整块打码）"), mosaic),
        };

        foreach ((ToolKind tool, string label, string pathData, string tooltip, StackPanel group) in tools)
        {
            Button button = CreateIconButton(CreateIconData(pathData), label, Loc.F($"工具 {label}"), tooltip);
            button.Click += (_, _) => ToolSelected?.Invoke(tool);
            _toolButtons[tool] = button;
            group.Children.Add(button);
        }

        // 分隔线跟随工具组（尾随在马赛克子组之后）。
        mosaic.Children.Add(CreateSeparator());
        panel.Children.Add(shapes);
        panel.Children.Add(brush);
        panel.Children.Add(text);
        panel.Children.Add(mosaic);
    }

    private StackPanel CreateColorGroup()
    {
        StackPanel group = CreateGroupPanel();
        foreach (RgbColor color in RgbColor.Palette)
        {
            Button button = CreateColorButton(color);
            _colorButtons[color] = button;
            group.Children.Add(button);
        }

        // v0.24：5 色之后新增「自定义」颜色按钮（彩色圆点显示当前自定义颜色；仍属颜色组，整组不拆行）。
        group.Children.Add(CreateCustomColorButton());

        // 颜色组（5 色 + 自定义）始终在同一行；分隔线归属颜色组尾部。
        group.Children.Add(CreateSeparator());
        return group;
    }

    private Button CreateCustomColorButton()
    {
        _customColorSwatch = new Border
        {
            Width = ToolbarLayout.ColorSwatchSizeDip,
            Height = ToolbarLayout.ColorSwatchSizeDip,
            CornerRadius = new CornerRadius(ToolbarLayout.ColorSwatchSizeDip / 2),
            Background = new SolidColorBrush(Color.FromRgb(_customColor.R, _customColor.G, _customColor.B)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0xCC, 0xFF, 0xFF, 0xFF)),
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
        };
        var iconHost = new Grid { Width = ToolbarLayout.IconSizeDip, Height = ToolbarLayout.IconSizeDip, Children = { _customColorSwatch } };

        var label = new TextBlock
        {
            Text = Loc.T("自定义"),
            FontFamily = AppTheme.FontFamily,
            FontSize = ToolbarLayout.LabelFontSizeDip,
            Foreground = TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(ToolbarLayout.LabelMarginDip, 0, 0, 0),
            Visibility = Visibility.Collapsed,
        };

        var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(iconHost);
        content.Children.Add(label);

        _customColorButton = new Button
        {
            Content = content,
            Focusable = false,
            Height = ToolbarLayout.ButtonHeightDip,
            MinWidth = ToolbarLayout.ButtonMinWidthDip,
            Padding = new Thickness(0),
            Margin = new Thickness(ToolbarLayout.ButtonHorizontalMarginDip, 0, ToolbarLayout.ButtonHorizontalMarginDip, 0),
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(1),
            Template = ButtonTemplate,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
        };
        AutomationProperties.SetName(_customColorButton, Loc.T("颜色 自定义"));
        AppTheme.SetToolTip(_customColorButton, $"{Loc.T("自定义颜色")} {_customColor.ToHex()}");
        AutomationProperties.SetHelpText(_customColorButton, _customColor.ToHex());
        _entries.Add(new ButtonEntry { Button = _customColorButton, Icon = iconHost, Label = label, Tip = _customColorButton.ToolTip as ToolTip });
        _customColorButton.Click += (_, _) => CustomColorClicked?.Invoke();
        return _customColorButton;
    }

    private StackPanel CreateWidthGroup()
    {
        StackPanel group = CreateGroupPanel();
        foreach (StrokeWidthTier tier in new[] { StrokeWidthTier.Thin, StrokeWidthTier.Medium, StrokeWidthTier.Thick })
        {
            string label = tier switch
            {
                StrokeWidthTier.Thin => Loc.T("细"),
                StrokeWidthTier.Medium => Loc.T("中"),
                _ => Loc.T("粗"),
            };
            double thickness = tier switch
            {
                StrokeWidthTier.Thin => 1.2,
                StrokeWidthTier.Medium => 2.2,
                _ => 3.8,
            };
            ShapePath icon = CreateLineIcon(thickness);
            Button button = CreateIconButton(icon, label, Loc.F($"线宽 {label}"), Loc.F($"线宽 {label}"));
            button.Click += (_, _) => WidthSelected?.Invoke(tier);
            _widthButtons[tier] = button;
            group.Children.Add(button);
        }

        group.Children.Add(CreateSeparator());
        return group;
    }

    private (Button Undo, Button Redo) CreateHistoryGroup(out StackPanel group)
    {
        group = CreateGroupPanel();
        Button undo = CreateIconButton(CreateIconData("M6.2 6 H11.3 C13.6 6 15.3 7.6 15.3 9.9 C15.3 12.3 13.6 13.9 11.3 13.9 H5.2 M6.2 6 L3.3 8.9 M6.2 6 L3.3 3.1"), Loc.T("撤销"), Loc.T("撤销 (Ctrl+Z)"), Loc.T("撤销 (Ctrl+Z)"));
        undo.Click += (_, _) => UndoClicked?.Invoke();
        group.Children.Add(undo);

        Button redo = CreateIconButton(CreateIconData("M11.8 6 H6.7 C4.4 6 2.7 7.6 2.7 9.9 C2.7 12.3 4.4 13.9 6.7 13.9 H12.8 M11.8 6 L14.7 8.9 M11.8 6 L14.7 3.1"), Loc.T("重做"), Loc.T("重做 (Ctrl+Y)"), Loc.T("重做 (Ctrl+Y)"));
        redo.Click += (_, _) => RedoClicked?.Invoke();
        group.Children.Add(redo);

        group.Children.Add(CreateSeparator());
        return (undo, redo);
    }

    private StackPanel CreateCaptureGroup()
    {
        StackPanel group = CreateGroupPanel();

        Button longCaptureButton = CreateIconButton(CreateIconData("M6.5 2.8 H11.5 L14 5.3 V15.2 H6.5 Z M11.5 2.8 V5.3 H14 M9.3 7.2 V12.2 M7.4 10.3 L9.3 12.3 L11.2 10.3"), Loc.T("长截图"), Loc.T("长截图 (L)"), Loc.T("长截图 (L)"));
        longCaptureButton.Click += (_, _) => LongCaptureClicked?.Invoke();
        group.Children.Add(longCaptureButton);

        Button pinButton = CreateIconButton(CreateIconData("M6 3.5 H12 M9 3.5 V7.8 M5.5 7.8 H12.5 L11 11 H7 Z M9 11 V15"), Loc.T("贴图"), Loc.T("贴图 (P)"), Loc.T("贴图 (P)"));
        pinButton.Click += (_, _) => PinClicked?.Invoke();
        group.Children.Add(pinButton);

        Button ocrButton = CreateIconButton(CreateIconData("M3.2 6 V3.2 H6 M12 3.2 H14.8 V6 M14.8 12 V14.8 H12 M6 14.8 H3.2 V12 M5.2 7 H12.8 M5.2 9.2 H11 M5.2 11.4 H9"), Loc.T("提取文字"), Loc.T("提取文字 (O)"), Loc.T("提取文字 (O)"));
        ocrButton.Click += (_, _) => OcrClicked?.Invoke();
        group.Children.Add(ocrButton);

        Button autoRedactButton = CreateIconButton(CreateIconData("M2.5 8 C4 5 6 3.8 8 3.8 C10 3.8 12 5 13.5 8 C12 11 10 12.2 8 12.2 C6 12.2 4 11 2.5 8 Z M5.8 8 A2.2 2.2 0 1 1 10.2 8 A2.2 2.2 0 1 1 5.8 8 Z M2.8 2.8 L13.2 13.2"), Loc.T("自动打码"), Loc.T("自动打码 (M)"), Loc.T("自动打码 (M)"));
        autoRedactButton.Click += (_, _) => AutoRedactClicked?.Invoke();
        group.Children.Add(autoRedactButton);

        Button qrButton = CreateIconButton(CreateIconData("M2.5 2.5 H6.2 V6.2 H2.5 Z M3.4 3.4 H5.3 V5.3 H3.4 Z M9.8 2.5 H13.5 V6.2 H9.8 Z M10.7 3.4 H12.6 V5.3 H10.7 Z M2.5 9.8 H6.2 V13.5 H2.5 Z M3.4 10.7 H5.3 V12.6 H3.4 Z M9.8 9.8 H11.2 V11.2 H9.8 Z M12.2 9.8 H13.5 V11.2 H12.2 Z M11.1 11.1 H12.5 V12.5 H11.1 Z M12.6 12.2 H13.5 V13.5 H12.6 Z M9.8 12.4 H10.7 V13.5 H9.8 Z"), Loc.T("识别二维码"), Loc.T("识别二维码 (Q)"), Loc.T("识别二维码 (Q)"));
        qrButton.Click += (_, _) => QrClicked?.Invoke();
        group.Children.Add(qrButton);

        return group;
    }

    private Button CreateColorButton(RgbColor color)
    {
        string name = color == RgbColor.Red ? Loc.T("红")
            : color == RgbColor.Yellow ? Loc.T("黄")
            : color == RgbColor.Green ? Loc.T("绿")
            : color == RgbColor.Blue ? Loc.T("蓝")
            : Loc.T("白");

        var swatch = new Border
        {
            Width = ToolbarLayout.ColorSwatchSizeDip,
            Height = ToolbarLayout.ColorSwatchSizeDip,
            CornerRadius = new CornerRadius(ToolbarLayout.ColorSwatchSizeDip / 2),
            Background = new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x99, 0x00, 0x00, 0x00)),
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
        };
        var iconHost = new Grid { Width = ToolbarLayout.IconSizeDip, Height = ToolbarLayout.IconSizeDip, Children = { swatch } };

        var label = new TextBlock
        {
            Text = name,
            FontFamily = AppTheme.FontFamily,
            FontSize = ToolbarLayout.LabelFontSizeDip,
            Foreground = TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(ToolbarLayout.LabelMarginDip, 0, 0, 0),
            Visibility = Visibility.Collapsed,
        };

        var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(iconHost);
        content.Children.Add(label);

        var button = new Button
        {
            Content = content,
            Focusable = false,
            Height = ToolbarLayout.ButtonHeightDip,
            MinWidth = ToolbarLayout.ButtonMinWidthDip,
            Padding = new Thickness(0),
            Margin = new Thickness(ToolbarLayout.ButtonHorizontalMarginDip, 0, ToolbarLayout.ButtonHorizontalMarginDip, 0),
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(1),
            Template = ButtonTemplate,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
        };
        AutomationProperties.SetName(button, Loc.F($"颜色 {name}"));
        AppTheme.SetToolTip(button, Loc.F($"颜色 {name}"));
        _entries.Add(new ButtonEntry { Button = button, Icon = iconHost, Label = label, Tip = button.ToolTip as ToolTip });
        button.Click += (_, _) => ColorSelected?.Invoke(color);
        return button;
    }

    private Button CreateIconButton(FrameworkElement icon, string labelText, string automationName, string tooltip, bool primary = false, bool danger = false)
    {
        var label = new TextBlock
        {
            Text = labelText,
            FontFamily = AppTheme.FontFamily,
            FontSize = ToolbarLayout.LabelFontSizeDip,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(ToolbarLayout.LabelMarginDip, 0, 0, 0),
            Visibility = Visibility.Collapsed,
        };
        label.SetBinding(TextBlock.ForegroundProperty, new Binding(nameof(Control.Foreground))
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1),
        });

        var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(icon);
        content.Children.Add(label);

        var button = new Button
        {
            Content = content,
            Focusable = false,
            Height = ToolbarLayout.ButtonHeightDip,
            MinWidth = ToolbarLayout.ButtonMinWidthDip,
            Padding = new Thickness(0),
            Margin = new Thickness(ToolbarLayout.ButtonHorizontalMarginDip, 0, ToolbarLayout.ButtonHorizontalMarginDip, 0),
            Foreground = danger ? DangerBrush : primary ? OnAccentBrush : TextBrush,
            Background = primary ? AccentGradientBrush : Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(1),
            Template = ButtonTemplate,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
        };
        if (primary)
        {
            button.FontWeight = FontWeights.SemiBold;
        }

        AutomationProperties.SetName(button, automationName);
        AppTheme.SetToolTip(button, tooltip);
        _entries.Add(new ButtonEntry { Button = button, Icon = icon, Label = label, Tip = button.ToolTip as ToolTip });
        return button;
    }

    private static ScaleTransform CreateIconScale()
    {
        double scale = ToolbarLayout.IconSizeDip / ToolbarLayout.IconBaseSizeDip;
        var transform = new ScaleTransform(scale, scale);
        transform.Freeze();
        return transform;
    }

    private static ShapePath CreateIconData(string pathData, double thickness = 1.7)
    {
        var path = new ShapePath
        {
            Data = Geometry.Parse(pathData),
            Stroke = TextBrush,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = null,
            Width = ToolbarLayout.IconBaseSizeDip,
            Height = ToolbarLayout.IconBaseSizeDip,
            Stretch = Stretch.None,
            LayoutTransform = CreateIconScale(),
            SnapsToDevicePixels = true,
        };
        path.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new Binding(nameof(Control.Foreground))
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1),
        });
        return path;
    }

    private static ShapePath CreateLineIcon(double thickness)
    {
        var path = new ShapePath
        {
            Data = Geometry.Parse("M2.5 9 H15.5"),
            Stroke = TextBrush,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Fill = null,
            Width = ToolbarLayout.IconBaseSizeDip,
            Height = ToolbarLayout.IconBaseSizeDip,
            Stretch = Stretch.None,
            LayoutTransform = CreateIconScale(),
            SnapsToDevicePixels = true,
        };
        path.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new Binding(nameof(Control.Foreground))
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1),
        });
        return path;
    }

    private static void ApplyToggleStyle(Button button, bool active)
    {
        button.Background = active ? AccentGradientBrush : Brushes.Transparent;
        button.BorderBrush = Brushes.Transparent;
        button.Foreground = active ? OnAccentBrush : TextBrush;
        button.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
    }

    private static Border CreateSeparator() => new()
    {
        Width = ToolbarLayout.SeparatorWidthDip,
        Height = ToolbarLayout.SeparatorHeightDip,
        CornerRadius = new CornerRadius(ToolbarLayout.SeparatorWidthDip / 2),
        Background = SeparatorBrush,
        Margin = new Thickness(ToolbarLayout.SeparatorHorizontalMarginDip, ToolbarLayout.SeparatorVerticalMarginDip, ToolbarLayout.SeparatorHorizontalMarginDip, ToolbarLayout.SeparatorVerticalMarginDip),
        VerticalAlignment = VerticalAlignment.Center,
        SnapsToDevicePixels = true,
    };

    private static ControlTemplate BuildButtonTemplate(double cornerRadius)
    {
        var template = new ControlTemplate(typeof(Button));

        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(cornerRadius));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);

        border.AppendChild(presenter);
        root.AppendChild(border);

        var overlay = new FrameworkElementFactory(typeof(Border)) { Name = "overlay" };
        overlay.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        overlay.SetValue(Border.CornerRadiusProperty, new CornerRadius(cornerRadius));
        overlay.SetValue(UIElement.IsHitTestVisibleProperty, false);
        root.AppendChild(overlay);
        template.VisualTree = root;

        var hoverTrigger = new Trigger { Property = IsMouseOverProperty, Value = true };
        hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, HoverBrush) { TargetName = "overlay" });
        template.Triggers.Add(hoverTrigger);

        var pressedTrigger = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, PressedBrush) { TargetName = "overlay" });
        template.Triggers.Add(pressedTrigger);

        var disabledTrigger = new Trigger { Property = IsEnabledProperty, Value = false };
        disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.32) { TargetName = "border" });
        template.Triggers.Add(disabledTrigger);

        return template;
    }

    private static Brush CreateAccentGradient()
    {
        var brush = new LinearGradientBrush(
            Color.FromRgb(0x25, 0x63, 0xEB),
            Color.FromRgb(0x0E, 0xA5, 0xE9),
            new Point(0, 0),
            new Point(1, 1));
        brush.Freeze();
        return brush;
    }

    private static Brush FrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
