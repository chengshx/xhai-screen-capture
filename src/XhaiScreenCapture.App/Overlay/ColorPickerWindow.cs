using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.App.Overlay;

/// <summary>
/// v0.24 自定义标注颜色选择器（风格 A 模态弹窗，支持浅色/深色主题与中英文）：
/// - 色相/饱和度/明度（HSV）滑块、HEX 输入框（#RRGGBB，大小写不敏感，非法输入禁用确定并提示）、RGB 数值输入；
/// - 实时预览色块与 HEX/RGB 文本；最近使用的自定义颜色（最多 5 个）可点击复用；
/// - 确定返回标准化 RgbColor（#RRGGBB），取消/关闭返回 null。
/// </summary>
internal sealed class ColorPickerWindow : Window
{
    private readonly List<RgbColor> _recentColors;
    private RgbColor _color;
    private bool _syncing;

    private Slider _hueSlider = null!;
    private Slider _saturationSlider = null!;
    private Slider _valueSlider = null!;
    private TextBlock _hueValueText = null!;
    private TextBlock _saturationValueText = null!;
    private TextBlock _valueValueText = null!;
    private TextBox _hexBox = null!;
    private TextBox _rBox = null!;
    private TextBox _gBox = null!;
    private TextBox _bBox = null!;
    private Border _previewBorder = null!;
    private TextBlock _previewHexText = null!;
    private TextBlock _previewRgbText = null!;
    private TextBlock _errorText = null!;
    private Button _okButton = null!;

    public ColorPickerWindow(RgbColor initialColor, IEnumerable<RgbColor>? recentColors = null)
    {
        _color = initialColor;
        _recentColors = recentColors is null ? new List<RgbColor>() : recentColors.Distinct().Take(CustomColorRules.MaxRecentColors).ToList();

        Title = AppBrand.WindowTitle(Loc.T("自定义颜色"));
        Width = 580;
        Height = 660;
        SizeToContent = SizeToContent.Manual;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;
        Topmost = true;
        FontFamily = AppTheme.FontFamily;
        FontSize = 13;
        Foreground = AppTheme.TextBrush;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        Icon = AppIcon.Get(32);

        var layout = new Grid { Focusable = true, FocusVisualStyle = null };
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Win11Window.TitleBarHeight) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid titleBar = Win11Window.CreateTitleBar(this, Title, Loc.T("关闭自定义颜色窗口"));
        Grid.SetRow(titleBar, 0);
        layout.Children.Add(titleBar);

        var body = new Grid { Margin = new Thickness(22, 6, 22, 16) };
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(body, 1);
        layout.Children.Add(body);

        // 页头
        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var logoTile = AppTheme.CreateIconTile("M8 1.8 A6.2 6.2 0 1 1 7.99 1.8 Z M8 5.4 V10.6 M10.2 7.6 A1.6 1.6 0 1 1 10.19 7.6 Z", 38, 20);
        logoTile.Margin = new Thickness(0, 0, 12, 0);
        header.Children.Add(logoTile);
        var headerStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        headerStack.Children.Add(new TextBlock
        {
            Text = Loc.T("选择自定义颜色"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 19,
            FontWeight = FontWeights.ExtraBold,
            Foreground = AppTheme.TextBrush,
        });
        headerStack.Children.Add(new TextBlock
        {
            Text = Loc.T("拖动色相/饱和度/明度滑块，或输入 HEX / RGB；确定后立即用于当前标注颜色"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(0, 2, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 480,
        });
        header.Children.Add(headerStack);
        Grid.SetRow(header, 0);
        body.Children.Add(header);

        // 主卡片
        var cardContent = new StackPanel();
        BuildCardContent(cardContent);
        Border card = AppTheme.CreateCard(cardContent, padding: 16, marginBottom: 0);
        card.VerticalAlignment = VerticalAlignment.Stretch;
        Grid.SetRow(card, 1);
        body.Children.Add(card);

        // 底部提示与按钮
        var footer = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var hint = new TextBlock
        {
            Text = Loc.T("HEX 支持 #RRGGBB（大小写不敏感，保存为标准化大写）；RGB 取值 0–255；最近颜色最多保留 5 个。"),
            FontFamily = AppTheme.FontFamily,
            Foreground = AppTheme.MutedBrush,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0),
            LineHeight = 17,
        };
        Grid.SetColumn(hint, 0);
        footer.Children.Add(hint);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var cancelButton = AppTheme.CreateButton(Loc.T("取消"), AppButtonKind.Secondary, Loc.IsEnglish ? 84 : 80, 36);
        cancelButton.Padding = new Thickness(20, 0, 20, 0);
        cancelButton.IsCancel = true;
        AutomationProperties.SetName(cancelButton, Loc.T("取消自定义颜色"));
        cancelButton.Click += (_, _) => Close();
        buttons.Children.Add(cancelButton);

        _okButton = AppTheme.CreateButton(Loc.T("确定"), AppButtonKind.Primary, Loc.IsEnglish ? 92 : 88, 36);
        _okButton.Padding = new Thickness(20, 0, 20, 0);
        _okButton.Margin = new Thickness(9, 0, 0, 0);
        _okButton.IsDefault = true;
        AutomationProperties.SetName(_okButton, Loc.T("确定自定义颜色"));
        _okButton.Click += (_, _) => Confirm();
        buttons.Children.Add(_okButton);
        Grid.SetColumn(buttons, 1);
        footer.Children.Add(buttons);
        Grid.SetRow(footer, 2);
        body.Children.Add(footer);

        Grid backdrop = AppTheme.CreateStyleABackdrop(layout);
        Content = backdrop;
        Win11Window.Prepare(this, backdrop, mica: false, resizeBorderThickness: 0);
        AppTheme.ApplyThemedScrollBars(layout);

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        };

        SetColor(_color, updateSliders: true, updateInputs: true);
    }

