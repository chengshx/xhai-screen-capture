using System.Windows;
using XhaiScreenCapture.Core.Ui;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Ocr;

namespace XhaiScreenCapture.App.Ocr;

/// <summary>
/// OCR 结果面板（风格 A · 精致浅色）：
/// - v0.8：打开即异步识别，显示状态胶囊、文本与「复制全部」/「关闭」；
/// - v0.17：支持所选 OCR 语言（自动/简体中文/英文，缺失回退自动并提示）；结果文本可编辑后再复制全部；
///   逐行列出识别结果，每行带「复制」按钮；保留原有 UIA 名并新增中文 UIA 名。
/// - v0.24：界面语言即时预览时可原地重建本地化 UI（保留识别结果/编辑文本/状态）。
/// 识别中/无文字/失败均给出明确提示；Esc 或「关闭」只关闭面板，覆盖层/贴图保持原状态。
/// </summary>
internal sealed class OcrResultWindow : Window
{
    private enum OcrStatusKind
    {
        Recognizing,
        Failed,
        NoText,
        Success,
        CopyLineOk,
        CopyAllOk,
        CopyFailed,
        FailedException,
    }

    private enum OcrLineState
    {
        Initial,
        Populated,
        Failed,
        NoText,
    }

    private readonly BitmapSource _image;
    private readonly OcrLanguageMode _languageMode;
    private TextBlock _statusText = null!;
    private ProgressBar _progress = null!;
    private TextBox _textBox = null!;
    private Button _copyButton = null!;
    private Button _closeButton = null!;
    private Border _statusPill = null!;
    private System.Windows.Shapes.Path _statusIcon = null!;
    private StackPanel _lineListPanel = null!;
    private TextBlock _lineSectionTitle = null!;
    private TextBlock _lineHint = null!;
    private bool _closed;
    private bool _completed;
    private string _recognizedText = string.Empty;
    private IReadOnlyList<OcrLineData> _lines = Array.Empty<OcrLineData>();
    private OcrStatusKind _statusKind = OcrStatusKind.Recognizing;
    private OcrLineState _lineState = OcrLineState.Initial;
    private OcrRecognitionResult? _result;
    private int _copyLineIndex;
    private int _copyChars;
    private string _errorDetail = string.Empty;

