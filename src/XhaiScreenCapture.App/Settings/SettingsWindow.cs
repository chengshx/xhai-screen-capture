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
using Microsoft.Win32;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Hotkey;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.App.Settings;

/// <summary>保存设置回调结果：成功时 DialogResult=true 并关闭窗口；失败时窗口保持打开并显示 Message。</summary>
internal sealed record SettingsApplyResult(bool Success, string Message, string? Warning = null)
{
    public static SettingsApplyResult Ok(string message = "设置已保存", string? warning = null) => new(true, message, warning);

    public static SettingsApplyResult Fail(string message) => new(false, message);
}

/// <summary>
/// 普通 WPF 设置窗口（v0.7 方案 A：900×600 DIP 固定尺寸，左侧 198 DIP 导航 + 右侧内容页 + 底部固定取消/保存）：
/// 5 个分类（截图与热键 / 保存 / 功能开关 / 界面与外观 / 关于），切换分类保留所有未保存输入；
/// 热键区实时探测占用并显示醒目警告、禁止保存被占用热键；界面字体下拉支持输入筛选与预览；
/// 功能开关使用 Win11 胶囊 ToggleSwitch；保存统一应用（重注册热键、自启、界面字体、写盘），失败保持窗口并提示。
/// </summary>
internal sealed class SettingsWindow : Window
{
    private const double WindowWidthDip = 900;
    private const double WindowHeightDip = 600;
    private const double NavWidthDip = 198;

    private enum StatusTone
    {
        Muted,
        Success,
        Warning,
        Danger,
    }

    private enum SettingsPage
    {
        Hotkey,
        Save,
        Switches,
        Appearance,
        About,
    }

    private static readonly (string NavName, string Title, string Subtitle, string IconPath)[] PageMeta =
    {
        (
            "设置分类 截图与热键",
            "截图与热键",
            "点击“保存”后立即生效并写入 settings.json；点击“取消”或关闭窗口不修改任何设置。",
            "M2.5 5 V2.8 H4.7 M9.8 2.8 H12 V5 M12 9.2 V11.4 H9.8 M4.7 11.4 H2.5 V9.2 M4.2 7.1 H10.3 M7.2 4.4 V9.8"
        ),
        (
            "设置分类 保存",
            "保存",
            "保存目录用于截图 / 长截图 / 贴图的另存为对话框；留空使用 Windows“图片”默认目录。",
            "M2.2 4.4 A1 1 0 0 1 3.2 3.4 H5.6 L6.8 4.8 H10.8 A1 1 0 0 1 11.8 5.8 V10.8 A1 1 0 0 1 10.8 11.8 H3.2 A1 1 0 0 1 2.2 10.8 Z"
        ),
        (
            "设置分类 功能开关",
            "功能开关",
            "控制开机启动、放大镜、选区边缘/窗口吸附与吸附阈值。",
            "M2.5 4 H5 M7 4 H11.5 M2.5 8 H7.5 M9.5 8 H11.5 M4 2 V6 M8 6 V10"
        ),
        (
            "设置分类 界面与外观",
            "界面与外观",
            "选择界面字体（默认等线），以及截图工具栏是否显示文字标签。",
            "M3 12 L6 2.8 H8.2 L11.2 12 M4.3 8.8 H9.9 M8.6 12 H11.2"
        ),
        (
            "设置分类 关于",
            "关于",
            "版本、功能简介与项目代号。",
            "M7 1.7 A5.3 5.3 0 1 1 6.99 1.7 Z M7 6.2 V10 M7 4.2 V4.4"
        ),
    };

    private readonly Func<AppSettings, bool, SettingsApplyResult> _apply;
    private readonly string _defaultDirectory = CaptureNaming.GetDefaultDirectory();
    private readonly HotkeyGesture _initialHotkeyGesture;
    private readonly bool _initialHotkeyRegistered;
    private readonly IReadOnlyList<UiFontEntry> _installedFonts;

    private readonly Border _backdropRoot;
    private readonly TextBlock _pageTitle;
    private readonly TextBlock _pageSubtitle;
    private readonly Button[] _navButtons;
    private readonly UIElement[] _pageViews;

    private readonly TextBox _hotkeyBox;
    private readonly Button _recordButton;
    private readonly TextBlock _hotkeyStatus;
    private readonly Border _hotkeyWarningBorder;
    private readonly System.Windows.Shapes.Path _hotkeyWarningIcon;
    private readonly TextBlock _hotkeyWarningText;
    private readonly TextBox _saveDirBox;
    private readonly TextBlock _saveDirInfo;
    private readonly CheckBox _autostartBox;
    private readonly CheckBox _magnifierBox;
    private readonly CheckBox _snapBox;
    private readonly TextBox _thresholdBox;
    private readonly CheckBox _toolbarLabelsBox;
    private readonly TextBox _fontBox;
    private readonly Button _fontDropButton;
    private readonly Popup _fontPopup;
    private readonly ListBox _fontList;
    private readonly TextBlock _fontHint;
    private readonly Border _fontPreviewBorder;
    private readonly TextBlock _fontPreviewText;
    private readonly TextBlock _errorText;
    private readonly Button _saveButton;
    private readonly Button _cancelButton;

    private bool _recording;
    private string _hotkeyBeforeRecording = string.Empty;
    private bool _hotkeyAvailable = true;
    private bool _fontSyncing;

    public SettingsWindow(
        AppSettings current,
        bool autostartEnabledActual,
        bool hotkeyRegistered,
        Func<AppSettings, bool, SettingsApplyResult> apply)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(apply);
        _apply = apply;

        _initialHotkeyGesture = HotkeyGesture.TryParse(current.Hotkey, out HotkeyGesture parsedInitial, out _)
            ? parsedInitial
            : HotkeyGesture.Default;
        _initialHotkeyRegistered = hotkeyRegistered;
        _installedFonts = UiFontCatalog.Installed;

        Title = AppBrand.WindowTitle("设置");
        Width = WindowWidthDip;
        Height = WindowHeightDip;
        SizeToContent = SizeToContent.Manual;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = true;
        MaxWidth = SystemParameters.PrimaryScreenWidth;
        MaxHeight = SystemParameters.PrimaryScreenHeight;
        FontFamily = AppTheme.FontFamily;
        FontSize = 13;
        Foreground = AppTheme.TextBrush;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        // ---- 热键 ----
        _hotkeyBox = CreateTextBox("热键输入框");
        _hotkeyBox.HorizontalAlignment = HorizontalAlignment.Left;
        _hotkeyBox.Width = 220;
        _hotkeyBox.Height = 34;
        _hotkeyBox.MaxLength = 64;
        _hotkeyBox.Text = current.Hotkey;