    /// <summary>确定后的颜色（未确定/取消为 null）。</summary>
    public RgbColor? SelectedColor { get; private set; }

    private void BuildCardContent(StackPanel root)
    {
        // 实时预览
        var previewRow = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        previewRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        previewRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _previewBorder = new Border
        {
            Width = 124,
            Height = 64,
            CornerRadius = new CornerRadius(12),
            BorderBrush = AppTheme.BorderStrongBrush,
            BorderThickness = new Thickness(1),
            SnapsToDevicePixels = true,
        };
        AutomationProperties.SetName(_previewBorder, Loc.T("颜色预览"));
        Grid.SetColumn(_previewBorder, 0);
        previewRow.Children.Add(_previewBorder);

        var previewInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };
        previewInfo.Children.Add(new TextBlock
        {
            Text = Loc.T("实时预览"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
        });
        _previewHexText = new TextBlock
        {
            FontFamily = new FontFamily("Consolas, Cascadia Mono, Microsoft YaHei UI"),
            FontSize = 17,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
            Margin = new Thickness(0, 2, 0, 0),
        };
        previewInfo.Children.Add(_previewHexText);
        _previewRgbText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.TextSecondaryBrush,
            Margin = new Thickness(0, 1, 0, 0),
        };
        previewInfo.Children.Add(_previewRgbText);
        Grid.SetColumn(previewInfo, 1);
        previewRow.Children.Add(previewInfo);
        root.Children.Add(previewRow);

        // HSV 滑块
        root.Children.Add(CreateSectionLabel(Loc.T("色相 / 饱和度 / 明度（HSV）")));
        (_hueSlider, _hueValueText) = AddSliderRow(root, Loc.T("色相"), 0, 360, Loc.T("色相滑块"));
        (_saturationSlider, _saturationValueText) = AddSliderRow(root, Loc.T("饱和度"), 0, 100, Loc.T("饱和度滑块"));
        (_valueSlider, _valueValueText) = AddSliderRow(root, Loc.T("明度"), 0, 100, Loc.T("明度滑块"));

        _hueSlider.ValueChanged += (_, _) => OnHsvSliderChanged();
        _saturationSlider.ValueChanged += (_, _) => OnHsvSliderChanged();
        _valueSlider.ValueChanged += (_, _) => OnHsvSliderChanged();

