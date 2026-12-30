using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using XhaiScreenCapture.App.Update;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Ui;
using XhaiScreenCapture.Core.Upgrade;

namespace XhaiScreenCapture.App.Ui;

internal enum UpdateDialogChoice
{
    UpdateNow,
    Later,
    Skip,
    Exit,
}

/// <summary>v0.23 更新相关风格 A 对话框（发现新版本 / 便携版提示 / 下载进度），中英文与浅色/深色主题通用。</summary>
internal static class UpdateDialogs
{
    public static string FormatSize(long bytes)
    {
        if (bytes < 0)
        {
            bytes = 0;
        }

        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024L * 1024)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0.0} KB", bytes / 1024.0);
        }

        return string.Format(CultureInfo.InvariantCulture, "{0:0.00} MB", bytes / (1024.0 * 1024.0));
    }

    public static UpdateDialogChoice ShowAvailable(Window? owner, UpdateManifest manifest, string currentVersion, bool portable)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        bool force = manifest.Force;
        UpdateDialogChoice result = force ? UpdateDialogChoice.Exit : UpdateDialogChoice.Later;
        bool resultSet = false;

        string title = Loc.T("发现新版本");
        string headline = Loc.F($"发现新版本 {manifest.Version}（当前 {currentVersion}）");
        var window = CreateWindow(title, 600, owner, out Grid layout, out Border card, out StackPanel content);
        AutomationProperties.SetName(window, title);
        AutomationProperties.SetName(card, Loc.T("更新对话框"));

        var header = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var iconTile = new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(20),
            Background = AppTheme.AccentSoftBrush,
            BorderBrush = AppTheme.AccentBadgeBorderBrush,
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Top,
            Child = new Viewbox
            {
                Width = 20,
                Height = 20,
                Child = AppTheme.CreateIcon("M8 2 V10 M4.8 7 L8 10.2 L11.2 7 M3 12.8 H13", 18, AppTheme.AccentBrush, 1.8),
            },
        };
        Grid.SetColumn(iconTile, 0);
        header.Children.Add(iconTile);

        var headerText = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        var headlineText = new TextBlock
        {
            Text = headline,
            FontFamily = AppTheme.FontFamily,
            FontSize = 16,
            FontWeight = FontWeights.ExtraBold,
            Foreground = AppTheme.TextBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        AutomationProperties.SetName(headlineText, headline);
        headerText.Children.Add(headlineText);
        if (!string.IsNullOrWhiteSpace(manifest.PublishedAt))
        {
            headerText.Children.Add(new TextBlock
            {
                Text = Loc.F($"发布时间：{manifest.PublishedAt}"),
                FontFamily = AppTheme.FontFamily,
                FontSize = 11.5,
                Foreground = AppTheme.MutedBrush,
                Margin = new Thickness(0, 3, 0, 0),
            });
        }

        Grid.SetColumn(headerText, 1);
        header.Children.Add(headerText);
        content.Children.Add(header);

        var metaRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        if (manifest.Size is long size)
        {
            metaRow.Children.Add(CreateMetaChip(Loc.F($"更新包大小：{FormatSize(size)}")));
        }

        if (!string.IsNullOrWhiteSpace(manifest.MinVersion))
        {
            metaRow.Children.Add(CreateMetaChip(Loc.F($"最低版本要求：{manifest.MinVersion}")));
        }

        if (portable)
        {
            metaRow.Children.Add(CreateMetaChip(Loc.T("便携版")));
        }

        if (metaRow.Children.Count > 0)
        {
            content.Children.Add(metaRow);
        }

        if (!string.IsNullOrWhiteSpace(manifest.MinVersion) && UpdateVersionRules.IsBelowMinimum(currentVersion, manifest.MinVersion))
        {
            var minBorder = new Border
            {
                Background = AppTheme.WarningSoftBrush,
                BorderBrush = AppTheme.WarningBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 7, 10, 8),
                Margin = new Thickness(0, 0, 0, 8),
                Child = new TextBlock
                {
                    Text = Loc.F($"请注意：需要至少升级到 {manifest.MinVersion}，当前版本 {currentVersion} 较低，建议立即更新。"),
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 12,
                    Foreground = AppTheme.WarningBrush,
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 18,
                },
            };
            content.Children.Add(minBorder);
        }

        if (portable)
        {
            content.Children.Add(new Border
            {
                Background = AppTheme.AccentSoftBrush,
                BorderBrush = AppTheme.AccentStatusBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 7, 10, 8),
                Margin = new Thickness(0, 0, 0, 8),
                Child = new TextBlock
                {
                    Text = Loc.T("当前为便携版：不会自动运行安装包，点击“立即更新”后将提示手动下载新版便携 zip。"),
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 12,
                    Foreground = AppTheme.AccentTextBrush,
                    TextWrapping = TextWrapping.Wrap,
                    LineHeight = 18,
                },
            });
        }

        content.Children.Add(new TextBlock
        {
            Text = Loc.T("更新说明"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
            Margin = new Thickness(0, 0, 0, 5),
        });

        string notesText = string.IsNullOrWhiteSpace(manifest.Notes) ? Loc.T("暂无更新说明。") : manifest.Notes;
        var notesBlock = new TextBlock
        {
            Text = notesText,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = AppTheme.TextSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 20,
        };
        AutomationProperties.SetAutomationId(notesBlock, "UpdateNotesText");
        AutomationProperties.SetName(notesBlock, notesText);
        var notesBox = new Border
        {
            Background = AppTheme.SurfaceMutedBrush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(11, 9, 11, 10),
            Child = new ScrollViewer
            {
                MaxHeight = 170,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = notesBlock,
            },
        };
        content.Children.Add(notesBox);

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0),
        };

        Button updateButton = CreateDialogButton(Loc.T("立即更新"), AppButtonKind.Primary, Loc.IsEnglish ? 118 : 106);
        updateButton.Click += (_, _) =>
        {
            result = UpdateDialogChoice.UpdateNow;
            resultSet = true;
            window.Close();
        };
        buttonRow.Children.Add(updateButton);

        if (force)
        {
            Button exitButton = CreateDialogButton(Loc.T("退出"), AppButtonKind.Secondary, Loc.IsEnglish ? 84 : 82);
            exitButton.Margin = new Thickness(8, 0, 0, 0);
            exitButton.Click += (_, _) =>
            {
                result = UpdateDialogChoice.Exit;
                resultSet = true;
                window.Close();
            };
            buttonRow.Children.Add(exitButton);
        }
        else
        {
            Button laterButton = CreateDialogButton(Loc.T("稍后"), AppButtonKind.Secondary, Loc.IsEnglish ? 84 : 82);
            laterButton.Margin = new Thickness(8, 0, 0, 0);
            laterButton.Click += (_, _) =>
            {
                result = UpdateDialogChoice.Later;
                resultSet = true;
                window.Close();
            };
            buttonRow.Children.Add(laterButton);

            Button skipButton = CreateDialogButton(Loc.T("跳过此版本"), AppButtonKind.Ghost, Loc.IsEnglish ? 132 : 104);
            skipButton.Margin = new Thickness(4, 0, 0, 0);
            skipButton.Click += (_, _) =>
            {
                result = UpdateDialogChoice.Skip;
                resultSet = true;
                window.Close();
            };
            buttonRow.Children.Add(skipButton);
        }

        content.Children.Add(buttonRow);

        window.Closing += (_, _) =>
        {
            if (!resultSet)
            {
                result = force ? UpdateDialogChoice.Exit : UpdateDialogChoice.Later;
            }
        };
        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                result = force ? UpdateDialogChoice.Exit : UpdateDialogChoice.Later;
                resultSet = true;
                window.Close();
            }
        };
        window.Loaded += (_, _) =>
        {
            updateButton.Focus();
            Keyboard.Focus(updateButton);
        };

        _ = layout;
        _ = card;
        window.ShowDialog();
        return result;
    }

    /// <summary>便携版提示：只提示手动下载新版便携 zip，不自动下载/运行安装包。返回是否打开下载页。</summary>
    public static bool ShowPortablePrompt(Window? owner, UpdateManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        bool openPage = false;
        bool resultSet = false;
        string title = Loc.T("便携版更新");
        var window = CreateWindow(title, 500, owner, out _, out Border card, out StackPanel content);
        AutomationProperties.SetName(card, Loc.T("便携版更新对话框"));

        string headline = Loc.F($"发现新版本 {manifest.Version}，请下载新版便携 zip");
        var headlineText = new TextBlock
        {
            Text = headline,
            FontFamily = AppTheme.FontFamily,
            FontSize = 15.5,
            FontWeight = FontWeights.ExtraBold,
            Foreground = AppTheme.TextBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        AutomationProperties.SetName(headlineText, headline);
        content.Children.Add(headlineText);
        content.Children.Add(new TextBlock
        {
            Text = Loc.T("当前为便携版，不会自动升级安装。请前往发布页下载新版便携 zip，解压后替换现有的 XhaiScreenCapture.exe，并按需保留 portable.txt 与 XhaiScreenCapture-data 目录。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = AppTheme.TextSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 20,
            Margin = new Thickness(0, 8, 0, 0),
        });
        content.Children.Add(new TextBlock
        {
            Text = Loc.F($"下载页面：{UpdateFeedRules.ReleasesPageUrl}"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0),
        });

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0),
        };
        Button openButton = CreateDialogButton(Loc.T("打开下载页"), AppButtonKind.Primary, Loc.IsEnglish ? 158 : 116);
        openButton.Click += (_, _) =>
        {
            openPage = true;
            resultSet = true;
            window.Close();
        };
        buttonRow.Children.Add(openButton);
        Button laterButton = CreateDialogButton(Loc.T("稍后"), AppButtonKind.Secondary, Loc.IsEnglish ? 84 : 82);
        laterButton.Margin = new Thickness(8, 0, 0, 0);
        laterButton.Click += (_, _) =>
        {
            openPage = false;
            resultSet = true;
            window.Close();
        };
        buttonRow.Children.Add(laterButton);
        content.Children.Add(buttonRow);

        window.Closing += (_, _) =>
        {
            if (!resultSet)
            {
                openPage = false;
            }
        };
        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                openPage = false;
                resultSet = true;
                window.Close();
            }
        };
        window.Loaded += (_, _) =>
        {
            openButton.Focus();
            Keyboard.Focus(openButton);
        };

        window.ShowDialog();
        return openPage;
    }

    public static UpdateDownloadDialog ShowDownloadProgress(Window? owner, UpdateManifest manifest)
    {
        var dialog = new UpdateDownloadDialog(manifest, owner);
        return dialog;
    }

    private static Border CreateMetaChip(string text) => new()
    {
        Background = AppTheme.ChipBackgroundBrush,
        CornerRadius = new CornerRadius(999),
        Padding = new Thickness(9, 3, 9, 4),
        Margin = new Thickness(0, 0, 6, 6),
        Child = new TextBlock
        {
            Text = text,
            FontFamily = AppTheme.FontFamily,
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.ChipForegroundBrush,
        },
    };

    private static Button CreateDialogButton(string text, AppButtonKind kind, double width)
    {
        Button button = AppTheme.CreateButton(text, kind, width, 36);
        AutomationProperties.SetName(button, text);
        return button;
    }

    internal static Window CreateWindow(string title, double width, Window? owner, out Grid layout, out Border card, out StackPanel content)
    {
        var window = new Window
        {
            Title = title,
            Width = width,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            Topmost = true,
            WindowStartupLocation = owner is not null && owner.IsVisible ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            Foreground = AppTheme.TextBrush,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        if (owner is not null && owner.IsVisible)
        {
            window.Owner = owner;
        }

        window.Icon = AppIcon.Get(32);
        layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Win11Window.TitleBarHeight) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid titleBar = Win11Window.CreateTitleBar(window, title, Loc.T("关闭对话框"));
        Grid.SetRow(titleBar, 0);
        layout.Children.Add(titleBar);

        card = new Border
        {
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.CardBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(20, 16, 20, 16),
            Margin = new Thickness(18, 12, 18, 18),
            Effect = AppTheme.DialogShadow,
        };
        content = new StackPanel();
        card.Child = content;
        Grid.SetRow(card, 1);
        layout.Children.Add(card);

        Grid backdrop = AppTheme.CreateStyleABackdrop(layout);
        window.Content = backdrop;
        Win11Window.Prepare(window, backdrop, mica: false, resizeBorderThickness: 0);
        return window;
    }
}