        _recordButton = AppTheme.CreateButton("录制热键", AppButtonKind.Secondary, 92, 34);
        AutomationProperties.SetName(_recordButton, "录制热键");
        AppTheme.SetToolTip(_recordButton, "录制新的全局热键组合");
        _recordButton.Click += (_, _) =>
        {
            if (_recording)
            {
                StopRecording(restoreOriginal: false);
            }
            else
            {
                StartRecording();
            }
        };

        _hotkeyStatus = AppTheme.CreateText(string.Empty, 12.5, AppTheme.MutedBrush);
        _hotkeyStatus.LineHeight = 18;
        _hotkeyStatus.Margin = new Thickness(0, 8, 0, 0);

        _hotkeyWarningIcon = AppTheme.CreateIcon("M9 2.8 L15.8 14.2 H2.2 Z M9 7.2 V10.4 M9 12.2 V12.4", 18, AppTheme.DangerBrush, 1.8);
        _hotkeyWarningIcon.VerticalAlignment = VerticalAlignment.Top;
        _hotkeyWarningIcon.Margin = new Thickness(0, 1, 8, 0);
        _hotkeyWarningText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Medium,
            Foreground = AppTheme.DangerBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 19,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var bannerContent = new StackPanel { Orientation = Orientation.Horizontal };
        bannerContent.Children.Add(_hotkeyWarningIcon);
        bannerContent.Children.Add(_hotkeyWarningText);
        _hotkeyWarningBorder = new Border
        {
            Background = AppTheme.DangerSoftBrush,
            BorderBrush = AppTheme.DangerBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(11, 8, 11, 8),
            Margin = new Thickness(0, 10, 0, 0),
            Child = bannerContent,
            Visibility = Visibility.Collapsed,
            SnapsToDevicePixels = true,
        };

        // ---- 保存目录 ----
        _saveDirBox = CreateTextBox("保存目录输入框");
        _saveDirBox.Height = 34;
        _saveDirBox.MaxLength = 512;
        _saveDirBox.Text = current.SaveDirectory ?? string.Empty;
        _saveDirBox.TextChanged += (_, _) => UpdateSaveDirectoryInfo();
        _saveDirInfo = AppTheme.CreateText(string.Empty, 12, AppTheme.MutedBrush);
        _saveDirInfo.LineHeight = 19;
        _saveDirInfo.Margin = new Thickness(0, 12, 0, 0);
        UpdateSaveDirectoryInfo();

        // ---- 功能开关（Win11 胶囊 ToggleSwitch） ----
        _autostartBox = CreateCheckBox("开机自启（静默常驻托盘）", autostartEnabledActual, "开机自启");
        _magnifierBox = CreateCheckBox("显示放大镜（取色仍可按 C 使用）", current.Magnifier, "启用放大镜");
        _snapBox = CreateCheckBox("边缘与窗口吸附（拖拽/调整选区时；按住 Alt 临时禁用）", current.Snap, "启用边缘吸附");
        _thresholdBox = CreateTextBox("吸附阈值");
        _thresholdBox.Width = 64;
        _thresholdBox.Height = 34;
        _thresholdBox.MaxLength = 3;
        _thresholdBox.HorizontalAlignment = HorizontalAlignment.Left;
        _thresholdBox.Text = current.SnapThresholdPx.ToString(CultureInfo.InvariantCulture);
        _thresholdBox.IsEnabled = current.Snap;
        _snapBox.Checked += (_, _) => _thresholdBox.IsEnabled = true;
        _snapBox.Unchecked += (_, _) => _thresholdBox.IsEnabled = false;

        // ---- 界面与外观 ----
        _toolbarLabelsBox = CreateCheckBox("工具栏显示文字标签（默认仅显示图标 + 悬停提示）", current.ToolbarLabels, "工具栏显示文字标签");

        _fontBox = CreateTextBox("界面字体选择框");
        _fontBox.Width = 250;
        _fontBox.Height = 34;
        _fontBox.MaxLength = AppSettings.MaxUiFontLength;
        _fontBox.Text = current.UiFont;
        _fontBox.TextChanged += OnFontTextChanged;
        _fontBox.PreviewKeyDown += OnFontBoxPreviewKeyDown;
        AppTheme.SetToolTip(_fontBox, "输入字体名称筛选，或点击右侧按钮选择本机已安装字体");

        _fontDropButton = AppTheme.CreateButton(string.Empty, AppButtonKind.Secondary, 36, 34);
        _fontDropButton.Padding = new Thickness(0);
        _fontDropButton.Content = CreateChevronDownIcon();
        AutomationProperties.SetName(_fontDropButton, "展开字体列表");
        AppTheme.SetToolTip(_fontDropButton, "显示本机已安装字体列表");
        _fontDropButton.Click += (_, _) => ToggleFontPopup();

        _fontHint = AppTheme.CreateText(string.Empty, 12);
        _fontHint.LineHeight = 18;
        _fontHint.Margin = new Thickness(0, 8, 0, 0);