        // HEX 输入
        root.Children.Add(CreateSectionLabel(Loc.T("HEX / RGB 数值")));
        var hexRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        hexRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        hexRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        hexRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var hexLabel = new TextBlock
        {
            Text = Loc.T("HEX"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(hexLabel, 0);
        hexRow.Children.Add(hexLabel);
        _hexBox = CreateInputBox(Loc.T("HEX 输入框"), 124);
        _hexBox.MaxLength = 9;
        _hexBox.TextChanged += (_, _) => OnHexTextChanged();
        Grid.SetColumn(_hexBox, 1);
        hexRow.Children.Add(_hexBox);
        var hexHint = new TextBlock
        {
            Text = Loc.T("如 #7C3AED"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 11.5,
            Foreground = AppTheme.MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0),
        };
        Grid.SetColumn(hexHint, 2);
        hexRow.Children.Add(hexHint);
        root.Children.Add(hexRow);

        var rgbRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        rgbRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        rgbRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        rgbRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        rgbRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        rgbRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        rgbRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        rgbRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var rgbLabel = new TextBlock
        {
            Text = Loc.T("RGB"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(rgbLabel, 0);
        rgbRow.Children.Add(rgbLabel);
        _rBox = AddRgbBox(rgbRow, Loc.T("R"), 1, Loc.T("颜色 R 输入框"));
        _gBox = AddRgbBox(rgbRow, Loc.T("G"), 3, Loc.T("颜色 G 输入框"));
        _bBox = AddRgbBox(rgbRow, Loc.T("B"), 5, Loc.T("颜色 B 输入框"));
        _rBox.TextChanged += (_, _) => OnRgbTextChanged();
        _gBox.TextChanged += (_, _) => OnRgbTextChanged();
        _bBox.TextChanged += (_, _) => OnRgbTextChanged();
        root.Children.Add(rgbRow);

        _errorText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.DangerBrush,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 2, 0, 2),
            Visibility = Visibility.Collapsed,
        };
        AutomationProperties.SetName(_errorText, Loc.T("颜色输入错误提示"));
        root.Children.Add(_errorText);

        // 最近使用的自定义颜色
        root.Children.Add(CreateSectionLabel(Loc.T("最近使用的自定义颜色")));
        var recentWrap = new WrapPanel { Orientation = Orientation.Horizontal, MinHeight = 38 };
        if (_recentColors.Count == 0)
        {
            recentWrap.Children.Add(new TextBlock
            {
                Text = Loc.T("暂无最近使用的自定义颜色"),
                FontFamily = AppTheme.FontFamily,
                FontSize = 12,
                Foreground = AppTheme.MutedBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 6),
            });
        }
        else
        {
            for (int i = 0; i < _recentColors.Count; i++)
            {
                RgbColor recent = _recentColors[i];
                var swatchButton = new Button
                {
                    Width = 36,
                    Height = 36,
                    Margin = new Thickness(0, 0, 8, 4),
                    Padding = new Thickness(0),
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    Focusable = true,
                    Content = new Border
                    {
                        Width = 26,
                        Height = 26,
                        CornerRadius = new CornerRadius(13),
                        Background = new SolidColorBrush(Color.FromRgb(recent.R, recent.G, recent.B)),
                        BorderBrush = AppTheme.BorderStrongBrush,
                        BorderThickness = new Thickness(1),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                };
                AutomationProperties.SetName(swatchButton, Loc.F($"最近颜色 {i + 1} {recent.ToHex()}"));
                AppTheme.SetToolTip(swatchButton, recent.ToHex());
                swatchButton.Click += (_, _) => SetColor(recent, updateSliders: true, updateInputs: true);
                recentWrap.Children.Add(swatchButton);
            }
        }

        root.Children.Add(recentWrap);
    }

    private static TextBlock CreateSectionLabel(string text) => new()
    {
        Text = text,
        FontFamily = AppTheme.FontFamily,
        FontSize = 12.5,
        FontWeight = FontWeights.Bold,
        Foreground = AppTheme.TextBrush,
        Margin = new Thickness(0, 10, 0, 6),
    };

    private static TextBox CreateInputBox(string automationName, double width)
    {
        var box = new TextBox
        {
            Width = width,
            Height = 34,
            VerticalContentAlignment = VerticalAlignment.Center,
            FontSize = 13,
            FontFamily = new FontFamily("Consolas, Cascadia Mono, Microsoft YaHei UI"),
            Padding = new Thickness(8, 0, 8, 0),
        };
        AppTheme.StyleTextBox(box);
        AutomationProperties.SetName(box, automationName);
        return box;
    }

    private static TextBox AddRgbBox(Grid row, string label, int labelColumn, string automationName)
    {
        var text = new TextBlock
        {
            Text = label,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.TextSecondaryBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(labelColumn == 1 ? 0 : 8, 0, 5, 0),
        };
        Grid.SetColumn(text, labelColumn);
        row.Children.Add(text);
        TextBox box = CreateInputBox(automationName, 66);
        box.MaxLength = 3;
        Grid.SetColumn(box, labelColumn + 1);
        row.Children.Add(box);
        return box;
    }

    private static (Slider Slider, TextBlock Value) AddSliderRow(StackPanel root, string label, double min, double max, string automationName)
    {
        var row = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) });
        var labelText = new TextBlock
        {
            Text = label,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = AppTheme.TextSecondaryBrush,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(labelText, 0);
        row.Children.Add(labelText);
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            SmallChange = 1,
            LargeChange = Math.Max(1, (max - min) / 10),
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = AppTheme.AccentBrush,
            Background = AppTheme.BorderStrongBrush,
            IsSnapToTickEnabled = true,
            TickFrequency = 1,
        };
        AutomationProperties.SetName(slider, automationName);
        Grid.SetColumn(slider, 1);
        row.Children.Add(slider);
        var valueText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        Grid.SetColumn(valueText, 2);
        row.Children.Add(valueText);
        root.Children.Add(row);
        return (slider, valueText);
    }

    private void SetColor(RgbColor color, bool updateSliders, bool updateInputs)
    {
        _color = color;
        bool previous = _syncing;
        _syncing = true;
        try
        {
            if (updateSliders)
            {
                HsvColor hsv = HsvColor.FromRgb(color);
                _hueSlider.Value = Math.Round(hsv.Hue);
                _saturationSlider.Value = Math.Round(hsv.Saturation * 100);
                _valueSlider.Value = Math.Round(hsv.Value * 100);
            }

            if (updateInputs)
            {
                _hexBox.Text = color.ToHex();
                _rBox.Text = color.R.ToString(System.Globalization.CultureInfo.InvariantCulture);
                _gBox.Text = color.G.ToString(System.Globalization.CultureInfo.InvariantCulture);
                _bBox.Text = color.B.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            UpdateHsvLabels();
            UpdatePreview();
            ShowError(string.Empty);
            _okButton.IsEnabled = true;
        }
        finally
        {
            _syncing = previous;
        }
    }

    private void OnHsvSliderChanged()
    {
        if (_syncing)
        {
            return;
        }

        HsvColor hsv = new(_hueSlider.Value, _saturationSlider.Value / 100.0, _valueSlider.Value / 100.0);
        SetColor(hsv.ToRgb(), updateSliders: false, updateInputs: true);
    }

    private void OnHexTextChanged()
    {
        if (_syncing)
        {
            return;
        }

        if (!ColorHexRules.TryNormalize(_hexBox.Text, out string normalized, out RgbColor color))
        {
            ShowError(Loc.F($"HEX 颜色格式无效：请输入 #RRGGBB（如 {ColorHexRules.FormatExample}）"));
            _okButton.IsEnabled = false;
            return;
        }

        _color = color;
        bool previous = _syncing;
        _syncing = true;
        try
        {
            HsvColor hsv = HsvColor.FromRgb(color);
            _hueSlider.Value = Math.Round(hsv.Hue);
            _saturationSlider.Value = Math.Round(hsv.Saturation * 100);
            _valueSlider.Value = Math.Round(hsv.Value * 100);
            _rBox.Text = color.R.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _gBox.Text = color.G.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _bBox.Text = color.B.ToString(System.Globalization.CultureInfo.InvariantCulture);
            UpdateHsvLabels();
            UpdatePreview();
            ShowError(string.Empty);
            _okButton.IsEnabled = true;
        }
        finally
        {
            _syncing = previous;
        }

        AutomationProperties.SetHelpText(_hexBox, normalized);
    }

    private void OnRgbTextChanged()
    {
        if (_syncing)
        {
            return;
        }

        if (!ColorHexRules.TryParseRgbComponent(_rBox.Text, out byte r)
            || !ColorHexRules.TryParseRgbComponent(_gBox.Text, out byte g)
            || !ColorHexRules.TryParseRgbComponent(_bBox.Text, out byte b))
        {
            ShowError(Loc.T("RGB 数值无效：R / G / B 均需为 0–255 的整数"));
            _okButton.IsEnabled = false;
            return;
        }

        RgbColor color = new(r, g, b);
        _color = color;
        bool previous = _syncing;
        _syncing = true;
        try
        {
            HsvColor hsv = HsvColor.FromRgb(color);
            _hueSlider.Value = Math.Round(hsv.Hue);
            _saturationSlider.Value = Math.Round(hsv.Saturation * 100);
            _valueSlider.Value = Math.Round(hsv.Value * 100);
            _hexBox.Text = color.ToHex();
            UpdateHsvLabels();
            UpdatePreview();
            ShowError(string.Empty);
            _okButton.IsEnabled = true;
        }
        finally
        {
            _syncing = previous;
        }
    }

    private void UpdateHsvLabels()
    {
        _hueValueText.Text = $"{Math.Round(_hueSlider.Value):0}°";
        _saturationValueText.Text = $"{Math.Round(_saturationSlider.Value):0}%";
        _valueValueText.Text = $"{Math.Round(_valueSlider.Value):0}%";
    }

    private void UpdatePreview()
    {
        _previewBorder.Background = new SolidColorBrush(Color.FromRgb(_color.R, _color.G, _color.B));
        _previewHexText.Text = _color.ToHex();
        _previewRgbText.Text = _color.ToRgbString();
        AutomationProperties.SetName(_previewBorder, $"{Loc.T("颜色预览")} {_color.ToHex()}");
    }

    private void ShowError(string message)
    {
        _errorText.Text = message;
        _errorText.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Confirm()
    {
        if (!_okButton.IsEnabled)
        {
            return;
        }

        SelectedColor = _color;
        DialogResult = true;
    }
}
