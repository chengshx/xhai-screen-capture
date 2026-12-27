using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.App.Settings;

/// <summary>保存设置回调结果：成功时 DialogResult=true 并关闭窗口；失败时窗口保持打开并显示 Message。</summary>
internal sealed record SettingsApplyResult(bool Success, string Message, string? Warning = null)
{
    public static SettingsApplyResult Ok(string message = "设置已保存", string? warning = null) => new(true, message, warning);

    public static SettingsApplyResult Fail(string message) => new(false, message);
}

/// <summary>
/// 普通 WPF 设置窗口（非覆盖层，中文 UI，可键盘操作）：
/// 全局热键（手动输入或录制）、保存目录（更改/恢复默认）、开机自启/放大镜/边缘吸附开关、吸附阈值、关于。
/// 明确的“保存/取消”：保存时校验并立即应用（热键重新注册、自启写入注册表、设置写入 settings.json）；
/// 热键无效或被占用时提示并保留原热键，窗口不关闭。
/// </summary>
internal sealed class SettingsWindow : Window
{
    private static readonly FontFamily UiFontFamily = new("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
    private static readonly Brush AccentBrush = FrozenBrush(0xFF, 0x0A, 0x84, 0xFF);
    private static readonly Brush TextBrush = FrozenBrush(0xFF, 0x1C, 0x1F, 0x27);
    private static readonly Brush MutedBrush = FrozenBrush(0xFF, 0x62, 0x6B, 0x7A);
    private static readonly Brush ErrorBrush = FrozenBrush(0xFF, 0xD7, 0x00, 0x15);
    private static readonly Brush SuccessBrush = FrozenBrush(0xFF, 0x1B, 0x8A, 0x3A);
    private static readonly Brush CardBackground = FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Brush CardBorder = FrozenBrush(0xFF, 0xE1, 0xE4, 0xEA);
    private static readonly ControlTemplate ButtonTemplate = BuildButtonTemplate();

    private readonly Func<AppSettings, bool, SettingsApplyResult> _apply;
    private readonly string _defaultDirectory = CaptureNaming.GetDefaultDirectory();

    private readonly TextBox _hotkeyBox;
    private readonly Button _recordButton;
    private readonly TextBlock _hotkeyStatus;
    private readonly TextBox _saveDirBox;
    private readonly TextBlock _saveDirInfo;
    private readonly CheckBox _autostartBox;
    private readonly CheckBox _magnifierBox;
    private readonly CheckBox _snapBox;
    private readonly TextBox _thresholdBox;
    private readonly TextBlock _errorText;
    private readonly Button _saveButton;
    private readonly Button _cancelButton;

    private bool _recording;
    private string _hotkeyBeforeRecording = string.Empty;

    public SettingsWindow(
        AppSettings current,
        bool autostartEnabledActual,
        bool hotkeyRegistered,
        Func<AppSettings, bool, SettingsApplyResult> apply)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(apply);
        _apply = apply;

        Title = "xhai 截图设置";
        Width = 680;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = true;
        Background = FrozenBrush(0xFF, 0xF4, 0xF5, 0xF8);
        FontFamily = UiFontFamily;
        FontSize = 13;
        Foreground = TextBrush;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        _hotkeyBox = CreateTextBox("热键输入框", 190);
        _hotkeyBox.Text = current.Hotkey;
        _hotkeyBox.TextChanged += (_, _) =>
        {
            if (!_recording)
            {
                SetHotkeyStatus($"输入格式示例：Alt+A、Ctrl+Shift+F9；当前：{(_hotkeyBox.Text.Trim().Length == 0 ? "（空）" : _hotkeyBox.Text.Trim())}。点击“保存”时校验并生效。", false);
            }
        };
        _recordButton = CreateButton("录制热键", accent: false, width: 92);
        AutomationProperties.SetName(_recordButton, "录制热键");
        _recordButton.Click += (_, _) =>
        {
            if (_recording)
            {
                StopRecording(restoreOriginal: false);
                SetHotkeyStatus("已停止录制。", false);
            }
            else
            {
                StartRecording();
            }
        };
        _hotkeyStatus = CreateHint("", wrap: true);
        if (!hotkeyRegistered)
        {
            SetHotkeyStatus($"当前热键 {current.Hotkey} 未注册（可能被占用）；可录制新热键后点击“保存”。", true);
        }
        else
        {
            SetHotkeyStatus("可手动输入（如 Ctrl+Shift+F9）或点击“录制热键”后按下组合键；F1–F24、PrintScreen 可单独使用。", false);
        }

        _saveDirBox = CreateTextBox("保存目录输入框", 390);
        _saveDirBox.Text = current.SaveDirectory ?? string.Empty;
        _saveDirBox.TextChanged += (_, _) => UpdateSaveDirectoryInfo();
        _saveDirInfo = CreateHint(string.Empty, wrap: true);
        UpdateSaveDirectoryInfo();

        _autostartBox = CreateCheckBox("开机自启（静默常驻托盘）", autostartEnabledActual, "开机自启");
        _magnifierBox = CreateCheckBox("显示放大镜（取色仍可按 C 使用）", current.Magnifier, "启用放大镜");
        _thresholdBox = CreateTextBox("吸附阈值", 54);
        _thresholdBox.Text = current.SnapThresholdPx.ToString(CultureInfo.InvariantCulture);
        _thresholdBox.IsEnabled = current.Snap;
        _thresholdBox.HorizontalAlignment = HorizontalAlignment.Left;

        _snapBox = CreateCheckBox("边缘与窗口吸附（拖拽/调整选区时；按住 Alt 临时禁用）", current.Snap, "启用边缘吸附");
        _snapBox.Checked += (_, _) => _thresholdBox.IsEnabled = true;
        _snapBox.Unchecked += (_, _) => _thresholdBox.IsEnabled = false;

        _errorText = new TextBlock
        {
            Foreground = ErrorBrush,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 2, 2, 8),
            FontSize = 12.5,
            Visibility = Visibility.Collapsed,
        };
        AutomationProperties.SetName(_errorText, "设置错误信息");