/// <summary>v0.23 下载进度对话框（风格 A）：正在下载更新 + 进度条 + 百分比 + 已下载/总大小 + 取消；可取消。</summary>
internal sealed class UpdateDownloadDialog : Window
{
    private readonly Border _barFill;
    private readonly Border _barTrack;
    private readonly TextBlock _percentText;
    private readonly TextBlock _bytesText;
    private readonly TextBlock _statusText;
    private readonly Button _cancelButton;
    private double _fraction;
    private bool _completed;
    private bool _cancelRequested;
    private bool _cancelNotified;

    public event Action? CancelRequested;

    public UpdateDownloadDialog(UpdateManifest manifest, Window? owner)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        string title = Loc.T("正在下载更新");
        Title = title;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        WindowStartupLocation = owner is not null && owner.IsVisible ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
        FontFamily = AppTheme.FontFamily;
        FontSize = 13;
        Foreground = AppTheme.TextBrush;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        if (owner is not null && owner.IsVisible)
        {
            Owner = owner;
        }

        Icon = AppIcon.Get(32);
        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Win11Window.TitleBarHeight) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid titleBar = Win11Window.CreateTitleBar(this, title, Loc.T("关闭对话框"));
        Grid.SetRow(titleBar, 0);
        layout.Children.Add(titleBar);

        var card = new Border
        {
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.CardBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(20, 16, 20, 16),
            Margin = new Thickness(18, 12, 18, 18),
            Effect = AppTheme.DialogShadow,
        };
        AutomationProperties.SetName(card, Loc.T("更新下载对话框"));
        var content = new StackPanel();
        card.Child = content;
        Grid.SetRow(card, 1);
        layout.Children.Add(card);

        var headline = new TextBlock
        {
            Text = Loc.F($"正在下载更新：{manifest.Version}"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        content.Children.Add(headline);

        _statusText = new TextBlock
        {
            Text = Loc.T("正在连接更新服务器并下载，请稍候…"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 10),
        };
        content.Children.Add(_statusText);

        var progressRow = new Grid();
        progressRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        progressRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _barTrack = new Border
        {
            Height = 12,
            CornerRadius = new CornerRadius(6),
            Background = AppTheme.BorderBrush,
            ClipToBounds = true,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new Grid
            {
                Children =
                {
                    new Border
                    {
                        Name = "UpdateProgressFill",
                        HorizontalAlignment = HorizontalAlignment.Left,
                        CornerRadius = new CornerRadius(6),
                        Background = AppTheme.AccentBrush,
                    },
                },
            },
        };
        // 将填充条保存为字段
        _barFill = (Border)((Grid)_barTrack.Child).Children[0];
        AutomationProperties.SetName(_barTrack, Loc.T("更新下载进度条"));
        Grid.SetColumn(_barTrack, 0);
        progressRow.Children.Add(_barTrack);

        _percentText = new TextBlock
        {
            Text = "0%",
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 48,
            TextAlignment = TextAlignment.Right,
            Margin = new Thickness(10, 0, 0, 0),
        };
        Grid.SetColumn(_percentText, 1);
        progressRow.Children.Add(_percentText);
        content.Children.Add(progressRow);

        _bytesText = new TextBlock
        {
            Text = Loc.T("已下载 0 B"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.TextSecondaryBrush,
            Margin = new Thickness(0, 8, 0, 0),
        };
        content.Children.Add(_bytesText);

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 16, 0, 0),
        };
        _cancelButton = AppTheme.CreateButton(Loc.T("取消"), AppButtonKind.Secondary, 82, 36);
        AutomationProperties.SetName(_cancelButton, Loc.T("取消"));
        _cancelButton.Click += (_, _) => RequestCancel();
        buttonRow.Children.Add(_cancelButton);
        content.Children.Add(buttonRow);

        Grid backdrop = AppTheme.CreateStyleABackdrop(layout);
        Content = backdrop;
        Win11Window.Prepare(this, backdrop, mica: false, resizeBorderThickness: 0);

        _barTrack.SizeChanged += (_, _) => UpdateBarWidth();
        Closing += (_, e) =>
        {
            if (!_completed)
            {
                e.Cancel = true;
                RequestCancel();
            }
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                RequestCancel();
            }
        };
    }

    public void UpdateProgress(UpdateDownloadProgress progress)
    {
        double fraction = progress.Fraction ?? 0;
        _fraction = Math.Clamp(fraction, 0.0, 1.0);
        UpdateBarWidth();
        string percent = progress.TotalBytes is long total && total > 0
            ? string.Format(CultureInfo.InvariantCulture, "{0:0}%", Math.Floor(_fraction * 100.0))
            : "—";
        _percentText.Text = percent;
        _bytesText.Text = progress.TotalBytes is long known
            ? Loc.F($"已下载 {UpdateDialogs.FormatSize(progress.BytesReceived)} / {UpdateDialogs.FormatSize(known)}")
            : Loc.F($"已下载 {UpdateDialogs.FormatSize(progress.BytesReceived)}");
    }

    public void SetCancelling()
    {
        _statusText.Text = Loc.T("正在取消下载…");
        _cancelButton.IsEnabled = false;
    }

    public void Finish()
    {
        _completed = true;
        Close();
    }

    private void RequestCancel()
    {
        if (_cancelNotified)
        {
            return;
        }

        _cancelNotified = true;
        _cancelRequested = true;
        _statusText.Text = Loc.T("正在取消下载…");
        _cancelButton.IsEnabled = false;
        CancelRequested?.Invoke();
    }

    private void UpdateBarWidth()
    {
        double available = _barTrack.ActualWidth;
        if (available <= 0)
        {
            available = 480;
        }

        _barFill.Width = Math.Max(0, Math.Min(available, available * _fraction));
    }

    public bool WasCancelRequested => _cancelRequested;
}
