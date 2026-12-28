using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Ocr;

namespace XhaiScreenCapture.App.Ocr;

/// <summary>
/// OCR 结果面板（v0.4 主题化普通 WPF 模态窗口，置顶显示在冻结覆盖层上方）：
/// 打开即显示进度并异步识别；完成后显示可选择的按行文本，支持「复制全部」到剪贴板文本与「关闭」；
/// 识别中/无文字/失败均给出明确提示。Esc 或「关闭」只关闭面板，覆盖层保持原选区与标注，可继续操作或再按 Esc 取消截图。
/// 窗口标题与全部文案使用「便捷截屏小工具」和当前界面字体。
/// </summary>
internal sealed class OcrResultWindow : Window
{
    private readonly BitmapSource _image;
    private readonly TextBlock _statusText;
    private readonly ProgressBar _progress;
    private readonly TextBox _textBox;
    private readonly Button _copyButton;
    private readonly Button _closeButton;
    private readonly Border _statusPill;
    private readonly System.Windows.Shapes.Path _statusIcon;

    private bool _closed;
    private bool _completed;

    public OcrResultWindow(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        _image = image;

        Title = AppBrand.WindowTitle("文字识别结果");
        Width = 700;
        Height = 520;
        MinWidth = 560;
        MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.CanResize;
        FontFamily = AppTheme.FontFamily;
        FontSize = 13;
        Foreground = AppTheme.TextBrush;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        Icon = AppIcon.Get(32);

        var root = new Grid { Margin = new Thickness(22, 8, 22, 18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // 标题区
        var header = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var logo = new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(11),
            Background = AppTheme.AccentSoftBrush,
            VerticalAlignment = VerticalAlignment.Top,
            Child = new Viewbox
            {
                Width = 22,
                Height = 22,
                Child = AppTheme.CreateIcon("M3.2 6 V3.2 H6 M12 3.2 H14.8 V6 M14.8 12 V14.8 H12 M6 14.8 H3.2 V12 M5.2 7 H12.8 M5.2 9.2 H11 M5.2 11.4 H9", 18, AppTheme.AccentBrush, 1.8),
            },
        };
        Grid.SetColumn(logo, 0);
        header.Children.Add(logo);

        var headerStack = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        headerStack.Children.Add(new TextBlock
        {
            Text = "提取文字（Windows OCR）",
            FontFamily = AppTheme.FontFamily,
            FontSize = 19,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
        });
        headerStack.Children.Add(new TextBlock
        {
            Text = "识别选区冻结原图（不含标注），中英文混排按行输出",
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(0, 3, 0, 0),
        });
        Grid.SetColumn(headerStack, 1);
        header.Children.Add(headerStack);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        // 结果卡片（状态条 + 可选文本）
        var card = new Border
        {
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 12, 14, 14),
            SnapsToDevicePixels = true,
        };
        var cardGrid = new Grid();
        cardGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        cardGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        _statusIcon = AppTheme.CreateIcon("M9 2.5 A6.5 6.5 0 1 1 8.99 2.5 Z M9 8.2 V13 M9 5.4 V5.7", 14, AppTheme.AccentBrush, 1.8);
        _statusIcon.Width = 14;
        _statusIcon.Height = 14;
        _statusIcon.Margin = new Thickness(0, 0, 6, 0);
        _statusIcon.VerticalAlignment = VerticalAlignment.Center;

        _progress = new ProgressBar
        {
            IsIndeterminate = true,
            Width = 84,
            Height = 5,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = AppTheme.AccentBrush,
            Background = AppTheme.BorderBrush,
            BorderThickness = new Thickness(0),
        };
        AutomationProperties.SetName(_progress, "OCR 进度");

        _statusText = new TextBlock
        {
            Text = "正在识别文字…",
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = AppTheme.MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        };
        AutomationProperties.SetName(_statusText, "OCR 状态");

        var statusPanel = new StackPanel { Orientation = Orientation.Horizontal };
        statusPanel.Children.Add(_statusIcon);
        statusPanel.Children.Add(_progress);
        statusPanel.Children.Add(_statusText);
        _statusPill = new Border
        {
            Background = AppTheme.SurfaceMutedBrush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(10, 7, 10, 7),
            Margin = new Thickness(0, 0, 0, 10),
            Child = statusPanel,
            SnapsToDevicePixels = true,
        };
        Grid.SetRow(_statusPill, 0);
        cardGrid.Children.Add(_statusPill);

        _textBox = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalContentAlignment = VerticalAlignment.Top,
            FontSize = 14,
            IsReadOnlyCaretVisible = true,
            MinHeight = 170,
        };
        AppTheme.StyleTextBox(_textBox, multiline: true);
        _textBox.Background = AppTheme.SurfaceMutedBrush;
        _textBox.BorderBrush = AppTheme.BorderBrush;
        _textBox.Padding = new Thickness(12, 10, 12, 10);
        _textBox.FontSize = 14;
        _textBox.TextWrapping = TextWrapping.Wrap;
        AutomationProperties.SetName(_textBox, "OCR 结果文本");
        Grid.SetRow(_textBox, 1);
        cardGrid.Children.Add(_textBox);

        card.Child = cardGrid;
        Grid.SetRow(card, 1);
        root.Children.Add(card);