        _saveButton = CreateButton("保存", accent: true, width: 92);
        _saveButton.IsDefault = true;
        _saveButton.FontWeight = FontWeights.SemiBold;
        AutomationProperties.SetName(_saveButton, "保存设置");
        _saveButton.Click += (_, _) => OnSave();

        _cancelButton = CreateButton("取消", accent: false, width: 88);
        _cancelButton.IsCancel = true;
        AutomationProperties.SetName(_cancelButton, "取消设置");
        _cancelButton.Click += (_, _) => Close();

        Content = BuildLayout(current);
        PreviewKeyDown += OnWindowPreviewKeyDown;
        Loaded += (_, _) => _hotkeyBox.Focus();
    }

    private UIElement BuildLayout(AppSettings current)
    {
        var root = new StackPanel { Margin = new Thickness(22, 18, 22, 18) };

        root.Children.Add(new TextBlock
        {
            Text = "xhai 截图设置",
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            Foreground = TextBrush,
            Margin = new Thickness(2, 0, 0, 2),
        });
        root.Children.Add(new TextBlock
        {
            Text = "点击“保存”后立即生效并写入 settings.json；点击“取消”或关闭窗口不修改任何设置。",
            FontSize = 12.5,
            Foreground = MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 0, 0, 14),
        });

        // 全局热键
        var hotkeyRow = new StackPanel { Orientation = Orientation.Horizontal };
        hotkeyRow.Children.Add(_hotkeyBox);
        hotkeyRow.Children.Add(_recordButton);
        root.Children.Add(CreateSection("全局热键", new StackPanel
        {
            Children =
            {
                hotkeyRow,
                _hotkeyStatus,
                CreateHint($"当前生效热键：{current.Hotkey}。新热键被占用或格式无效时不会保存，原热键保持不变。", wrap: true),
            },
        }));

        // 保存目录
        var dirRow = new StackPanel { Orientation = Orientation.Horizontal };
        dirRow.Children.Add(_saveDirBox);
        foreach (UIElement child in BuildDirectoryButtons())
        {
            dirRow.Children.Add(child);
        }

        root.Children.Add(CreateSection("保存目录", new StackPanel
        {
            Children =
            {
                dirRow,
                _saveDirInfo,
            },
        }));

        // 开关
        var thresholdRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
        thresholdRow.Children.Add(new TextBlock
        {
            Text = "吸附阈值（物理像素，1–32）：",
            Foreground = TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
        });
        thresholdRow.Children.Add(_thresholdBox);
        thresholdRow.Children.Add(new TextBlock
        {
            Text = "默认 8",
            Foreground = MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
            FontSize = 12,
        });

        root.Children.Add(CreateSection("功能开关", new StackPanel
        {
            Children =
            {
                _autostartBox,
                CreateHint("写入当前用户启动项（HKCU\\…\\Run\\XhaiScreenCapture），登录后带 --autostart 静默常驻托盘；关闭时仅删除本应用的值。", wrap: true, small: true),
                _magnifierBox,
                _snapBox,
                thresholdRow,
            },
        }));

        // 关于
        string version = typeof(SettingsWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                         ?? typeof(SettingsWindow).Assembly.GetName().Version?.ToString(3)
                         ?? "0.2.0";
        int versionMetadataIndex = version.IndexOf('+');
        if (versionMetadataIndex >= 0)
        {
            version = version[..versionMetadataIndex];
        }
        root.Children.Add(CreateSection("关于", new StackPanel
        {
            Children =
            {
                new TextBlock { Text = $"xhai 截图 v{version}", FontWeight = FontWeights.SemiBold, Foreground = TextBrush, Margin = new Thickness(0, 0, 0, 4) },
                CreateHint("Windows 桌面截图工具（C# WPF · .NET 10 · 仅 Windows）。默认热键 Alt+A；截图时按 C 复制光标像素色值（#RRGGBB）。", wrap: true),
            },
        }));

        root.Children.Add(_errorText);

        var buttonRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 2, 0, 0) };
        buttonRow.Children.Add(_cancelButton);
        buttonRow.Children.Add(_saveButton);
        root.Children.Add(buttonRow);

        return root;
    }

    private IEnumerable<UIElement> BuildDirectoryButtons()
    {
        Button browse = CreateButton("更改…", accent: false, width: 76);
        AutomationProperties.SetName(browse, "更改保存目录");
        browse.Click += (_, _) => BrowseSaveDirectory();

        Button reset = CreateButton("恢复默认", accent: false, width: 88);
        AutomationProperties.SetName(reset, "恢复默认目录");
        reset.Click += (_, _) => _saveDirBox.Text = string.Empty;

        return new UIElement[] { browse, reset };
    }

    private Border CreateSection(string title, UIElement content)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = TextBrush,
            Margin = new Thickness(0, 0, 0, 10),
        });
        stack.Children.Add(content);

        return new Border
        {
            Background = CardBackground,
            BorderBrush = CardBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 14, 16, 14),
            Margin = new Thickness(0, 0, 0, 12),
            Child = stack,
        };
    }

    private static TextBox CreateTextBox(string automationName, double width)
    {
        var box = new TextBox
        {
            Width = width,
            Height = 32,
            Padding = new Thickness(8, 4, 8, 4),
            Margin = new Thickness(0, 0, 8, 0),
            VerticalContentAlignment = VerticalAlignment.Center,
            FontFamily = UiFontFamily,
            FontSize = 13,
            Background = Brushes.White,
            Foreground = TextBrush,
            BorderBrush = FrozenBrush(0xFF, 0xC5, 0xCA, 0xD3),
            BorderThickness = new Thickness(1),
            MaxLength = 512,
        };
        AutomationProperties.SetName(box, automationName);
        return box;
    }

    private static CheckBox CreateCheckBox(string text, bool isChecked, string automationName)
    {
        var box = new CheckBox
        {
            Content = text,
            IsChecked = isChecked,
            FontFamily = UiFontFamily,
            FontSize = 13,
            Foreground = TextBrush,
            Margin = new Thickness(0, 2, 0, 6),
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(box, automationName);
        return box;
    }

    private static TextBlock CreateHint(string text, bool wrap, bool small = false) => new()
    {
        Text = text,
        Foreground = MutedBrush,
        FontSize = small ? 12 : 12.5,
        TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
        Margin = new Thickness(0, 5, 0, 6),
        LineHeight = 18,
    };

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
        Background = accent ? AccentBrush : FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF),
        BorderBrush = accent ? AccentBrush : FrozenBrush(0xFF, 0xC5, 0xCA, 0xD3),
        BorderThickness = new Thickness(1),
        Template = ButtonTemplate,
        Cursor = Cursors.Hand,
    };

    private void SetHotkeyStatus(string message, bool error)
    {
        _hotkeyStatus.Text = message;
        _hotkeyStatus.Foreground = error ? ErrorBrush : MutedBrush;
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
        SetHotkeyStatus("正在录制：请按下新的热键组合（例如 Ctrl+Shift+F9）；Esc 取消。", false);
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
            SetHotkeyStatus("已取消录制，保留原输入。", false);
            return;
        }

        if (IsModifierKey(key) || key == Key.ImeProcessed)
        {
            if (key != Key.ImeProcessed)
            {
                e.Handled = true;
                SetHotkeyStatus("请继续按下主键（例如 A、F9、PrintScreen）…", false);
            }

            return;
        }

        e.Handled = true;
        ModifierKeys modifierKeys = Keyboard.Modifiers;
        HotkeyModifiers modifiers = ToHotkeyModifiers(modifierKeys);
        int virtualKey = KeyInterop.VirtualKeyFromKey(key);

        if (HotkeyGesture.TryFromVirtualKey(modifiers, virtualKey, out HotkeyGesture gesture, out string error))
        {
            _hotkeyBox.Text = gesture.ToDisplayString();
            StopRecording(restoreOriginal: false);
            SetHotkeyStatus($"已录制：{gesture.ToDisplayString()}。点击“保存”后生效。", false);
            ShowError(string.Empty);
        }
        else
        {
            SetHotkeyStatus($"无法使用该按键：{error} 请重新按下组合键，或按 Esc 取消录制。", true);
        }
    }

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
            SetHotkeyStatus(message, true);
            ShowError(message);
            _hotkeyBox.Focus();
            return;
        }

        if (!int.TryParse(_thresholdBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int threshold) ||
            threshold < AppSettings.MinSnapThresholdPx || threshold > AppSettings.MaxSnapThresholdPx)
        {
            string message = $"吸附阈值需为 {AppSettings.MinSnapThresholdPx}–{AppSettings.MaxSnapThresholdPx} 的整数（物理像素），未保存任何更改。";
            ShowError(message);
            _thresholdBox.Focus();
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
            SetHotkeyStatus(result.Message, true);
            ShowError(result.Message);
            return;
        }

        DialogResult = true;
    }

    private static ControlTemplate BuildButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);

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
        disabled.Setters.Add(new Setter(OpacityProperty, 0.4));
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
