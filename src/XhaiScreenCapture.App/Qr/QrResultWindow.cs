using System.Diagnostics;
using XhaiScreenCapture.Core.Ui;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Qr;

namespace XhaiScreenCapture.App.Qr;

/// <summary>
/// v0.17 二维码/条形码识别结果面板（风格 A，与 OCR 结果面板一致）：
/// 列出 1 条或多条内容；每条带「复制」，http/https 链接额外提供「打开链接」；底部「复制全部」（按行拼接）与「关闭」；
/// Esc/关闭按钮关闭面板后恢复覆盖层（或贴图）交互。全部控件使用中文 UIA 名。
/// </summary>
internal sealed class QrResultWindow : Window
{
    private enum QrStatusKind
    {
        Initial,
        CopyIndex,
        CopyAll,
        OpenUrl,
        NotHttp,
        CopyFailed,
        OpenFailed,
    }

    private readonly IReadOnlyList<string> _contents;
    private readonly IReadOnlyList<string> _formats;
    private QrStatusKind _statusKind = QrStatusKind.Initial;
    private int _copyIndex;
    private int _copyCount;
    private int _copyChars;
    private int _openIndex;
    private string _errorDetail = string.Empty;
    private TextBlock _statusText = null!;
    private Border _statusPill = null!;
    private System.Windows.Shapes.Path _statusIcon = null!;
    private Button _copyAllButton = null!;
    private Button _closeButton = null!;
    private bool _closed;