        // 底部提示与按钮
        var footer = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var hint = new TextBlock
        {
            Text = "提示：可直接在文本框中选择部分文字复制；Esc 关闭面板后仍可继续截图操作。",
            FontFamily = AppTheme.FontFamily,
            Foreground = AppTheme.MutedBrush,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0),
            LineHeight = 18,
        };
        Grid.SetColumn(hint, 0);
        footer.Children.Add(hint);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _copyButton = AppTheme.CreateButton("复制全部", AppButtonKind.Primary, 94, 34);
        _copyButton.IsEnabled = false;
        AutomationProperties.SetName(_copyButton, "复制全部");
        _copyButton.Click += (_, _) => CopyAll();
        buttons.Children.Add(_copyButton);

        _closeButton = AppTheme.CreateButton("关闭", AppButtonKind.Secondary, 84, 34);
        _closeButton.Margin = new Thickness(8, 0, 0, 0);
        _closeButton.IsCancel = true;
        AutomationProperties.SetName(_closeButton, "关闭");
        _closeButton.Click += (_, _) => Close();
        buttons.Children.Add(_closeButton);
        Grid.SetColumn(buttons, 1);
        footer.Children.Add(buttons);

        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Win11Window.TitleBarHeight) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid titleBar = Win11Window.CreateTitleBar(this, Title, "关闭 OCR 结果窗口");
        Grid.SetRow(titleBar, 0);
        layout.Children.Add(titleBar);
        Grid.SetRow(root, 1);
        layout.Children.Add(root);

        var backdrop = new Border
        {
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            Child = layout,
        };
        Content = backdrop;
        Win11Window.Prepare(this, backdrop, mica: true, resizeBorderThickness: 6);

        Loaded += async (_, _) => await RunRecognitionAsync();
        Closed += (_, _) => _closed = true;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        };
    }

    private async Task RunRecognitionAsync()
    {
        try
        {
            OcrRecognitionResult result = await OcrService.RecognizeAsync(_image);
            if (_closed)
            {
                return;
            }

            _completed = true;
            _progress.Visibility = Visibility.Collapsed;

            if (!result.Success)
            {
                ApplyStatusVisual(AppTheme.DangerBrush, error: true);
                _statusText.Text = result.ErrorMessage ?? "OCR 识别失败。";
                _textBox.Text = string.Empty;
                _copyButton.IsEnabled = false;
                AppLog.Info($"ocr panel result=failed message={_statusText.Text}");
                return;
            }

            if (result.NoText)
            {
                ApplyStatusVisual(AppTheme.DangerBrush, error: true);
                _statusText.Text = "未识别到文字（请检查选区是否包含清晰文字）。";
                _textBox.Text = string.Empty;
                _copyButton.IsEnabled = false;
                AppLog.Info($"ocr panel result=no-text language={result.EngineLanguage}");
                return;
            }

            _textBox.Text = result.Text;
            _copyButton.IsEnabled = true;
            ApplyStatusVisual(AppTheme.SuccessBrush, error: false);
            string scaledInfo = string.Empty;
            if (result.Scale.WasScaled)
            {
                scaledInfo = $"（原图 {result.Scale.SourceWidth}×{result.Scale.SourceHeight} 超出引擎上限，已缩小为 {result.Scale.TargetWidth}×{result.Scale.TargetHeight} 识别并映射回原图坐标）";
            }
            _statusText.Text = $"识别完成：{result.Lines.Count} 行、{result.Text.Length} 个字符 · 语言 {result.EngineLanguage}{scaledInfo}";
            AppLog.Info($"ocr panel result=ok lines={result.Lines.Count} chars={result.Text.Length} language={result.EngineLanguage} scaled={result.Scale.WasScaled}");
        }
        catch (Exception ex)
        {
            if (_closed)
            {
                return;
            }

            _progress.Visibility = Visibility.Collapsed;
            ApplyStatusVisual(AppTheme.DangerBrush, error: true);
            _statusText.Text = "OCR 识别失败：" + ex.Message;
            _copyButton.IsEnabled = false;
            AppLog.Error("ocr panel unhandled failure", ex);
        }
    }

    private void ApplyStatusVisual(Brush tone, bool error)
    {
        _statusText.Foreground = error ? tone : AppTheme.SuccessBrush;
        _statusIcon.Stroke = tone;
        _statusPill.Background = error ? AppTheme.DangerSoftBrush : AppTheme.SuccessSoftBrush;
        _statusPill.BorderBrush = error ? AppTheme.DangerBorderBrush : AppTheme.SuccessBorderBrush;
    }

    private void CopyAll()
    {
        if (!_completed)
        {
            return;
        }

        string text = _textBox.Text;
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        try
        {
            ClipboardWriter.CopyText(text);
            ApplyStatusVisual(AppTheme.SuccessBrush, error: false);
            _statusText.Text = $"已复制全部文字（{text.Length} 个字符）到剪贴板。";
            AppLog.Info($"ocr action=copy-all chars={text.Length} lines={text.Split('\n').Length}");
        }
        catch (Exception ex)
        {
            ApplyStatusVisual(AppTheme.DangerBrush, error: true);
            _statusText.Text = "复制失败：" + ex.Message;
            AppLog.Error("ocr copy-all failed", ex);
        }
    }
}