        _fontPreviewText = new TextBlock
        {
            Text = "便捷截屏小工具 · 字体预览 Aa 0123 你好世界",
            FontSize = 18,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        _fontPreviewBorder = new Border
        {
            Background = AppTheme.SurfaceMutedBrush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(12, 10, 12, 10),
            Margin = new Thickness(0, 10, 0, 0),
            Child = _fontPreviewText,
            SnapsToDevicePixels = true,
        };

        _fontList = new ListBox
        {
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            MaxHeight = 250,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            FocusVisualStyle = null,
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(_fontList, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(_fontList, ScrollBarVisibility.Auto);
        AutomationProperties.SetName(_fontList, "界面字体列表");
        _fontList.KeyDown += OnFontListKeyDown;

        _fontPopup = new Popup
        {
            PlacementTarget = _fontBox,
            Placement = PlacementMode.Bottom,
            VerticalOffset = 4,
            StaysOpen = false,
            AllowsTransparency = true,
            PopupAnimation = PopupAnimation.Fade,
        };
        _fontPopup.Child = new Border
        {
            Width = 330,
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.BorderStrongBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(4),
            Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Direction = 270, Opacity = 0.18, Color = Colors.Black },
            Child = _fontList,
        };

        // ---- 底部固定操作区 ----
        _errorText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            Foreground = AppTheme.DangerBrush,
            FontWeight = FontWeights.Medium,
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 19,
            Margin = new Thickness(0, 0, 0, 6),
            Visibility = Visibility.Collapsed,
        };
        AutomationProperties.SetName(_errorText, "设置错误信息");

        _saveButton = AppTheme.CreateButton("保存", AppButtonKind.Primary, 96, 36);
        _saveButton.IsDefault = true;
        AutomationProperties.SetName(_saveButton, "保存设置");
        _saveButton.Click += (_, _) => OnSave();

        _cancelButton = AppTheme.CreateButton("取消", AppButtonKind.Secondary, 88, 36);
        _cancelButton.IsCancel = true;
        _cancelButton.Margin = new Thickness(0, 0, 8, 0);
        AutomationProperties.SetName(_cancelButton, "取消设置");
        _cancelButton.Click += (_, _) => Close();

        _navButtons = new Button[PageMeta.Length];
        _pageViews = new UIElement[PageMeta.Length];
        _pageTitle = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 24,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
        };
        _pageSubtitle = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 19,
            Margin = new Thickness(0, 6, 0, 0),
        };

        Grid layout = BuildLayout(current);
        _backdropRoot = new Border { Child = layout };
        Content = _backdropRoot;
        Win11Window.Prepare(this, _backdropRoot, mica: true, resizeBorderThickness: 0);
        Icon = AppIcon.Get(32);

        _hotkeyBox.TextChanged += (_, _) =>
        {
            if (!_recording)
            {
                ValidateHotkey();
            }
        };

        PreviewKeyDown += OnWindowPreviewKeyDown;
        Loaded += (_, _) =>
        {
            SelectPage(SettingsPage.Hotkey, focusPrimary: false);
            _hotkeyBox.Focus();
            _hotkeyBox.CaretIndex = _hotkeyBox.Text.Length;
        };
        Deactivated += (_, _) =>
        {
            if (_fontPopup.IsOpen)
            {
                _fontPopup.IsOpen = false;
            }
        };

        UpdateFontPreview();
        ValidateHotkey();
    }

    // ------------------------------------------------------------------ 布局（方案 A）

    private Grid BuildLayout(AppSettings current)
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Win11Window.TitleBarHeight) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        Grid titleBar = Win11Window.CreateTitleBar(this, Title, "关闭设置窗口");
        Grid.SetRow(titleBar, 0);
        root.Children.Add(titleBar);

        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(NavWidthDip) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        Grid nav = BuildNavigation(out StackPanel navItems);
        navItems.Children.Add(CreateNavButton(0, PageMeta[0].NavName, PageMeta[0].IconPath));
        navItems.Children.Add(CreateNavButton(1, PageMeta[1].NavName, PageMeta[1].IconPath));
        navItems.Children.Add(CreateNavButton(2, PageMeta[2].NavName, PageMeta[2].IconPath));
        navItems.Children.Add(CreateNavButton(3, PageMeta[3].NavName, PageMeta[3].IconPath));
        navItems.Children.Add(CreateNavButton(4, PageMeta[4].NavName, PageMeta[4].IconPath));
        var navBorder = new Border
        {
            Background = AppTheme.FrozenBrush(0x66, 0xFF, 0xFF, 0xFF),
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(0, 0, 1, 0),
            Child = nav,
        };
        Grid.SetColumn(navBorder, 0);
        body.Children.Add(navBorder);

        // 右侧：固定标题 + 可滚动页面 + 固定底部操作栏
        var right = new Grid();
        right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new StackPanel { Margin = new Thickness(28, 20, 28, 12) };
        header.Children.Add(_pageTitle);
        header.Children.Add(_pageSubtitle);
        Grid.SetRow(header, 0);
        right.Children.Add(header);

        var pageHost = new Grid { Margin = new Thickness(0) };
        _pageViews[0] = CreatePageScroll(BuildHotkeyPage(current));
        _pageViews[1] = CreatePageScroll(BuildSavePage());
        _pageViews[2] = CreatePageScroll(BuildSwitchesPage());
        _pageViews[3] = CreatePageScroll(BuildAppearancePage());
        _pageViews[4] = CreatePageScroll(BuildAboutPage());
        for (int i = 0; i < _pageViews.Length; i++)
        {
            _pageViews[i].Visibility = i == 0 ? Visibility.Visible : Visibility.Collapsed;
            pageHost.Children.Add(_pageViews[i]);
        }

        Grid.SetRow(pageHost, 1);
        right.Children.Add(pageHost);

        var footerBorder = new Border
        {
            Background = Brushes.Transparent,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(28, 10, 26, 14),
        };
        var footer = new StackPanel();
        footer.Children.Add(_errorText);
        var footerRow = new Grid();
        footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var footerHint = new TextBlock
        {
            Text = "修改后点「保存」统一生效；切换左侧栏目不会丢失未保存的修改。",
            FontFamily = AppTheme.FontFamily,
            FontSize = 11.5,
            Foreground = AppTheme.MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 12, 0),
            LineHeight = 17,
        };
        Grid.SetColumn(footerHint, 0);
        footerRow.Children.Add(footerHint);
        var buttonRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttonRow.Children.Add(_cancelButton);
        buttonRow.Children.Add(_saveButton);
        Grid.SetColumn(buttonRow, 1);
        footerRow.Children.Add(buttonRow);
        footer.Children.Add(footerRow);
        footerBorder.Child = footer;
        Grid.SetRow(footerBorder, 2);
        right.Children.Add(footerBorder);

        Grid.SetColumn(right, 1);
        body.Children.Add(right);
        Grid.SetRow(body, 1);
        root.Children.Add(body);

        return root;
    }

    private Button CreateNavButton(int index, string automationName, string iconPath)
    {
        Button button = AppTheme.CreateNavigationButton(PageMeta[index].Title, iconPath, automationName);
        button.Click += (_, _) =>
        {
            if (_recording)
            {
                StopRecording(restoreOriginal: false);
            }

            SelectPage((SettingsPage)index, focusPrimary: false);
        };
        _navButtons[index] = button;
        return button;
    }

    private Grid BuildNavigation(out StackPanel navItems)
    {
        var nav = new Grid();
        nav.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        nav.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        nav.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 4, 10, 16) };
        Image? iconImage = AppIcon.CreateImage(30);
        if (iconImage is not null)
        {
            iconImage.Margin = new Thickness(0, 0, 10, 0);
            iconImage.VerticalAlignment = VerticalAlignment.Center;
            brand.Children.Add(iconImage);
        }
        else
        {
            var logo = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(7),
                Background = new LinearGradientBrush(Color.FromRgb(0x0B, 0x3E, 0x8C), Color.FromRgb(0x1E, 0x9F, 0xD8), new Point(0, 0), new Point(1, 1)),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = AppTheme.CreateIcon("M4 6 V4 H6 M10 4 H12 V6 M12 10 V12 H10 M6 12 H4 V10 M6 8 H10", 16, Brushes.White, 1.6),
            };
            brand.Children.Add(logo);
        }

        brand.Children.Add(new TextBlock
        {
            Text = AppBrand.Name,
            FontFamily = AppTheme.FontFamily,
            FontSize = 14.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        Grid.SetRow(brand, 0);
        nav.Children.Add(brand);

        navItems = new StackPanel { Margin = new Thickness(0, 2, 0, 0) };
        Grid.SetRow(navItems, 1);
        nav.Children.Add(navItems);

        string version = GetVersion();
        var versionText = new TextBlock
        {
            Text = $"{AppBrand.Name} v{version}",
            FontFamily = AppTheme.FontFamily,
            FontSize = 11.5,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(18, 0, 10, 16),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        AutomationProperties.SetName(versionText, $"版本 {version}");
        Grid.SetRow(versionText, 2);
        nav.Children.Add(versionText);

        return nav;
    }

    private static ScrollViewer CreatePageScroll(UIElement content) => new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        Focusable = false,
        Padding = new Thickness(28, 0, 28, 12),
        Content = content,
    };

    private UIElement BuildHotkeyPage(AppSettings current)
    {
        var hotkeyRow = new WrapPanel { Orientation = Orientation.Horizontal };
        _hotkeyBox.Margin = new Thickness(0, 0, 8, 0);
        hotkeyRow.Children.Add(_hotkeyBox);
        hotkeyRow.Children.Add(_recordButton);

        var stack = new StackPanel();
        stack.Children.Add(CreateFieldLabel("当前热键"));
        stack.Children.Add(hotkeyRow);
        stack.Children.Add(_hotkeyWarningBorder);
        stack.Children.Add(_hotkeyStatus);
        stack.Children.Add(CreateHint(
            $"当前生效热键：{current.Hotkey}（{(_initialHotkeyRegistered ? "已成功注册" : "当前未注册")}）。输入或录制新热键时会立即检测占用；被占用或格式无效时红色提醒并禁止保存，原热键保持不变。保存时若注册失败也会回滚并提示。",
            marginTop: 10));
        stack.Children.Add(CreateHint("支持 Ctrl / Alt / Shift / Win 与主键组成，例如 Alt+A、Ctrl+Shift+F9；录制时按 Esc 取消。", marginTop: 2));

        var card = AppTheme.CreateCard(stack, padding: 20, marginBottom: 0);
        return card;
    }

    private UIElement BuildSavePage()
    {
        var dirGrid = new Grid();
        dirGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        dirGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _saveDirBox.Margin = new Thickness(0, 0, 8, 0);
        Grid.SetColumn(_saveDirBox, 0);
        dirGrid.Children.Add(_saveDirBox);
        var dirButtons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (UIElement child in BuildDirectoryButtons())
        {
            dirButtons.Children.Add(child);
        }

        Grid.SetColumn(dirButtons, 1);
        dirGrid.Children.Add(dirButtons);
        var stack = new StackPanel();
        stack.Children.Add(CreateFieldLabel("保存目录"));
        stack.Children.Add(dirGrid);
        stack.Children.Add(_saveDirInfo);
        stack.Children.Add(CreateHint("更改… 选择文件夹；恢复默认清空自定义目录。保存后立即用于后续截图、长截图与贴图另存为。", marginTop: 8));

        return AppTheme.CreateCard(stack, padding: 20, marginBottom: 0);
    }

    private UIElement BuildSwitchesPage()
    {
        var stack = new StackPanel();
        stack.Children.Add(CreateSwitchRow(_autostartBox, "写入当前用户启动项（HKCU\\…\\Run\\XhaiScreenCapture），登录后带 --autostart 静默常驻托盘；关闭时仅删除本应用的值。"));
        stack.Children.Add(CreateSwitchRow(_magnifierBox, "关闭后截图时不显示放大镜面板；按 C 仍可复制光标像素色值。"));
        stack.Children.Add(CreateSwitchRow(_snapBox, "拖拽/调整选区时自动吸附屏幕边缘与窗口边缘；按住 Alt 可临时禁用吸附。"));

        var thresholdRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(52, 2, 0, 0) };
        thresholdRow.Children.Add(new TextBlock
        {
            Text = "吸附阈值（物理像素，1–32）：",
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
        });
        thresholdRow.Children.Add(_thresholdBox);
        thresholdRow.Children.Add(new TextBlock
        {
            Text = "默认 8",
            FontFamily = AppTheme.FontFamily,
            Foreground = AppTheme.MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
            FontSize = 12,
        });
        stack.Children.Add(thresholdRow);
        stack.Children.Add(CreateHint("吸附阈值越大越容易吸附；仅在开启“边缘与窗口吸附”时可编辑。", marginTop: 8));

        return AppTheme.CreateCard(stack, padding: 20, marginBottom: 0);
    }

    private UIElement BuildAppearancePage()
    {
        var fontRow = new WrapPanel { Orientation = Orientation.Horizontal };
        _fontBox.Margin = new Thickness(0, 0, 6, 0);
        _fontDropButton.Margin = new Thickness(0, 0, 8, 0);
        fontRow.Children.Add(_fontBox);
        fontRow.Children.Add(_fontDropButton);
        Button resetFontButton = AppTheme.CreateButton($"恢复默认（{AppBrand.DefaultUiFont}）", AppButtonKind.Secondary, 138, 34);
        AutomationProperties.SetName(resetFontButton, $"恢复默认（{AppBrand.DefaultUiFont}）");
        AppTheme.SetToolTip(resetFontButton, $"恢复默认界面字体：{AppBrand.DefaultUiFont}");
        resetFontButton.Click += (_, _) => ResetFontToDefault();
        fontRow.Children.Add(resetFontButton);

        var appearance = new StackPanel();
        appearance.Children.Add(CreateFieldLabel("界面字体"));
        appearance.Children.Add(fontRow);
        appearance.Children.Add(_fontHint);
        appearance.Children.Add(_fontPreviewBorder);
        appearance.Children.Add(CreateHint(
            "界面字体应用于设置页、OCR 结果面板、长截图 HUD、工具栏文字/提示与消息框；托盘原生菜单跟随系统字体。默认等线，本机缺失时自动回退并提示。",
            marginTop: 10));
        appearance.Children.Add(new Border
        {
            Height = 1,
            Background = AppTheme.BorderBrush,
            Margin = new Thickness(0, 16, 0, 14),
        });
        appearance.Children.Add(CreateSwitchRow(_toolbarLabelsBox, "默认关闭：工具栏仅显示图标，悬停显示名称与快捷键；打开后在图标旁同时显示文字标签，窄选区下自动换行。"));

        return AppTheme.CreateCard(appearance, padding: 20, marginBottom: 0);
    }

    private UIElement BuildAboutPage()
    {
        string version = GetVersion();
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        FrameworkElement iconElement;
        Image? iconImage = AppIcon.CreateImage(64);
        if (iconImage is not null)
        {
            iconImage.VerticalAlignment = VerticalAlignment.Top;
            iconElement = iconImage;
        }
        else
        {
            iconElement = new Border
            {
                Width = 64,
                Height = 64,
                CornerRadius = new CornerRadius(14),
                Background = new LinearGradientBrush(Color.FromRgb(0x0B, 0x3E, 0x8C), Color.FromRgb(0x1E, 0x9F, 0xD8), new Point(0, 0), new Point(1, 1)),
                VerticalAlignment = VerticalAlignment.Top,
                Child = AppTheme.CreateIcon("M5 7 V5 H7 M13 5 H15 V7 M15 13 V15 H13 M7 15 H5 V13 M7 10 H13 M10 7 V13", 24, Brushes.White, 2),
            };
        }

        Grid.SetColumn(iconElement, 0);
        grid.Children.Add(iconElement);

        var stack = new StackPanel { Margin = new Thickness(18, 0, 0, 0) };
        stack.Children.Add(new TextBlock
        {
            Text = $"{AppBrand.Name} v{version}",
            FontFamily = AppTheme.FontFamily,
            FontWeight = FontWeights.SemiBold,
            FontSize = 18,
            Foreground = AppTheme.TextBrush,
        });
        stack.Children.Add(new TextBlock
        {
            Text = "Windows 桌面截图工具（C# WPF · .NET 10 · 仅 Windows）",
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(0, 6, 0, 0),
        });
        stack.Children.Add(CreateHint(
            "功能简介：默认热键 Alt+A；截图时按 C 复制光标像素色值（#RRGGBB）；长截图 L、贴图 P、提取文字 O（Windows OCR）。",
            marginTop: 16));
        stack.Children.Add(CreateHint("项目代号：xhai-screen-capture", marginTop: 6, marginBottom: 0));
        Grid.SetColumn(stack, 1);
        grid.Children.Add(stack);

        var card = AppTheme.CreateCard(grid, padding: 22, marginBottom: 0);
        AutomationProperties.SetName(card, "关于信息");
        return card;
    }

    private static TextBlock CreateFieldLabel(string text) => new()
    {
        Text = text,
        FontFamily = AppTheme.FontFamily,
        FontSize = 13,
        FontWeight = FontWeights.Medium,
        Foreground = AppTheme.TextBrush,
        Margin = new Thickness(0, 0, 0, 7),
    };

    private static UIElement CreateSwitchRow(CheckBox box, string hint)
    {
        box.Margin = new Thickness(0, 0, 0, 0);
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
        stack.Children.Add(box);
        stack.Children.Add(CreateHint(hint, marginTop: 5, marginBottom: 0, small: true, indent: 52));
        return stack;
    }

    private static StackPanel CreateHint(string text, double marginTop = 5, double marginBottom = 4, bool small = false, double indent = 0, double marginLeft = 0, double marginRight = 0) => new()
    {
        Margin = new Thickness(0, marginTop, 0, marginBottom),
        Children =
        {
            new TextBlock
            {
                Text = text,
                FontFamily = AppTheme.FontFamily,
                Foreground = AppTheme.MutedBrush,
                FontSize = small ? 12 : 12.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(indent + marginLeft, 0, marginRight, 0),
                LineHeight = 18,
            },
        },
    };

    private IEnumerable<UIElement> BuildDirectoryButtons()
    {
        Button browse = AppTheme.CreateButton("更改…", AppButtonKind.Secondary, 78, 34);
        browse.Margin = new Thickness(0, 0, 8, 0);
        AutomationProperties.SetName(browse, "更改保存目录");
        browse.Click += (_, _) => BrowseSaveDirectory();

        Button reset = AppTheme.CreateButton("恢复默认", AppButtonKind.Ghost, 88, 34);
        reset.Margin = new Thickness(0);
        AutomationProperties.SetName(reset, "恢复默认目录");
        reset.Click += (_, _) => _saveDirBox.Text = string.Empty;

        return new UIElement[] { browse, reset };
    }

    private TextBox CreateTextBox(string automationName)
    {
        var box = new TextBox { MaxLength = 512 };
        AppTheme.StyleTextBox(box);
        AutomationProperties.SetName(box, automationName);
        return box;
    }

    private CheckBox CreateCheckBox(string text, bool isChecked, string automationName)
    {
        var box = new CheckBox
        {
            Content = text,
            IsChecked = isChecked,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        AppTheme.StyleToggleSwitch(box);
        AutomationProperties.SetName(box, automationName);
        return box;
    }

    private static string GetVersion() =>
        typeof(SettingsWindow).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            is [System.Reflection.AssemblyInformationalVersionAttribute info] && !string.IsNullOrWhiteSpace(info.InformationalVersion)
            ? info.InformationalVersion.Split('+')[0]
            : AppBrand.Version;

    // ------------------------------------------------------------------ 分类切换

    private void SelectPage(SettingsPage page, bool focusPrimary)
    {
        if (page != SettingsPage.Appearance && _fontPopup.IsOpen)
        {
            _fontPopup.IsOpen = false;
        }

        int selected = (int)page;
        for (int i = 0; i < _pageViews.Length; i++)
        {
            _pageViews[i].Visibility = i == selected ? Visibility.Visible : Visibility.Collapsed;
            AppTheme.SetNavigationActive(_navButtons[i], i == selected);
        }

        _pageTitle.Text = PageMeta[selected].Title;
        _pageSubtitle.Text = PageMeta[selected].Subtitle;
        AutomationProperties.SetName(_pageTitle, $"页面标题 {PageMeta[selected].Title}");

        if (focusPrimary)
        {
            switch (page)
            {
                case SettingsPage.Hotkey:
                    _hotkeyBox.Focus();
                    break;
                case SettingsPage.Save:
                    _saveDirBox.Focus();
                    break;
                case SettingsPage.Switches:
                    _thresholdBox.Focus();
                    break;
                case SettingsPage.Appearance:
                    _fontBox.Focus();
                    break;
            }
        }
    }

    // ------------------------------------------------------------------ 热键状态 / 实时探测

    private void ValidateHotkey()
    {
        if (_recording)
        {
            return;
        }

        string text = _hotkeyBox.Text.Trim();
        if (!HotkeyGesture.TryParse(text, out HotkeyGesture gesture, out string parseError))
        {
            _hotkeyAvailable = false;
            ShowHotkeyBanner($"热键无效：{parseError}", danger: true);
            SetHotkeyStatus("保存已禁用：请修正热键格式；原热键保持不变。", StatusTone.Danger);
            _saveButton.IsEnabled = false;
            return;
        }

        string display = gesture.ToDisplayString();
        if (_initialHotkeyRegistered && gesture == _initialHotkeyGesture)
        {
            _hotkeyAvailable = true;
            HideHotkeyBanner();
            SetHotkeyStatus($"当前热键 {display} 已正常注册。", StatusTone.Muted);
            _saveButton.IsEnabled = true;
            return;
        }

        HotkeyProbeResult probe = HotkeyProbe.Probe(gesture);
        bool sameAsInitial = gesture == _initialHotkeyGesture;
        AppLog.Info($"hotkey probe gesture={display} available={probe.Available} err={probe.Error} sameAsInitial={sameAsInitial} initialRegistered={_initialHotkeyRegistered}");

        if (probe.Available)
        {
            _hotkeyAvailable = true;
            if (sameAsInitial && !_initialHotkeyRegistered)
            {
                ShowHotkeyBanner($"当前热键 {display} 尚未注册成功（此前可能被占用）；当前已可用，点击“保存”将重新注册。", danger: false);
                SetHotkeyStatus($"热键 {display} 当前可用，点击“保存”将重新注册。", StatusTone.Warning);
            }
            else
            {
                HideHotkeyBanner();
                SetHotkeyStatus($"热键 {display} 可用，点击“保存”后生效。", StatusTone.Success);
            }

            _saveButton.IsEnabled = true;
            return;
        }

        _hotkeyAvailable = false;
        string message = sameAsInitial && !_initialHotkeyRegistered
            ? $"当前热键 {display} 被占用，无法注册，请更换"
            : $"热键 {display} 已被其他程序占用（{HotkeyProbe.DescribeError(probe.Error)}），请更换其他热键";
        ShowHotkeyBanner(message, danger: true);
        SetHotkeyStatus("保存已禁用：请更换可用热键；原热键保持不变，未保存任何更改。", StatusTone.Danger);
        _saveButton.IsEnabled = false;
    }

    private void SetHotkeyStatus(string message, StatusTone tone)
    {
        _hotkeyStatus.Text = message;
        _hotkeyStatus.Foreground = tone switch
        {
            StatusTone.Success => AppTheme.SuccessBrush,
            StatusTone.Warning => AppTheme.WarningBrush,
            StatusTone.Danger => AppTheme.DangerBrush,
            _ => AppTheme.MutedBrush,
        };
    }

    private void ShowHotkeyBanner(string message, bool danger)
    {
        _hotkeyWarningBorder.Visibility = Visibility.Visible;
        _hotkeyWarningBorder.Background = danger ? AppTheme.DangerSoftBrush : AppTheme.WarningSoftBrush;
        _hotkeyWarningBorder.BorderBrush = danger ? AppTheme.DangerBorderBrush : AppTheme.WarningBorderBrush;
        Brush tone = danger ? AppTheme.DangerBrush : AppTheme.WarningBrush;
        _hotkeyWarningIcon.Stroke = tone;
        _hotkeyWarningText.Foreground = tone;
        _hotkeyWarningText.Text = message;
        AutomationProperties.SetName(_hotkeyWarningText, message);
    }

    private void HideHotkeyBanner()
    {
        _hotkeyWarningBorder.Visibility = Visibility.Collapsed;
    }

    private void ShowError(string message)
    {
        _errorText.Text = message;
        _errorText.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void StartRecording()
    {
        _recording = true;
        _hotkeyBeforeRecording = _hotkeyBox.Text;
        _recordButton.Content = "停止录制";
        SetHotkeyStatus("正在录制：请按下新的热键组合（例如 Ctrl+Shift+F9）；Esc 取消。", StatusTone.Muted);
        ShowError(string.Empty);
        _hotkeyBox.Focus();
    }

    private void StopRecording(bool restoreOriginal)
    {
        if (!_recording)
        {
            return;
        }

        _recording = false;
        _recordButton.Content = "录制热键";
        if (restoreOriginal)
        {
            _hotkeyBox.Text = _hotkeyBeforeRecording;
        }

        ValidateHotkey();
    }

    private static bool IsModifierKey(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or
        Key.LeftAlt or Key.RightAlt or
        Key.LeftShift or Key.RightShift or
        Key.LWin or Key.RWin or
        Key.System or Key.None or Key.DeadCharProcessed or Key.ImeProcessed;

    private static HotkeyModifiers ToHotkeyModifiers(ModifierKeys modifiers)
    {
        HotkeyModifiers result = HotkeyModifiers.None;
        if (modifiers.HasFlag(ModifierKeys.Control)) result |= HotkeyModifiers.Control;
        if (modifiers.HasFlag(ModifierKeys.Alt)) result |= HotkeyModifiers.Alt;
        if (modifiers.HasFlag(ModifierKeys.Shift)) result |= HotkeyModifiers.Shift;
        if (modifiers.HasFlag(ModifierKeys.Windows)) result |= HotkeyModifiers.Windows;
        return result;
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_recording)
        {
            return;
        }

        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            e.Handled = true;
            StopRecording(restoreOriginal: true);
            SetHotkeyStatus("已取消录制，保留原输入。", StatusTone.Muted);
            return;
        }

        if (IsModifierKey(key) || key == Key.ImeProcessed)
        {
            if (key != Key.ImeProcessed)
            {
                e.Handled = true;
                SetHotkeyStatus("请继续按下主键（例如 A、F9、PrintScreen）…", StatusTone.Muted);
            }

            return;
        }

        e.Handled = true;
        ModifierKeys modifierKeys = Keyboard.Modifiers;
        HotkeyModifiers modifiers = ToHotkeyModifiers(modifierKeys);
        int virtualKey = KeyInterop.VirtualKeyFromKey(key);

        if (HotkeyGesture.TryFromVirtualKey(modifiers, virtualKey, out HotkeyGesture gesture, out string error))
        {
            _recording = false;
            _recordButton.Content = "录制热键";
            _hotkeyBox.Text = gesture.ToDisplayString();
            AppLog.Info($"hotkey recorded gesture={gesture.ToDisplayString()}");
            ValidateHotkey();
        }
        else
        {
            SetHotkeyStatus($"无法使用该按键：{error} 请重新按下组合键，或按 Esc 取消录制。", StatusTone.Danger);
        }
    }

    // ------------------------------------------------------------------ 界面字体选择

    private System.Windows.Shapes.Path CreateChevronDownIcon()
    {
        var icon = AppTheme.CreateIcon("M4 6.5 L9 11.5 L14 6.5", 18, AppTheme.TextBrush, 1.8);
        return icon;
    }

    private void OnFontTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_fontSyncing)
        {
            return;
        }

        UpdateFontPreview();
        OpenFontPopup(_fontBox.Text);
    }

    private void UpdateFontPreview()
    {
        string raw = _fontBox.Text.Trim();
        string requested = raw.Length == 0 ? AppBrand.DefaultUiFont : raw;
        UiFontResolution resolution = UiFontResolver.Resolve(requested, _installedFonts);
        _fontPreviewText.FontFamily = AppTheme.FontFamilyForSource(resolution.EffectiveSource);
        if (resolution.IsFallback)
        {
            _fontHint.Text = resolution.Notice ?? $"本机未安装「{requested}」，当前使用 {resolution.EffectiveDisplayName}";
            _fontHint.Foreground = AppTheme.WarningBrush;
        }
        else
        {
            _fontHint.Text = $"当前使用：{resolution.EffectiveDisplayName}（{resolution.EffectiveSource}）";
            _fontHint.Foreground = AppTheme.SuccessBrush;
        }

        AutomationProperties.SetName(_fontHint, _fontHint.Text);
    }

    private void OpenFontPopup(string? filter)
    {
        PopulateFontList(filter ?? string.Empty);
        _fontPopup.IsOpen = true;
    }

    private void ToggleFontPopup()
    {
        if (_fontPopup.IsOpen)
        {
            _fontPopup.IsOpen = false;
            _fontBox.Focus();
            return;
        }

        OpenFontPopup(string.Empty);
        SelectCurrentInFontList();
        _fontList.Focus();
        if (_fontList.SelectedItem is ListBoxItem selected)
        {
            selected.Focus();
        }
    }

    private void PopulateFontList(string filter)
    {
        _fontList.Items.Clear();
        string trimmed = filter.Trim();
        foreach (UiFontEntry entry in _installedFonts)
        {
            if (trimmed.Length > 0 && !MatchesFontFilter(entry, trimmed))
            {
                continue;
            }

            var item = new ListBoxItem
            {
                Tag = entry,
                Height = 36,
                Padding = new Thickness(10, 0, 10, 0),
                FontFamily = AppTheme.FontFamilyForSource(entry.Source),
                Foreground = AppTheme.TextBrush,
                FocusVisualStyle = null,
                Template = BuildFontItemTemplate(),
                Content = BuildFontItemContent(entry),
                ToolTip = AppTheme.CreateToolTip(entry.Source == entry.DisplayName ? entry.Source : $"{entry.DisplayName}（{entry.Source}）"),
            };
            item.MouseLeftButtonUp += (_, _) => SelectFontEntry(entry);
            _fontList.Items.Add(item);
        }

        if (_fontList.Items.Count == 0)
        {
            var empty = new TextBlock
            {
                Text = "未找到匹配的已安装字体",
                FontFamily = AppTheme.FontFamily,
                FontSize = 12.5,
                Foreground = AppTheme.MutedBrush,
                Margin = new Thickness(10, 8, 10, 8),
            };
            _fontList.Items.Add(new ListBoxItem { Content = empty, IsHitTestVisible = false, Focusable = false, BorderThickness = new Thickness(0), Padding = new Thickness(0), Template = BuildFontItemTemplate() });
        }
    }

    private void SelectCurrentInFontList()
    {
        string current = _fontBox.Text.Trim();
        UiFontEntry? resolved = _installedFonts.FirstOrDefault(e =>
            string.Equals(e.DisplayName, current, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(e.Source, current, StringComparison.OrdinalIgnoreCase));
        _fontList.SelectedItem = null;
        foreach (object obj in _fontList.Items)
        {
            if (obj is ListBoxItem item && item.Tag is UiFontEntry entry && resolved is not null && ReferenceEquals(entry, resolved))
            {
                _fontList.SelectedItem = item;
                break;
            }
        }
    }

    private static bool MatchesFontFilter(UiFontEntry entry, string filter)
    {
        if (entry.DisplayName.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            entry.Source.Contains(filter, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (string alias in entry.Aliases)
        {
            if (alias.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static UIElement BuildFontItemContent(UiFontEntry entry)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var name = new TextBlock
        {
            Text = entry.DisplayName,
            FontFamily = AppTheme.FontFamilyForSource(entry.Source),
            FontSize = 13.5,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Grid.SetColumn(name, 0);
        grid.Children.Add(name);
        var sample = new TextBlock
        {
            Text = "Aa 123",
            FontFamily = AppTheme.FontFamilyForSource(entry.Source),
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
        };
        Grid.SetColumn(sample, 1);
        grid.Children.Add(sample);
        return grid;
    }

    private void SelectFontEntry(UiFontEntry entry)
    {
        _fontSyncing = true;
        _fontBox.Text = entry.DisplayName;
        _fontBox.CaretIndex = _fontBox.Text.Length;
        _fontSyncing = false;
        _fontPopup.IsOpen = false;
        UpdateFontPreview();
        _fontBox.Focus();
    }

    private void ResetFontToDefault()
    {
        _fontSyncing = true;
        _fontBox.Text = AppBrand.DefaultUiFont;
        _fontBox.CaretIndex = _fontBox.Text.Length;
        _fontSyncing = false;
        _fontPopup.IsOpen = false;
        UpdateFontPreview();
        _fontBox.Focus();
    }

    private void OnFontBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Down)
        {
            if (!_fontPopup.IsOpen)
            {
                OpenFontPopup(_fontBox.Text);
            }
            else
            {
                SelectCurrentInFontList();
            }

            if (_fontList.Items.Count > 0)
            {
                _fontList.Focus();
                if (_fontList.SelectedItem is null)
                {
                    _fontList.SelectedIndex = 0;
                }

                if (_fontList.SelectedItem is ListBoxItem item)
                {
                    item.Focus();
                }
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Escape && _fontPopup.IsOpen)
        {
            _fontPopup.IsOpen = false;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && _fontPopup.IsOpen)
        {
            UiFontEntry? chosen = null;
            if (_fontList.SelectedItem is ListBoxItem selected && selected.Tag is UiFontEntry selectedEntry)
            {
                chosen = selectedEntry;
            }
            else if (_fontList.Items.Count > 0 && _fontList.Items[0] is ListBoxItem first && first.Tag is UiFontEntry firstEntry)
            {
                chosen = firstEntry;
            }

            if (chosen is not null)
            {
                SelectFontEntry(chosen);
            }
            else
            {
                _fontPopup.IsOpen = false;
            }

            e.Handled = true;
        }
    }

    private void OnFontListKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (_fontList.SelectedItem is ListBoxItem item && item.Tag is UiFontEntry entry)
            {
                SelectFontEntry(entry);
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _fontPopup.IsOpen = false;
            _fontBox.Focus();
            e.Handled = true;
        }
    }

    private static ControlTemplate BuildFontItemTemplate()
    {
        var template = new ControlTemplate(typeof(ListBoxItem));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.MarginProperty, new Thickness(0, 1, 0, 1));
        border.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        template.VisualTree = border;

        var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.NeutralHoverBrush) { TargetName = "border" });
        template.Triggers.Add(hover);
        var selected = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        selected.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.AccentSoftBrush) { TargetName = "border" });
        template.Triggers.Add(selected);
        return template;
    }

    // ------------------------------------------------------------------ 保存目录

    private void UpdateSaveDirectoryInfo()
    {
        string entered = _saveDirBox.Text.Trim();
        string resolved = CaptureNaming.ResolveSaveDirectory(entered);
        _saveDirInfo.Text = entered.Length == 0
            ? $"当前使用默认目录：{resolved}\n默认目录来自 Windows“图片”已知文件夹下的 Screenshots。"
            : $"当前生效目录：{resolved}\n留空或点击“恢复默认”即回到默认目录：{_defaultDirectory}";
    }

    private void BrowseSaveDirectory()
    {
        try
        {
            string current = CaptureNaming.ResolveSaveDirectory(_saveDirBox.Text);
            var dialog = new OpenFolderDialog
            {
                Title = "选择截图保存目录",
                Multiselect = false,
            };
            if (Directory.Exists(current))
            {
                dialog.InitialDirectory = current;
            }

            if (dialog.ShowDialog(this) == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
            {
                _saveDirBox.Text = dialog.FolderName;
            }
        }
        catch (Exception ex)
        {
            ShowError("无法打开文件夹选择对话框：" + ex.Message);
        }
    }

    // ------------------------------------------------------------------ 保存

    private void OnSave()
    {
        if (_recording)
        {
            StopRecording(restoreOriginal: false);
        }

        ShowError(string.Empty);

        string hotkeyText = _hotkeyBox.Text.Trim();
        if (!HotkeyGesture.TryParse(hotkeyText, out HotkeyGesture gesture, out string hotkeyError))
        {
            string message = $"热键无效：{hotkeyError} 未保存任何更改，原热键保持不变。";
            SelectPage(SettingsPage.Hotkey, focusPrimary: false);
            SetHotkeyStatus(message, StatusTone.Danger);
            ShowHotkeyBanner($"热键无效：{hotkeyError}", danger: true);
            ShowError(message);
            _saveButton.IsEnabled = false;
            _hotkeyBox.Focus();
            return;
        }

        if (!_hotkeyAvailable)
        {
            string message = $"热键 {gesture.ToDisplayString()} 不可用（被占用），已禁止保存该热键；请更换其他热键。原热键保持不变，未保存任何更改。";
            SelectPage(SettingsPage.Hotkey, focusPrimary: false);
            ShowError(message);
            _hotkeyBox.Focus();
            return;
        }

        if (!int.TryParse(_thresholdBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int threshold) ||
            threshold < AppSettings.MinSnapThresholdPx || threshold > AppSettings.MaxSnapThresholdPx)
        {
            string message = $"吸附阈值需为 {AppSettings.MinSnapThresholdPx}–{AppSettings.MaxSnapThresholdPx} 的整数（物理像素），未保存任何更改。";
            SelectPage(SettingsPage.Switches, focusPrimary: false);
            ShowError(message);
            _thresholdBox.Focus();
            return;
        }

        string requestedFontText = _fontBox.Text.Trim();
        string uiFontCandidate = requestedFontText.Length == 0 ? AppBrand.DefaultUiFont : requestedFontText;
        if (!SettingsCodec.TryNormalizeUiFont(uiFontCandidate, out string uiFont))
        {
            string message = $"界面字体无效（为空、超过 {AppSettings.MaxUiFontLength} 个字符或包含控制字符），未保存任何更改。";
            SelectPage(SettingsPage.Appearance, focusPrimary: false);
            ShowError(message);
            _fontBox.Focus();
            return;
        }

        string? saveDirectory = string.IsNullOrWhiteSpace(_saveDirBox.Text) ? null : _saveDirBox.Text.Trim();
        bool autostartDesired = _autostartBox.IsChecked == true;

        var requested = new AppSettings
        {
            Hotkey = gesture.ToDisplayString(),
            SaveDirectory = saveDirectory,
            Autostart = autostartDesired,
            Magnifier = _magnifierBox.IsChecked == true,
            Snap = _snapBox.IsChecked == true,
            SnapThresholdPx = threshold,
            ToolbarLabels = _toolbarLabelsBox.IsChecked == true,
            UiFont = uiFont,
        };

        SettingsApplyResult result;
        try
        {
            result = _apply(requested, autostartDesired);
        }
        catch (Exception ex)
        {
            result = SettingsApplyResult.Fail("保存设置失败：" + ex.Message);
        }

        if (!result.Success)
        {
            ValidateHotkey();
            SetHotkeyStatus(result.Message, StatusTone.Danger);
            ShowError(result.Message);
            return;
        }

        DialogResult = true;
    }
}