    public QrResultWindow(IReadOnlyList<string> contents, IReadOnlyList<string>? formats = null)
    {
        ArgumentNullException.ThrowIfNull(contents);
        _contents = contents;
        _formats = formats ?? Array.Empty<string>();

        Width = 720;
        Height = 560;
        MinWidth = 560;
        MinHeight = 420;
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
        Win11Window.Prepare(this, backdrop, mica: false, resizeBorderThickness: 6);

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

    /// <summary>v0.24：界面语言即时预览时原地刷新全部本地化文案/UIA 名，保留已识别内容与操作状态。</summary>
    public void RefreshLanguage()
    {
        if (_closed)
        {
            return;
        }

        BuildUi();
        ApplyStatusForKind();
    }

    private Grid BuildUi()
    {
        Title = AppBrand.WindowTitle(Loc.T("二维码识别结果"));
        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Win11Window.TitleBarHeight) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid titleBar = Win11Window.CreateTitleBar(this, Title, Loc.T("关闭二维码结果窗口"));
        Grid.SetRow(titleBar, 0);
        layout.Children.Add(titleBar);

        var root = new Grid { Margin = new Thickness(22, 8, 22, 18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(root, 1);
        layout.Children.Add(root);

        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var logoTile = AppTheme.CreateIconTile("M2.5 2.5 H6.2 V6.2 H2.5 Z M3.4 3.4 H5.3 V5.3 H3.4 Z M9.8 2.5 H13.5 V6.2 H9.8 Z M10.7 3.4 H12.6 V5.3 H10.7 Z M2.5 9.8 H6.2 V13.5 H2.5 Z M3.4 10.7 H5.3 V12.6 H3.4 Z M9.8 9.8 H11.2 V11.2 H9.8 Z M12.2 9.8 H13.5 V11.2 H12.2 Z M11.1 11.1 H12.5 V12.5 H11.1 Z M12.6 12.2 H13.5 V13.5 H12.6 Z M9.8 12.4 H10.7 V13.5 H9.8 Z", 38, 20);
        logoTile.Margin = new Thickness(0, 0, 12, 0);
        header.Children.Add(logoTile);
        var headerStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        headerStack.Children.Add(new TextBlock
        {
            Text = Loc.T("识别二维码 / 条形码"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 19,
            FontWeight = FontWeights.ExtraBold,
            Foreground = AppTheme.TextBrush,
        });
        headerStack.Children.Add(new TextBlock
        {
            Text = Loc.T("本地解码选区原图（不含标注），支持 QR、EAN-13、Code128 等常见格式"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(0, 2, 0, 0),
        });
        header.Children.Add(headerStack);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        var card = AppTheme.CreateCard(BuildCardContent(), padding: 14, marginBottom: 0);
        card.VerticalAlignment = VerticalAlignment.Stretch;
        Grid.SetRow(card, 1);
        root.Children.Add(card);

        var footer = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var hint = new TextBlock
        {
            Text = Loc.T("提示：每项可单独复制；http/https 链接可直接用默认浏览器打开；Esc 关闭后继续之前的操作。"),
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
        _copyAllButton = AppTheme.CreateButton(Loc.T("复制全部"), AppButtonKind.Primary, 94, 36);
        _copyAllButton.Padding = new Thickness(12, 0, 12, 0);
        _copyAllButton.IsEnabled = _contents.Count > 0;
        AutomationProperties.SetName(_copyAllButton, Loc.T("复制全部"));
        _copyAllButton.Click += (_, _) => CopyAll();
        buttons.Children.Add(_copyAllButton);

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

    private void ApplyStatusForKind()
    {
        switch (_statusKind)
        {
            case QrStatusKind.Initial:
                if (_contents.Count == 0)
                {
                    SetStatus(Loc.T("未识别到二维码或条形码"), error: true);
                }
                else
                {
                    string formatText = _formats.Count > 0 ? $"（{string.Join(" / ", _formats)}）" : string.Empty;
                    SetStatus(Loc.F($"识别完成：共 {_contents.Count} 条内容{formatText}"), error: false);
                }

                break;

            case QrStatusKind.CopyIndex:
                SetStatus(Loc.F($"已复制第 {_copyIndex} 条（{_copyChars} 个字符）到剪贴板。"), error: false);
                break;

            case QrStatusKind.CopyAll:
                SetStatus(Loc.F($"已复制全部 {_copyCount} 条内容（{_copyChars} 个字符）到剪贴板。"), error: false);
                break;

            case QrStatusKind.OpenUrl:
                SetStatus(Loc.F($"已用默认浏览器打开第 {_openIndex} 条链接。"), error: false);
                break;

            case QrStatusKind.NotHttp:
                SetStatus(Loc.T("该内容不是 http/https 链接，无法打开。"), error: true);
                break;

            case QrStatusKind.CopyFailed:
                SetStatus(Loc.T("复制失败：") + _errorDetail, error: true);
                break;

            case QrStatusKind.OpenFailed:
                SetStatus(Loc.T("打开链接失败：") + _errorDetail, error: true);
                break;
        }
    }

    private UIElement BuildCardContent()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        _statusIcon = AppTheme.CreateIcon("M9 2.5 A6.5 6.5 0 1 1 8.99 2.5 Z M6.6 9 L8.4 10.8 L11.5 7.2", 14, AppTheme.SuccessBrush, 1.8);
        _statusIcon.Width = 14;
        _statusIcon.Height = 14;
        _statusIcon.Margin = new Thickness(0, 0, 6, 0);
        _statusIcon.VerticalAlignment = VerticalAlignment.Center;
        _statusText = new TextBlock
        {
            Text = string.Empty,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.SuccessBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        };
        AutomationProperties.SetName(_statusText, Loc.T("二维码状态"));
        var statusPanel = new StackPanel { Orientation = Orientation.Horizontal };
        statusPanel.Children.Add(_statusIcon);
        statusPanel.Children.Add(_statusText);
        _statusPill = new Border
        {
            Background = AppTheme.SuccessSoftBrush,
            BorderBrush = AppTheme.SuccessBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 7, 10, 7),
            Margin = new Thickness(0, 0, 0, 10),
            Child = statusPanel,
            SnapsToDevicePixels = true,
        };
        Grid.SetRow(_statusPill, 0);
        grid.Children.Add(_statusPill);

        var list = new StackPanel();
        AutomationProperties.SetName(list, Loc.T("二维码结果列表"));
        if (_contents.Count == 0)
        {
            list.Children.Add(new TextBlock
            {
                Text = Loc.T("未识别到二维码或条形码"),
                FontFamily = AppTheme.FontFamily,
                FontSize = 13,
                Foreground = AppTheme.MutedBrush,
                Margin = new Thickness(4, 12, 4, 12),
            });
            SetStatus(Loc.T("未识别到二维码或条形码"), error: true);
        }
        else
        {
            string formatText = _formats.Count > 0 ? $"（{string.Join(" / ", _formats)}）" : string.Empty;
            SetStatus(Loc.F($"识别完成：共 {_contents.Count} 条内容{formatText}"), error: false);
        }

        for (int i = 0; i < _contents.Count; i++)
        {
            string content = _contents[i];
            int index = i;
            var itemBorder = new Border
            {
                Background = AppTheme.SurfaceMutedBrush,
                BorderBrush = AppTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(11, 9, 9, 9),
                Margin = new Thickness(0, 0, 0, 8),
                SnapsToDevicePixels = true,
            };
            var itemGrid = new Grid();
            itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var contentStack = new StackPanel();
            contentStack.Children.Add(new TextBlock
            {
                Text = Loc.F($"内容 {index + 1}"),
                FontFamily = AppTheme.FontFamily,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.MutedBrush,
                Margin = new Thickness(0, 0, 0, 3),
            });
            var textBox = new TextBox
            {
                Text = content,
                IsReadOnly = true,
                IsReadOnlyCaretVisible = true,
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Padding = new Thickness(0),
                FontFamily = new FontFamily("Consolas, Cascadia Mono, Microsoft YaHei UI"),
                FontSize = 13,
                Foreground = AppTheme.TextBrush,
                TextWrapping = TextWrapping.Wrap,
                VerticalContentAlignment = VerticalAlignment.Top,
            };
            AutomationProperties.SetName(textBox, Loc.F($"二维码内容 {index + 1}"));
            contentStack.Children.Add(textBox);
            Grid.SetColumn(contentStack, 0);
            itemGrid.Children.Add(contentStack);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            Button copyButton = AppTheme.CreateButton(Loc.T("复制"), AppButtonKind.Secondary, 62, 32);
            copyButton.Padding = new Thickness(8, 0, 8, 0);
            copyButton.Margin = new Thickness(0, 0, 6, 0);
            Button? openButton = null;
            if (QrContents.IsHttpUrl(content))
            {
                openButton = AppTheme.CreateButton(Loc.T("打开链接"), AppButtonKind.Primary, 86, 32);
                openButton.Padding = new Thickness(8, 0, 8, 0);
                openButton.Margin = new Thickness(0, 0, 6, 0);
                Button capturedOpen = openButton;
                openButton.Click += (_, _) => OpenLink(index, capturedOpen);
                actions.Children.Add(openButton);
            }

            Button capturedCopy = copyButton;
            copyButton.Click += (_, _) => CopyItem(index, capturedCopy);
            actions.Children.Add(copyButton);
            Grid.SetColumn(actions, 1);
            itemGrid.Children.Add(actions);

            // 先加入按钮再设置 UIA 名（避免与按钮内容文本重名）。
            AutomationProperties.SetName(copyButton, Loc.F($"复制第 {index + 1} 条"));
            if (openButton is not null)
            {
                AutomationProperties.SetName(openButton, Loc.F($"打开第 {index + 1} 条链接"));
            }

            itemBorder.Child = itemGrid;
            list.Children.Add(itemBorder);
        }

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = list,
            CanContentScroll = false,
        };
        AutomationProperties.SetName(scroll, Loc.T("二维码结果列表"));
        Grid.SetRow(scroll, 1);
        grid.Children.Add(scroll);

        return grid;
    }

    private void SetStatus(string message, bool error)
    {
        Brush tone = error ? AppTheme.DangerBrush : AppTheme.SuccessBrush;
        _statusText.Text = message;
        _statusText.Foreground = tone;
        _statusIcon.Stroke = tone;
        _statusPill.Background = error ? AppTheme.DangerSoftBrush : AppTheme.SuccessSoftBrush;
        _statusPill.BorderBrush = error ? AppTheme.DangerBorderBrush : AppTheme.SuccessBorderBrush;
        AutomationProperties.SetName(_statusPill, message);
    }

    private void CopyItem(int index, Button button)
    {
        if (index < 0 || index >= _contents.Count)
        {
            return;
        }

        string content = _contents[index];
        try
        {
            ClipboardWriter.CopyText(content);
            _copyIndex = index + 1;
            _copyChars = content.Length;
            _statusKind = QrStatusKind.CopyIndex;
            ApplyStatusForKind();
            AppLog.Info($"qr action=copy-index index={index + 1} chars={content.Length}");
            FlashButton(button, Loc.T("已复制"));
        }
        catch (Exception ex)
        {
            _errorDetail = ex.Message;
            _statusKind = QrStatusKind.CopyFailed;
            ApplyStatusForKind();
            AppLog.Error("qr copy-index failed", ex);
        }
    }

    private void OpenLink(int index, Button button)
    {
        if (index < 0 || index >= _contents.Count)
        {
            return;
        }

        string url = _contents[index].Trim();
        if (!QrContents.IsHttpUrl(url))
        {
            _statusKind = QrStatusKind.NotHttp;
            ApplyStatusForKind();
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            _openIndex = index + 1;
            _statusKind = QrStatusKind.OpenUrl;
            ApplyStatusForKind();
            AppLog.Info($"qr action=open-url index={index + 1} url=\"{url}\"");
            FlashButton(button, Loc.T("已打开"));
        }
        catch (Exception ex)
        {
            _errorDetail = ex.Message;
            _statusKind = QrStatusKind.OpenFailed;
            ApplyStatusForKind();
            AppLog.Error("qr open-url failed", ex);
        }
    }

    private void CopyAll()
    {
        if (_contents.Count == 0)
        {
            return;
        }

        string text = QrContents.JoinForCopy(_contents);
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        try
        {
            ClipboardWriter.CopyText(text);
            _copyCount = _contents.Count;
            _copyChars = text.Length;
            _statusKind = QrStatusKind.CopyAll;
            ApplyStatusForKind();
            AppLog.Info($"qr action=copy-all count={_contents.Count} chars={text.Length}");
        }
        catch (Exception ex)
        {
            _errorDetail = ex.Message;
            _statusKind = QrStatusKind.CopyFailed;
            ApplyStatusForKind();
            AppLog.Error("qr copy-all failed", ex);
        }
    }

    private void FlashButton(Button button, string temporaryText)
    {
        if (_closed)
        {
            return;
        }

        string original = button.Content as string ?? Loc.T("复制");
        button.Content = temporaryText;
        var timer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(1100) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (!_closed)
            {
                button.Content = original;
            }
        };
        timer.Start();
    }
}
