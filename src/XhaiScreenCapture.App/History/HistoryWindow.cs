using System.Diagnostics;
using XhaiScreenCapture.Core.Ui;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.History;

namespace XhaiScreenCapture.App.History;

/// <summary>
/// v0.15 截图历史面板（风格 A · 精致浅色，独立窗口 860×560，可滚动）：
/// 缩略图网格显示时间/尺寸/类型；选中后可复制图像、贴图、打开所在文件夹、另存为、上传到图床、删除；另有清空历史与关闭。
/// 数据来自 ScreenshotHistoryStore，操作后即时刷新列表与空状态「暂无截图历史」。
/// </summary>
internal sealed class HistoryWindow : Window
{
    private readonly ScreenshotHistoryStore _store;
    private readonly Action<BitmapSource> _onPin;
    private readonly Func<string?> _saveDirectoryProvider;
    private readonly Func<string?> _fileNameTemplateProvider;
    private readonly Action<HistoryEntry> _onUploadRequested;
    private readonly string? _initialSelectionId;

    private readonly ListBox _list;
    private readonly StackPanel _emptyPanel;
    private readonly TextBlock _countText;
    private readonly TextBlock _statusText;
    private readonly Button _copyButton;
    private readonly Button _pinButton;
    private readonly Button _openFolderButton;
    private readonly Button _saveAsButton;
    private readonly Button _uploadButton;
    private readonly Button _deleteButton;
    private readonly Button _clearButton;
    private readonly Button _closeButton;

    private IReadOnlyList<HistoryEntry> _entries = Array.Empty<HistoryEntry>();
    private string? _selectedId;
    private bool _reloading;

    public HistoryWindow(
        ScreenshotHistoryStore store,
        Action<BitmapSource> onPin,
        Func<string?> saveDirectoryProvider,
        Func<string?> fileNameTemplateProvider,
        Action<HistoryEntry>? onUploadRequested = null,
        string? initialSelectionId = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(onPin);
        ArgumentNullException.ThrowIfNull(saveDirectoryProvider);
        ArgumentNullException.ThrowIfNull(fileNameTemplateProvider);
        _store = store;
        _onPin = onPin;
        _saveDirectoryProvider = saveDirectoryProvider;
        _fileNameTemplateProvider = fileNameTemplateProvider;
        _onUploadRequested = onUploadRequested ?? (_ => { });
        _initialSelectionId = initialSelectionId;

        Title = Loc.F($"截图历史 - {AppBrand.Name}");
        Width = 860;
        Height = 560;
        SizeToContent = SizeToContent.Manual;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = true;
        FontFamily = AppTheme.FontFamily;
        FontSize = 13;
        Foreground = AppTheme.TextBrush;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        var layout = new Grid { Focusable = true, FocusVisualStyle = null };
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Win11Window.TitleBarHeight) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        Grid titleBar = Win11Window.CreateTitleBar(this, Title, Loc.T("关闭历史窗口"));
        Grid.SetRow(titleBar, 0);
        layout.Children.Add(titleBar);

        var body = new Grid { Margin = new Thickness(22, 4, 22, 16) };
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(body, 1);
        layout.Children.Add(body);

        // 页头：图标块 + 标题/说明 + 数量胶囊
        var header = new Grid { Margin = new Thickness(2, 2, 2, 10) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var iconTile = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(12),
            Background = AppTheme.TileBackgroundBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Child = AppTheme.CreateIcon("M3 4.5 H15 V13.5 H3 Z M5.5 4.5 V2.8 H13.5 V4.5 M7 8.4 L9 10.4 L12.5 6.6", 19, AppTheme.AccentBrush, 1.6),
            SnapsToDevicePixels = true,
        };
        Grid.SetColumn(iconTile, 0);
        header.Children.Add(iconTile);

