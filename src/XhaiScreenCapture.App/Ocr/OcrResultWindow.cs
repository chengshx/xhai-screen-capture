using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.Core.Ocr;

namespace XhaiScreenCapture.App.Ocr;

/// <summary>
/// OCR 结果面板（普通 WPF 模态窗口，置顶显示在冻结覆盖层上方）：
/// 打开即显示进度并异步识别；完成后显示可选择的按行文本，支持「复制全部」到剪贴板文本与「关闭」；
/// 识别中/无文字/失败均给出明确提示。Esc 或「关闭」只关闭面板，覆盖层保持原选区与标注，可继续操作或再按 Esc 取消截图。
/// </summary>
internal sealed class OcrResultWindow : Window
{
    private static readonly FontFamily UiFontFamily = new("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
    private static readonly Brush TextBrush = FrozenBrush(0xFF, 0x1C, 0x1F, 0x27);
    private static readonly Brush MutedBrush = FrozenBrush(0xFF, 0x62, 0x6B, 0x7A);
    private static readonly Brush ErrorBrush = FrozenBrush(0xFF, 0xD7, 0x00, 0x15);
    private static readonly Brush SuccessBrush = FrozenBrush(0xFF, 0x1B, 0x8A, 0x3A);
    private static readonly Brush AccentBrush = FrozenBrush(0xFF, 0x0A, 0x84, 0xFF);
    private static readonly ControlTemplate ButtonTemplate = BuildButtonTemplate();

    private readonly BitmapSource _image;
    private readonly TextBlock _statusText;
    private readonly ProgressBar _progress;
    private readonly TextBox _textBox;
    private readonly Button _copyButton;
    private readonly Button _closeButton;

    private bool _closed;
    private bool _completed;

    public OcrResultWindow(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        _image = image;

        Title = "文字识别结果";
        Width = 620;
        Height = 470;
        MinWidth = 480;
        MinHeight = 340;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.CanResize;
        Background = FrozenBrush(0xFF, 0xF4, 0xF5, 0xF8);
        FontFamily = UiFontFamily;
        FontSize = 13;
        Foreground = TextBrush;
        UseLayoutRounding = true;

        var root = new Grid { Margin = new Thickness(18, 16, 18, 16) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // 标题与状态
        var header = new StackPanel();
        header.Children.Add(new TextBlock
        {
            Text = "提取文字（Windows OCR）",
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = TextBrush,
            Margin = new Thickness(0, 0, 0, 8),
        });

        var statusRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        _progress = new ProgressBar
        {
            IsIndeterminate = true,
            Width = 110,
            Height = 6,
            Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = AccentBrush,
            Background = FrozenBrush(0xFF, 0xDC, 0xE0, 0xE6),
            BorderThickness = new Thickness(0),
        };
        AutomationProperties.SetName(_progress, "OCR 进度");
        statusRow.Children.Add(_progress);

        _statusText = new TextBlock
        {
            Text = "正在识别文字…",
            Foreground = MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        };
        AutomationProperties.SetName(_statusText, "OCR 状态");
        statusRow.Children.Add(_statusText);
        header.Children.Add(statusRow);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        // 可选择的识别文本
        _textBox = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalContentAlignment = VerticalAlignment.Top,
            FontFamily = UiFontFamily,
            FontSize = 14,
            Foreground = TextBrush,
            Background = Brushes.White,
            BorderBrush = FrozenBrush(0xFF, 0xC5, 0xCA, 0xD3),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10, 8, 10, 8),
            IsReadOnlyCaretVisible = true,
        };
        AutomationProperties.SetName(_textBox, "OCR 结果文本");
        Grid.SetRow(_textBox, 1);
        root.Children.Add(_textBox);

        // 底部按钮
        var footer = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var hint = new TextBlock
        {
            Text = "提示：可直接在文本框中选择部分文字复制；Esc 关闭面板后仍可继续截图操作。",
            Foreground = MutedBrush,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0),
        };
        Grid.SetColumn(hint, 0);
        footer.Children.Add(hint);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _copyButton = CreateButton("复制全部", accent: true, width: 92);
        _copyButton.IsEnabled = false;
        AutomationProperties.SetName(_copyButton, "复制全部");
        _copyButton.Click += (_, _) => CopyAll();
        buttons.Children.Add(_copyButton);

        _closeButton = CreateButton("关闭", accent: false, width: 84);
        _closeButton.Margin = new Thickness(0);
        _closeButton.IsCancel = true;
        AutomationProperties.SetName(_closeButton, "关闭");
        _closeButton.Click += (_, _) => Close();
        buttons.Children.Add(_closeButton);
        Grid.SetColumn(buttons, 1);
        footer.Children.Add(buttons);

        Grid.SetRow(footer, 2);
        root.Children.Add(footer);
        Content = root;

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
                _statusText.Text = result.ErrorMessage ?? "OCR 识别失败。";
                _statusText.Foreground = ErrorBrush;
                _textBox.Text = string.Empty;
                _copyButton.IsEnabled = false;
                AppLog.Info($"ocr panel result=failed message={_statusText.Text}");
                return;
            }

            if (result.NoText)
            {
                _statusText.Text = "未识别到文字（请检查选区是否包含清晰文字）。";
                _statusText.Foreground = ErrorBrush;
                _textBox.Text = string.Empty;
                _copyButton.IsEnabled = false;
                AppLog.Info($"ocr panel result=no-text language={result.EngineLanguage}");
                return;
            }

            _textBox.Text = result.Text;
            _copyButton.IsEnabled = true;
            _statusText.Foreground = SuccessBrush;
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
            _statusText.Text = "OCR 识别失败：" + ex.Message;
            _statusText.Foreground = ErrorBrush;
            _copyButton.IsEnabled = false;
            AppLog.Error("ocr panel unhandled failure", ex);
        }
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
            _statusText.Text = $"已复制全部文字（{text.Length} 个字符）到剪贴板。";
            _statusText.Foreground = SuccessBrush;
            AppLog.Info($"ocr action=copy-all chars={text.Length} lines={text.Split('\n').Length}");
        }
        catch (Exception ex)
        {
            _statusText.Text = "复制失败：" + ex.Message;
            _statusText.Foreground = ErrorBrush;
            AppLog.Error("ocr copy-all failed", ex);
        }
    }

    private static Button CreateButton(string text, bool accent, double width) => new()
    {
        Content = text,
        Width = width,
        Height = 32,
        Margin = new Thickness(0, 0, 8, 0),
        Padding = new Thickness(10, 0, 10, 0),
        FontFamily = UiFontFamily,
        FontSize = 13,
        Foreground = accent ? Brushes.White : TextBrush,
        Background = accent ? AccentBrush : Brushes.White,
        BorderBrush = accent ? AccentBrush : FrozenBrush(0xFF, 0xC5, 0xCA, 0xD3),
        BorderThickness = new Thickness(1),
        Template = ButtonTemplate,
        Cursor = Cursors.Hand,
        IsEnabled = true,
    };

    private static ControlTemplate BuildButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(ContentPresenter.ContentProperty, new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        template.VisualTree = border;

        var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(OpacityProperty, 0.84));
        template.Triggers.Add(hover);
        var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(OpacityProperty, 0.66));
        template.Triggers.Add(pressed);
        var disabled = new Trigger { Property = IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(OpacityProperty, 0.38));
        template.Triggers.Add(disabled);
        return template;
    }

    private static Brush FrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