    public OcrResultWindow(BitmapSource image, OcrLanguageMode languageMode = OcrLanguageMode.Auto)
    {
        ArgumentNullException.ThrowIfNull(image);
        _image = image;
        _languageMode = Enum.IsDefined(languageMode) ? languageMode : OcrLanguageMode.Auto;

        Width = 740;
        Height = 640;
        MinWidth = 580;
        MinHeight = 480;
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

        Grid backdrop = BuildUi();
        ApplyStatusForKind();
        ApplyLineState();
        Win11Window.Prepare(this, backdrop, mica: false, resizeBorderThickness: 6);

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

    /// <summary>v0.24：界面语言即时预览时原地刷新全部本地化文案/UIA 名，保留已识别文本、编辑内容与状态。</summary>
    public void RefreshLanguage()
    {
        if (_closed)
        {
            return;
        }

        string text = _textBox.Text;
        bool readOnly = _textBox.IsReadOnly;
        bool copyEnabled = _copyButton.IsEnabled;
        bool progressVisible = _progress.Visibility == Visibility.Visible;
        BuildUi();
        _textBox.Text = text;
        _textBox.IsReadOnly = readOnly;
        _copyButton.IsEnabled = copyEnabled;
        _progress.Visibility = progressVisible ? Visibility.Visible : Visibility.Collapsed;
        ApplyStatusForKind();
        ApplyLineState();
    }

    private Grid BuildUi()
    {
        Title = AppBrand.WindowTitle(Loc.T("文字识别结果"));

        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Win11Window.TitleBarHeight) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid titleBar = Win11Window.CreateTitleBar(this, Title, Loc.T("关闭 OCR 结果窗口"));
        Grid.SetRow(titleBar, 0);
        layout.Children.Add(titleBar);

        var root = new Grid { Margin = new Thickness(22, 8, 22, 18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(root, 1);
        layout.Children.Add(root);

        // 标题区（淡蓝圆角图标块 + 标题 + 说明）
        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var logoTile = AppTheme.CreateIconTile("M3.2 6 V3.2 H6 M12 3.2 H14.8 V6 M14.8 12 V14.8 H12 M6 14.8 H3.2 V12 M5.2 7 H12.8 M5.2 9.2 H11 M5.2 11.4 H9", 38, 20);
        logoTile.Margin = new Thickness(0, 0, 12, 0);
        header.Children.Add(logoTile);
        var headerStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        headerStack.Children.Add(new TextBlock
        {
            Text = Loc.T("提取文字（Windows OCR）"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 19,
            FontWeight = FontWeights.ExtraBold,
            Foreground = AppTheme.TextBrush,
        });
        headerStack.Children.Add(new TextBlock
        {
            Text = Loc.T("识别选区冻结原图（不含标注）；结果可编辑后复制全部，也可逐行复制"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(0, 2, 0, 0),
        });
        header.Children.Add(headerStack);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        // 结果卡片（白色圆角 + 柔和阴影）：状态条 + 可编辑文本 + 逐行复制列表
        var card = AppTheme.CreateCard(BuildCardContent(), padding: 14, marginBottom: 0);
        card.VerticalAlignment = VerticalAlignment.Stretch;
        Grid.SetRow(card, 1);
        root.Children.Add(card);

        // 底部提示与按钮
        var footer = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var hint = new TextBlock
        {
            Text = Loc.T("提示：识别完成后可直接修改文本框内容，再点“复制全部”；下方每行可单独复制。Esc 关闭面板后继续之前的操作。"),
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
        _copyButton = AppTheme.CreateButton(Loc.T("复制全部"), AppButtonKind.Primary, 94, 36);
        _copyButton.Padding = new Thickness(12, 0, 12, 0);
        _copyButton.IsEnabled = false;
        AutomationProperties.SetName(_copyButton, Loc.T("复制全部"));
        _copyButton.Click += (_, _) => CopyAll();
        buttons.Children.Add(_copyButton);

        _closeButton = AppTheme.CreateButton(Loc.T("关闭"), AppButtonKind.Secondary, 84, 36);
        _closeButton.Padding = new Thickness(12, 0, 12, 0);
        _closeButton.Margin = new Thickness(8, 0, 0, 0);
        _closeButton.IsCancel = true;
        AutomationProperties.SetName(_closeButton, Loc.T("关闭"));
        _closeButton.Click += (_, _) => Close();
        buttons.Children.Add(_closeButton);
        Grid.SetColumn(buttons, 1);
        footer.Children.Add(buttons);

        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        Grid backdrop = AppTheme.CreateStyleABackdrop(layout);
        Content = backdrop;
        return backdrop;
    }

    private UIElement BuildCardContent()
    {
        var cardGrid = new Grid();
        cardGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        cardGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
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
        AutomationProperties.SetName(_progress, Loc.T("OCR 进度"));

        _statusText = new TextBlock
        {
            Text = Loc.T("正在识别文字…"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.AccentTextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        };
        AutomationProperties.SetName(_statusText, Loc.T("OCR 状态"));

        var statusPanel = new StackPanel { Orientation = Orientation.Horizontal };
        statusPanel.Children.Add(_statusIcon);
        statusPanel.Children.Add(_progress);
        statusPanel.Children.Add(_statusText);
        _statusPill = new Border
        {
            Background = AppTheme.AccentSoftBrush,
            BorderBrush = AppTheme.AccentStatusBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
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
            MinHeight = 120,
        };
        AppTheme.StyleTextBox(_textBox, multiline: true);
        _textBox.Background = AppTheme.FontPreviewGradientBrush;
        _textBox.BorderBrush = AppTheme.PreviewBorderBrush;
        _textBox.Padding = new Thickness(12, 10, 12, 10);
        _textBox.FontSize = 14;
        _textBox.TextWrapping = TextWrapping.Wrap;
        AutomationProperties.SetName(_textBox, Loc.T("OCR 结果文本"));
        Grid.SetRow(_textBox, 1);
        cardGrid.Children.Add(_textBox);

        _lineSectionTitle = new TextBlock
        {
            Text = Loc.T("逐行复制"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
            Margin = new Thickness(0, 10, 0, 4),
            VerticalAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(_lineSectionTitle, Loc.T("OCR 逐行复制标题"));
        var lineHeader = new Grid();
        lineHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        lineHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(_lineSectionTitle, 0);
        lineHeader.Children.Add(_lineSectionTitle);
        _lineHint = new TextBlock
        {
            Text = Loc.T("识别完成后在此列出每一行，点击「复制」复制该行"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 11.5,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(10, 10, 0, 4),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Grid.SetColumn(_lineHint, 1);
        lineHeader.Children.Add(_lineHint);
        Grid.SetRow(lineHeader, 2);
        cardGrid.Children.Add(lineHeader);

        _lineListPanel = new StackPanel();
        AutomationProperties.SetName(_lineListPanel, Loc.T("OCR 逐行容器"));
        var lineScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _lineListPanel,
            MinHeight = 100,
            CanContentScroll = false,
        };
        AutomationProperties.SetName(lineScroll, Loc.T("OCR 逐行列表"));
        Grid.SetRow(lineScroll, 3);
        cardGrid.Children.Add(lineScroll);

        return cardGrid;
    }

    private void ApplyStatusForKind()
    {
        switch (_statusKind)
        {
            case OcrStatusKind.Recognizing:
                _statusText.Text = Loc.T("正在识别文字…");
                _statusText.Foreground = AppTheme.AccentTextBrush;
                _statusIcon.Stroke = AppTheme.AccentBrush;
                _statusPill.Background = AppTheme.AccentSoftBrush;
                _statusPill.BorderBrush = AppTheme.AccentStatusBorderBrush;
                break;

            case OcrStatusKind.Failed:
            {
                ApplyStatusVisual(AppTheme.DangerBrush, error: true);
                OcrRecognitionResult result = _result ?? OcrRecognitionResult.Failure(string.Empty);
                _statusText.Text = result.LanguageNotice is { Length: > 0 } notice
                    ? $"{result.ErrorMessage ?? Loc.T("OCR 识别失败。")}{Loc.P($"（{notice}）", $" ({notice})")}"
                    : result.ErrorMessage ?? Loc.T("OCR 识别失败。");
                break;
            }

            case OcrStatusKind.NoText:
            {
                ApplyStatusVisual(AppTheme.DangerBrush, error: true);
                OcrRecognitionResult result = _result ?? OcrRecognitionResult.Failure(string.Empty);
                string baseMessage = Loc.T("未识别到文字（请检查选区是否包含清晰文字）。");
                _statusText.Text = result.LanguageFallback && result.LanguageNotice is { Length: > 0 } notice
                    ? $"{baseMessage} {notice}"
                    : baseMessage;
                break;
            }

            case OcrStatusKind.Success:
            {
                OcrRecognitionResult result = _result ?? OcrRecognitionResult.Failure(string.Empty);
                string scaledInfo = string.Empty;
                if (result.Scale.WasScaled)
                {
                    scaledInfo = Loc.F($"（原图 {result.Scale.SourceWidth}×{result.Scale.SourceHeight} 超出引擎上限，已缩小为 {result.Scale.TargetWidth}×{result.Scale.TargetHeight} 识别并映射回原图坐标）");
                }

                string baseStatus = Loc.F($"识别完成：{result.Lines.Count} 行、{result.Text.Length} 个字符 · 语言 {result.EngineLanguage}{scaledInfo}");
                if (result.LanguageFallback && result.LanguageNotice is { Length: > 0 } fallbackNotice)
                {
                    ApplyStatusVisual(AppTheme.WarningBrush, error: false, warningBackground: true);
                    _statusText.Text = $"{baseStatus} · {fallbackNotice}";
                }
                else
                {
                    ApplyStatusVisual(AppTheme.SuccessBrush, error: false);
                    _statusText.Text = baseStatus;
                }

                break;
            }

            case OcrStatusKind.CopyLineOk:
                ApplyStatusVisual(AppTheme.SuccessBrush, error: false);
                _statusText.Text = Loc.F($"已复制第 {_copyLineIndex} 行（{_copyChars} 个字符）到剪贴板。");
                break;

            case OcrStatusKind.CopyAllOk:
                ApplyStatusVisual(AppTheme.SuccessBrush, error: false);
                _statusText.Text = Loc.F($"已复制全部文字（{_copyChars} 个字符）到剪贴板。");
                break;

            case OcrStatusKind.CopyFailed:
                ApplyStatusVisual(AppTheme.DangerBrush, error: true);
                _statusText.Text = Loc.T("复制失败：") + _errorDetail;
                break;

            case OcrStatusKind.FailedException:
                ApplyStatusVisual(AppTheme.DangerBrush, error: true);
                _statusText.Text = Loc.T("OCR 识别失败：") + _errorDetail;
                break;
        }

        AutomationProperties.SetName(_statusText, _statusText.Text);
    }

    private void ApplyLineState()
    {
        switch (_lineState)
        {
            case OcrLineState.Initial:
                _lineSectionTitle.Text = Loc.T("逐行复制");
                _lineHint.Text = Loc.T("识别完成后在此列出每一行，点击「复制」复制该行");
                break;

            case OcrLineState.Populated:
                PopulateLines(_lines);
                break;

            case OcrLineState.Failed:
                _lineSectionTitle.Text = Loc.T("逐行复制");
                _lineHint.Text = Loc.T("OCR 识别失败，无逐行结果");
                break;

            case OcrLineState.NoText:
                _lineSectionTitle.Text = Loc.T("逐行复制");
                _lineHint.Text = Loc.T("未识别到文字，无逐行结果");
                break;
        }
    }

    private async Task RunRecognitionAsync()
    {
        try
        {
            OcrRecognitionResult result = await OcrService.RecognizeAsync(_image, _languageMode);
            if (_closed)
            {
                return;
            }

            _completed = true;
            _progress.Visibility = Visibility.Collapsed;
            _result = result;

            if (!result.Success)
            {
                _statusKind = OcrStatusKind.Failed;
                ApplyStatusForKind();
                _textBox.Text = string.Empty;
                _textBox.IsReadOnly = true;
                _copyButton.IsEnabled = false;
                _lineState = OcrLineState.Failed;
                ApplyLineState();
                AppLog.Info($"ocr panel result=failed requested={OcrLanguageModes.ToSettingsValue(_languageMode)} message={_statusText.Text}");
                return;
            }

            if (result.NoText)
            {
                _statusKind = OcrStatusKind.NoText;
                ApplyStatusForKind();
                _textBox.Text = string.Empty;
                _textBox.IsReadOnly = true;
                _copyButton.IsEnabled = false;
                _lineState = OcrLineState.NoText;
                ApplyLineState();
                AppLog.Info($"ocr panel result=no-text language={result.EngineLanguage} requested={OcrLanguageModes.ToSettingsValue(result.RequestedLanguage)} fallback={result.LanguageFallback}");
                return;
            }

            _recognizedText = result.Text;
            _lines = result.Lines;
            _textBox.Text = result.Text;
            _textBox.IsReadOnly = false;
            _copyButton.IsEnabled = true;
            _lineState = OcrLineState.Populated;
            ApplyLineState();
            _statusKind = OcrStatusKind.Success;
            ApplyStatusForKind();

            AppLog.Info($"ocr panel result=ok lines={result.Lines.Count} chars={result.Text.Length} language={result.EngineLanguage} requested={OcrLanguageModes.ToSettingsValue(result.RequestedLanguage)} fallback={result.LanguageFallback} scaled={result.Scale.WasScaled}");
        }
        catch (Exception ex)
        {
            if (_closed)
            {
                return;
            }

            _progress.Visibility = Visibility.Collapsed;
            _errorDetail = ex.Message;
            _statusKind = OcrStatusKind.FailedException;
            ApplyStatusForKind();
            _textBox.IsReadOnly = true;
            _copyButton.IsEnabled = false;
            _lineState = OcrLineState.Failed;
            ApplyLineState();
            AppLog.Error("ocr panel unhandled failure", ex);
        }
    }

    private void PopulateLines(IReadOnlyList<OcrLineData> lines)
    {
        _lineListPanel.Children.Clear();
        _lineSectionTitle.Text = Loc.F($"逐行复制（{lines.Count} 行）");
        _lineHint.Text = Loc.T("点击每行右侧「复制」复制该行原始识别结果");
        for (int i = 0; i < lines.Count; i++)
        {
            string lineText = lines[i].Text;
            int lineIndex = i;
            var row = new Border
            {
                Background = AppTheme.SurfaceMutedBrush,
                BorderBrush = AppTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 6, 7, 6),
                Margin = new Thickness(0, 0, 0, 6),
                SnapsToDevicePixels = true,
            };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var number = new TextBlock
            {
                Text = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                FontFamily = AppTheme.FontFamily,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.MutedBrush,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 5, 4, 0),
            };
            Grid.SetColumn(number, 0);
            grid.Children.Add(number);

            var textBlock = new TextBlock
            {
                Text = lineText,
                FontFamily = AppTheme.FontFamily,
                FontSize = 12.5,
                Foreground = AppTheme.TextBrush,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                LineHeight = 18,
            };
            AutomationProperties.SetName(textBlock, Loc.F($"OCR 行 {lineIndex + 1} 文本"));
            Grid.SetColumn(textBlock, 1);
            grid.Children.Add(textBlock);

            Button copyLineButton = AppTheme.CreateButton(Loc.T("复制"), AppButtonKind.Secondary, 58, 28);
            copyLineButton.Padding = new Thickness(6, 0, 6, 0);
            copyLineButton.FontSize = 12;
            copyLineButton.VerticalAlignment = VerticalAlignment.Center;
            AutomationProperties.SetName(copyLineButton, Loc.F($"复制第 {lineIndex + 1} 行"));
            copyLineButton.Click += (_, _) => CopyLine(lineIndex, lineText, copyLineButton);
            Grid.SetColumn(copyLineButton, 2);
            grid.Children.Add(copyLineButton);

            row.Child = grid;
            _lineListPanel.Children.Add(row);
        }
    }

    private void ApplyStatusVisual(Brush tone, bool error, bool warningBackground = false)
    {
        _statusText.Foreground = tone;
        _statusIcon.Stroke = tone;
        if (error)
        {
            _statusPill.Background = AppTheme.DangerSoftBrush;
            _statusPill.BorderBrush = AppTheme.DangerBorderBrush;
        }
        else if (warningBackground)
        {
            _statusPill.Background = AppTheme.WarningSoftBrush;
            _statusPill.BorderBrush = AppTheme.WarningBorderBrush;
        }
        else
        {
            _statusPill.Background = AppTheme.SuccessSoftBrush;
            _statusPill.BorderBrush = AppTheme.SuccessBorderBrush;
        }
    }

    private void CopyLine(int index, string lineText, Button button)
    {
        if (string.IsNullOrEmpty(lineText))
        {
            return;
        }

        try
        {
            ClipboardWriter.CopyText(lineText);
            _copyLineIndex = index + 1;
            _copyChars = lineText.Length;
            _statusKind = OcrStatusKind.CopyLineOk;
            ApplyStatusForKind();
            AppLog.Info($"ocr action=copy-line index={index + 1} chars={lineText.Length}");
            FlashButton(button);
        }
        catch (Exception ex)
        {
            _errorDetail = ex.Message;
            _statusKind = OcrStatusKind.CopyFailed;
            ApplyStatusForKind();
            AppLog.Error("ocr copy-line failed", ex);
        }
    }

    private void FlashButton(Button button)
    {
        if (_closed)
        {
            return;
        }

        button.Content = Loc.T("已复制");
        var timer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(1100) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (!_closed)
            {
                button.Content = Loc.T("复制");
            }
        };
        timer.Start();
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
            _copyChars = text.Length;
            _statusKind = OcrStatusKind.CopyAllOk;
            ApplyStatusForKind();
            bool edited = !string.Equals(text, _recognizedText, StringComparison.Ordinal);
            AppLog.Info($"ocr action=copy-all chars={text.Length} lines={text.Split('\n').Length} edited={edited}");
        }
        catch (Exception ex)
        {
            _errorDetail = ex.Message;
            _statusKind = OcrStatusKind.CopyFailed;
            ApplyStatusForKind();
            AppLog.Error("ocr copy-all failed", ex);
        }
    }
}