        var titleStack = new StackPanel { Margin = new Thickness(11, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        titleStack.Children.Add(new TextBlock
        {
            Text = Loc.T("截图历史"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 19,
            FontWeight = FontWeights.ExtraBold,
            Foreground = AppTheme.TextBrush,
            LineHeight = 24,
        });
        titleStack.Children.Add(new TextBlock
        {
            Text = Loc.T("记录最近 50 条成功输出的 PNG；选中条目后可复制、贴图、打开位置、另存为、上传到图床或删除。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 17,
            Margin = new Thickness(0, 1, 0, 0),
        });
        Grid.SetColumn(titleStack, 1);
        header.Children.Add(titleStack);

        _countText = new TextBlock
        {
            Text = Loc.T("共 0 条"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.ChipForegroundBrush,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var countPill = new Border
        {
            Background = AppTheme.ChipBackgroundBrush,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(10, 4, 10, 5),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _countText,
            SnapsToDevicePixels = true,
        };
        Grid.SetColumn(countPill, 2);
        header.Children.Add(countPill);
        Grid.SetRow(header, 0);
        body.Children.Add(header);

        // 主卡片：列表 + 空状态
        _list = new ListBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            FocusVisualStyle = null,
            SelectionMode = SelectionMode.Single,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            ItemContainerStyle = BuildItemStyle(),
            ItemsPanel = BuildWrapPanel(),
            Visibility = Visibility.Collapsed,
        };
        AutomationProperties.SetName(_list, Loc.T("历史列表"));
        ScrollViewer.SetVerticalScrollBarVisibility(_list, ScrollBarVisibility.Auto);
        ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        _list.SelectionChanged += (_, _) => UpdateActionState();

        _emptyPanel = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
        };
        _emptyPanel.Children.Add(new Border
        {
            Width = 54,
            Height = 54,
            CornerRadius = new CornerRadius(18),
            Background = AppTheme.TileBackgroundBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = AppTheme.CreateIcon("M3 4.5 H15 V13.5 H3 Z M5.5 4.5 V2.8 H13.5 V4.5 M7.5 8.4 H12.5 M7.5 10.8 H11", 24, AppTheme.AccentBrush, 1.6),
            SnapsToDevicePixels = true,
        });
        var emptyText = new TextBlock
        {
            Text = Loc.T("暂无截图历史"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextSecondaryBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 12, 0, 0),
        };
        AutomationProperties.SetName(emptyText, Loc.T("暂无截图历史"));
        _emptyPanel.Children.Add(emptyText);
        _emptyPanel.Children.Add(new TextBlock
        {
            Text = Loc.T("完成截图复制、保存、长截图、贴图另存为或全屏复制后，历史记录会出现在这里。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            MaxWidth = 360,
            Margin = new Thickness(0, 5, 0, 0),
        });

        var cardContent = new Grid();
        cardContent.Children.Add(_list);
        cardContent.Children.Add(_emptyPanel);
        var card = new Border
        {
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.CardBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(8, 8, 4, 8),
            Effect = AppTheme.HistoryCardShadow,
            Child = cardContent,
            SnapsToDevicePixels = true,
        };
        Grid.SetRow(card, 1);
        body.Children.Add(card);

        // 状态行
        _statusText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(4, 6, 0, 2),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Visibility = Visibility.Collapsed,
        };
        AutomationProperties.SetName(_statusText, Loc.T("历史状态信息"));
        Grid.SetRow(_statusText, 2);
        body.Children.Add(_statusText);

        // 操作栏
        var actions = new Grid { Margin = new Thickness(0, 6, 0, 0) };
        actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        actions.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var leftActions = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _copyButton = CreateActionButton(Loc.T("复制图像"), AppButtonKind.Primary, Loc.T("复制图像"));
        _copyButton.Click += (_, _) => CopySelected();
        leftActions.Children.Add(_copyButton);

        _pinButton = CreateActionButton(Loc.T("贴图"), AppButtonKind.Secondary, Loc.T("贴图"));
        _pinButton.Click += (_, _) => PinSelected();
        leftActions.Children.Add(_pinButton);

        _openFolderButton = CreateActionButton(Loc.T("打开所在文件夹"), AppButtonKind.Secondary, Loc.T("打开所在文件夹"));
        _openFolderButton.Click += (_, _) => OpenSelectedFolder();
        leftActions.Children.Add(_openFolderButton);

        _saveAsButton = CreateActionButton(Loc.T("另存为…"), AppButtonKind.Secondary, Loc.T("另存为"));
        _saveAsButton.Click += (_, _) => SaveSelectedAs();
        leftActions.Children.Add(_saveAsButton);

        _uploadButton = CreateActionButton(Loc.T("上传到图床"), AppButtonKind.Secondary, Loc.T("上传到图床"));
        _uploadButton.Click += (_, _) => UploadSelected();
        leftActions.Children.Add(_uploadButton);

        _deleteButton = CreateActionButton(Loc.T("删除"), AppButtonKind.Danger, Loc.T("删除"));
        _deleteButton.Click += (_, _) => DeleteSelected();
        leftActions.Children.Add(_deleteButton);

        Grid.SetColumn(leftActions, 0);
        actions.Children.Add(leftActions);

        var rightActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _clearButton = CreateActionButton(Loc.T("清空历史"), AppButtonKind.Ghost, Loc.T("清空历史"));
        _clearButton.Click += (_, _) => ClearAll();
        rightActions.Children.Add(_clearButton);

        _closeButton = CreateActionButton(Loc.T("关闭"), AppButtonKind.Secondary, Loc.T("关闭"));
        _closeButton.Margin = new Thickness(6, 0, 0, 0);
        _closeButton.Click += (_, _) => Close();
        rightActions.Children.Add(_closeButton);

        Grid.SetColumn(rightActions, 1);
        actions.Children.Add(rightActions);
        Grid.SetRow(actions, 3);
        body.Children.Add(actions);

        Grid backdrop = AppTheme.CreateStyleABackdrop(layout);
        Content = backdrop;
        Win11Window.Prepare(this, backdrop, mica: false, resizeBorderThickness: 0);
        Icon = AppIcon.Get(32);

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        };
        Loaded += (_, _) =>
        {
            Reload(selectId: _initialSelectionId);
            if (_entries.Count > 0)
            {
                _list.Focus();
            }
            else
            {
                _closeButton.Focus();
            }
        };
    }

    private Button CreateActionButton(string content, AppButtonKind kind, string automationName)
    {
        Button button = AppTheme.CreateButton(content, kind, null, 34);
        button.Padding = new Thickness(12, 0, 12, 0);
        button.Margin = new Thickness(0, 0, 6, 0);
        AutomationProperties.SetName(button, automationName);
        return button;
    }

    private static Style BuildItemStyle()
    {
        var style = new Style(typeof(ListBoxItem));
        style.Setters.Add(new Setter(WidthProperty, 372.0));
        style.Setters.Add(new Setter(MarginProperty, new Thickness(5)));
        style.Setters.Add(new Setter(PaddingProperty, new Thickness(0)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(TemplateProperty, BuildItemTemplate()));
        style.Setters.Add(new Setter(CursorProperty, Cursors.Hand));
        return style;
    }

    private static ControlTemplate BuildItemTemplate()
    {
        var template = new ControlTemplate(typeof(ListBoxItem));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "bd" };
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
        border.SetValue(Border.PaddingProperty, new Thickness(10));
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(ContentPresenter.ContentProperty, new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(presenter);
        template.VisualTree = border;

        var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.ThemeBinding("SurfaceMuted")) { TargetName = "bd" });
        hover.Setters.Add(new Setter(Border.BorderBrushProperty, AppTheme.ThemeBinding("Border")) { TargetName = "bd" });
        template.Triggers.Add(hover);

        var selected = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        selected.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.ThemeBinding("AccentSoft")) { TargetName = "bd" });
        selected.Setters.Add(new Setter(Border.BorderBrushProperty, AppTheme.ThemeBinding("Accent")) { TargetName = "bd" });
        template.Triggers.Add(selected);

        return template;
    }

    private static ItemsPanelTemplate BuildWrapPanel()
    {
        var factory = new FrameworkElementFactory(typeof(WrapPanel));
        factory.SetValue(WrapPanel.OrientationProperty, Orientation.Horizontal);
        return new ItemsPanelTemplate(factory);
    }

    /// <summary>当前选中历史条目 Id（v0.24：语言即时预览重开窗口时保持选中条目）。</summary>
    public string? SelectedId => _selectedId;

    /// <summary>供 App 在新增历史记录后刷新已打开面板（保留当前选中条目）。</summary>
    public void Reload() => Reload(_selectedId);

    private void Reload(string? selectId)
    {
        _reloading = true;
        try
        {
            HistoryLoadResult load = _store.Load();
            _entries = load.Entries;
            if (load.Warnings.Count > 0)
            {
                AppLog.Info($"history load warnings={load.Warnings.Count} corrupt={load.IndexCorrupt} rebuilt={load.Rebuilt}");
            }

            _list.Items.Clear();
            int index = 0;
            ListBoxItem? toSelect = null;
            foreach (HistoryEntry entry in _entries)
            {
                index++;
                var item = new ListBoxItem
                {
                    Content = BuildItemContent(entry, index),
                    Tag = entry,
                };
                AutomationProperties.SetName(item, Loc.F($"历史条目 {index}"));
                _list.Items.Add(item);
                if (selectId is not null && string.Equals(entry.Id, selectId, StringComparison.Ordinal))
                {
                    toSelect = item;
                }
            }

            bool hasEntries = _entries.Count > 0;
            _list.Visibility = hasEntries ? Visibility.Visible : Visibility.Collapsed;
            _emptyPanel.Visibility = hasEntries ? Visibility.Collapsed : Visibility.Visible;
            _countText.Text = Loc.F($"共 {_entries.Count} 条");
            AutomationProperties.SetName(_countText, Loc.F($"历史数量 {_entries.Count}"));
            if (toSelect is not null)
            {
                _list.SelectedItem = toSelect;
                toSelect.BringIntoView();
            }
            else if (_list.SelectedItem is null)
            {
                _selectedId = null;
            }
        }
        finally
        {
            _reloading = false;
        }

        UpdateActionState();
    }

    private UIElement BuildItemContent(HistoryEntry entry, int index)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var thumbBorder = new Border
        {
            Width = 126,
            Height = 78,
            CornerRadius = new CornerRadius(8),
            Background = AppTheme.ChipBackgroundBrush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            ClipToBounds = true,
            VerticalAlignment = VerticalAlignment.Center,
            Child = CreateThumbnailFromStore(entry),
            SnapsToDevicePixels = true,
        };
        Grid.SetColumn(thumbBorder, 0);
        grid.Children.Add(thumbBorder);

        var info = new StackPanel { Margin = new Thickness(11, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var topRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        topRow.Children.Add(new Border
        {
            Background = SourceBackground(entry.Source),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(7, 2, 7, 3),
            Child = new TextBlock
            {
                Text = SourceDisplayName(entry.Source),
                FontFamily = AppTheme.FontFamily,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.AccentTextBrush,
            },
        });
        topRow.Children.Add(new TextBlock
        {
            Text = $"  #{index}",
            FontFamily = AppTheme.FontFamily,
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
        });
        info.Children.Add(topRow);

        DateTime localTime = entry.Timestamp.ToLocalTime().DateTime;
        info.Children.Add(new TextBlock
        {
            Text = localTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
            Margin = new Thickness(0, 6, 0, 0),
        });
        info.Children.Add(new TextBlock
        {
            Text = $"{entry.Width} × {entry.Height} px",
            FontFamily = AppTheme.FontFamily,
            FontSize = 11.5,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(0, 3, 0, 0),
        });

        Grid.SetColumn(info, 1);
        grid.Children.Add(info);
        return grid;
    }

    private static Brush SourceBackground(HistorySource source) => source switch
    {
        HistorySource.Pin => AppTheme.SuccessSoftBrush,
        HistorySource.Fullscreen => AppTheme.AccentSoftBrush,
        HistorySource.LongCapture => AppTheme.WarningSoftBrush,
        HistorySource.Gif => AppTheme.TileBackgroundBrush,
        _ => AppTheme.ChipBackgroundBrush,
    };

    public static string SourceDisplayName(HistorySource source) => source switch
    {
        HistorySource.LongCapture => Loc.T("长截图"),
        HistorySource.Pin => Loc.T("贴图"),
        HistorySource.Fullscreen => Loc.T("全屏"),
        HistorySource.Gif => Loc.P("动图", "GIF"),
        _ => Loc.T("截图"),
    };

    private UIElement CreateThumbnailFromStore(HistoryEntry entry)
    {
        try
        {
            if (!_store.TryGetPngPath(entry, out string path) || !File.Exists(path))
            {
                return PlaceholderThumb();
            }

            byte[] bytes = File.ReadAllBytes(path);
            using var stream = new MemoryStream(bytes, writable: false);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.DecodePixelWidth = 252;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return new Image
            {
                Source = image,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(3),
                SnapsToDevicePixels = true,
            };
        }
        catch (Exception ex)
        {
            AppLog.Error($"history thumbnail failed id={entry.Id}", ex);
            return PlaceholderThumb();
        }
    }

    private static UIElement PlaceholderThumb() => new TextBlock
    {
        Text = Loc.T("无法加载"),
        FontFamily = AppTheme.FontFamily,
        FontSize = 11,
        Foreground = AppTheme.MutedBrush,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };

    private HistoryEntry? SelectedEntry =>
        (_list.SelectedItem as ListBoxItem)?.Tag as HistoryEntry;

    private void UpdateActionState()
    {
        if (_reloading)
        {
            return;
        }

        HistoryEntry? selected = SelectedEntry;
        _selectedId = selected?.Id;
        bool hasSelection = selected is not null && _entries.Count > 0;
        _copyButton.IsEnabled = hasSelection;
        _pinButton.IsEnabled = hasSelection;
        _openFolderButton.IsEnabled = hasSelection;
        _saveAsButton.IsEnabled = hasSelection;
        _uploadButton.IsEnabled = hasSelection;
        _deleteButton.IsEnabled = hasSelection;
        _clearButton.IsEnabled = _entries.Count > 0;
    }

    private void SetStatus(string message, bool error = false)
    {
        _statusText.Text = message;
        _statusText.Foreground = error ? AppTheme.DangerBrush : AppTheme.MutedBrush;
        _statusText.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
        AutomationProperties.SetName(_statusText, string.IsNullOrEmpty(message) ? Loc.T("历史状态信息") : Loc.F($"历史状态信息 {message}"));
    }

    private BitmapSource? LoadEntryImage(HistoryEntry entry)
    {
        if (!_store.TryGetPngPath(entry, out string path) || !File.Exists(path))
        {
            SetStatus(Loc.T("文件不存在或已被移动。"), error: true);
            AppLog.Info($"history missing file id={entry.Id}");
            return null;
        }

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            using var stream = new MemoryStream(bytes, writable: false);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex)
        {
            AppLog.Error($"history load image failed id={entry.Id}", ex);
            SetStatus(Loc.T("读取图像失败：") + ex.Message, error: true);
            return null;
        }
    }

    private void CopySelected()
    {
        HistoryEntry? entry = SelectedEntry;
        if (entry is null)
        {
            return;
        }

        BitmapSource? image = LoadEntryImage(entry);
        if (image is null)
        {
            return;
        }

        try
        {
            if (entry.Source == HistorySource.Gif && _store.TryGetGifPath(entry, out string gifPath) && File.Exists(gifPath))
            {
                ClipboardWriter.CopyGif(gifPath, image);
                AppLog.Info($"history action=copy-gif id={entry.Id} width={image.PixelWidth} height={image.PixelHeight} gif=\"{Path.GetFileName(gifPath)}\"");
                SetStatus(Loc.F($"已复制 GIF 与首帧到剪贴板（{image.PixelWidth} × {image.PixelHeight}）"));
                return;
            }

            ClipboardWriter.Copy(image);
            AppLog.Info($"history action=copy id={entry.Id} width={image.PixelWidth} height={image.PixelHeight}");
            SetStatus(Loc.F($"已复制图像到剪贴板（{image.PixelWidth} × {image.PixelHeight}）"));
        }
        catch (Exception ex)
        {
            AppLog.Error("history copy failed", ex);
            SetStatus(Loc.T("复制图像失败：") + ex.Message, error: true);
        }
    }

    private void PinSelected()
    {
        HistoryEntry? entry = SelectedEntry;
        if (entry is null)
        {
            return;
        }

        BitmapSource? image = LoadEntryImage(entry);
        if (image is null)
        {
            return;
        }

        try
        {
            _onPin(image);
            AppLog.Info($"history action=pin id={entry.Id} width={image.PixelWidth} height={image.PixelHeight}");
            SetStatus(Loc.F($"已创建贴图（{image.PixelWidth} × {image.PixelHeight}）"));
        }
        catch (Exception ex)
        {
            AppLog.Error("history pin failed", ex);
            SetStatus(Loc.T("创建贴图失败：") + ex.Message, error: true);
        }
    }

    private void OpenSelectedFolder()
    {
        HistoryEntry? entry = SelectedEntry;
        if (entry is null)
        {
            return;
        }

        if (!_store.TryGetPngPath(entry, out string path) || !File.Exists(path))
        {
            SetStatus(Loc.T("文件不存在或已被移动。"), error: true);
            return;
        }

        if (entry.Source == HistorySource.Gif && _store.TryGetGifPath(entry, out string gifPath) && File.Exists(gifPath))
        {
            path = gifPath;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{path}\"",
                UseShellExecute = true,
            });
            AppLog.Info($"history action=open-folder id={entry.Id}");
            SetStatus(Loc.T("已在文件资源管理器中打开所在位置。"));
        }
        catch (Exception ex)
        {
            AppLog.Error("history open folder failed", ex);
            SetStatus(Loc.T("打开所在文件夹失败：") + ex.Message, error: true);
        }
    }

    private void SaveSelectedAs()
    {
        HistoryEntry? entry = SelectedEntry;
        if (entry is null)
        {
            return;
        }

        bool isGif = entry.Source == HistorySource.Gif && _store.TryGetGifPath(entry, out string gifSourcePath) && File.Exists(gifSourcePath);
        if (!isGif && (!_store.TryGetPngPath(entry, out _) || !File.Exists(Path.Combine(_store.DirectoryPath, entry.FileName))))
        {
            SetStatus(Loc.T("文件不存在或已被移动。"), error: true);
            return;
        }

        string sourcePath = isGif ? Path.Combine(_store.DirectoryPath, entry.GifFileName!) : Path.Combine(_store.DirectoryPath, entry.FileName);
        string directory = CaptureNaming.ResolveSaveDirectory(_saveDirectoryProvider());
        CaptureFileType type = entry.Source switch
        {
            HistorySource.LongCapture => CaptureFileType.LongScreenshot,
            HistorySource.Pin => CaptureFileType.Pin,
            HistorySource.Gif => CaptureFileType.Gif,
            _ => CaptureFileType.Screenshot,
        };
        string defaultName = isGif
            ? CaptureNaming.FormatGifFileName(entry.Timestamp.ToLocalTime().DateTime, _fileNameTemplateProvider(), CaptureNaming.NextSequence(), entry.Width, entry.Height, null, null)
            : CaptureNaming.FormatFileName(entry.Timestamp.ToLocalTime().DateTime, type, _fileNameTemplateProvider(), CaptureNaming.NextSequence(), SaveFormat.Png, entry.Width, entry.Height, null, null);
        var dialog = new SaveFileDialog
        {
            Title = isGif ? Loc.T("历史动图另存为 GIF") : Loc.T("历史截图另存为 PNG"),
            Filter = isGif ? Loc.T("GIF 图片 (*.gif)|*.gif") : Loc.T("PNG 图片 (*.png)|*.png"),
            DefaultExt = isGif ? ".gif" : ".png",
            AddExtension = true,
            OverwritePrompt = true,
            // v0.18：历史记录固定保存 PNG 副本（不跟随保存格式）；GIF 条目另存为 GIF 文件；{w}/{h}=历史条目尺寸，{window}/{app} 为空。
            FileName = defaultName,
            InitialDirectory = Directory.Exists(directory) ? directory : string.Empty,
            RestoreDirectory = true,
        };

        bool? accepted;
        try
        {
            accepted = dialog.ShowDialog(this);
        }
        catch (Exception ex)
        {
            AppLog.Error("history save dialog failed", ex);
            SetStatus(Loc.T("打开另存为对话框失败：") + ex.Message, error: true);
            return;
        }

        if (accepted != true)
        {
            return;
        }

        string targetPath = isGif
            ? (dialog.FileName.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) ? dialog.FileName : dialog.FileName + ".gif")
            : CaptureNaming.EnsurePngExtension(dialog.FileName);
        try
        {
            File.Copy(sourcePath, targetPath, overwrite: true);
            AppLog.Info($"history action={(isGif ? "save-as-gif" : "save-as")} id={entry.Id} path=\"{targetPath}\"");
            SetStatus(Loc.F($"已另存为：{Path.GetFileName(targetPath)}"));
        }
        catch (Exception ex)
        {
            AppLog.Error("history save-as failed", ex);
            SetStatus(Loc.T("另存为失败：") + ex.Message, error: true);
        }
    }

    private void UploadSelected()
    {
        HistoryEntry? entry = SelectedEntry;
        if (entry is null)
        {
            return;
        }

        if (!_store.TryGetPngPath(entry, out string path) || !File.Exists(path))
        {
            SetStatus(Loc.T("文件不存在或已被移动。"), error: true);
            AppLog.Info($"history missing file id={entry.Id}");
            return;
        }

        AppLog.Info($"history action=upload id={entry.Id} width={entry.Width} height={entry.Height} source={HistorySources.ToSettingsValue(entry.Source)}");
        SetStatus(Loc.T("正在上传到图床…（结果见托盘气泡）"));
        try
        {
            _onUploadRequested(entry);
        }
        catch (Exception ex)
        {
            AppLog.Error("history upload dispatch failed", ex);
            SetStatus(Loc.T("上传失败：") + ex.Message, error: true);
        }
    }

    private void DeleteSelected()
    {
        HistoryEntry? entry = SelectedEntry;
        if (entry is null)
        {
            return;
        }

        string id = entry.Id;
        bool ok = _store.Delete(id);
        AppLog.Info($"history action=delete id={id} ok={ok}");
        Reload(selectId: null);
        SetStatus(ok ? Loc.T("已删除该条历史。") : Loc.T("删除失败（条目可能已被移除）。"), error: !ok);
    }

    private void ClearAll()
    {
        if (_entries.Count == 0)
        {
            return;
        }

        int removed = _store.Clear();
        AppLog.Info($"history action=clear removed={removed}");
        Reload(selectId: null);
        SetStatus(Loc.F($"已清空历史（删除 {removed} 个 PNG）。"));
    }
}
