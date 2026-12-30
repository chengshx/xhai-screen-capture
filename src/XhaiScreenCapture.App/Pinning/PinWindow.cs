using System.IO;
using XhaiScreenCapture.Core.Ui;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.App.Ocr;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Pinning;

namespace XhaiScreenCapture.App.Pinning;

/// <summary>
/// 贴图置顶窗口：无边框、置顶、不出现在任务栏/Alt+Tab；初始 100% 贴在原选区位置（物理尺寸 = 图像像素尺寸）。
/// 左键拖动移动；滚轮以鼠标为锚点 10% 步进缩放（10%–800%）；Ctrl+滚轮调不透明度（30%–100%）；
/// v0.17 右键菜单：复制图像 / 另存为… / 提取文字 / 向右旋转 90° / 向左旋转 90° / 水平翻转 / 垂直翻转 /
/// 鼠标穿透 / 关闭；旋转/翻转直接变换当前图像（输出保持原始分辨率、窗口中心与缩放不变）；提取文字复用 OCR 结果面板；
/// 鼠标穿透通过 WS_EX_TRANSPARENT 使点击落到下层窗口，仅可通过托盘「取消贴图鼠标穿透」恢复，不持久化。
/// 缩放只影响显示窗口尺寸，复制/另存为/OCR/持久化均使用当前（变换后）原始像素分辨率图像。
/// </summary>
internal sealed class PinWindow : Window
{
    // v0.8 深色浮层与风格 A 协调：强调色 #38BDF8、成功 #6CCB5F、错误 #FF99A4。
    private static readonly Brush NormalBorderBrush = FrozenBrush(0xFF, 0x38, 0xBD, 0xF8);
    private static readonly Brush SuccessBorderBrush = FrozenBrush(0xFF, 0x6C, 0xCB, 0x5F);
    private static readonly Brush ErrorBorderBrush = FrozenBrush(0xFF, 0xFF, 0x99, 0xA4);

    private const long WsExTransparent = 0x00000020L;

    private readonly int _id;
    private readonly Func<string?> _saveDirectoryProvider;
    private readonly Func<string?>? _fileNameTemplateProvider;
    private readonly Action<BitmapSource>? _onPngSaved;
    private readonly Action<BitmapSource, string>? _onSavedWithPath;
    private readonly Func<OcrLanguageMode> _ocrLanguageProvider;
    private readonly Func<SaveFormat> _saveFormatProvider;
    private readonly Func<ImageQuality> _imageQualityProvider;
    private readonly Border _frameBorder;
    private readonly Image _imageControl;
    private readonly ContextMenu _contextMenu;
    private readonly MenuItem _clickThroughItem;

    private BitmapSource _image;
    private bool _clickThrough;

    private IntPtr _hwnd;
    private PixelRect _bounds;
    private double _zoom = 1.0;
    private double _opacityValue = PinZoom.DefaultOpacity;
    private double _scaleX = 1.0;
    private double _scaleY = 1.0;
    private bool _dragging;
    private PixelPoint _dragStartCursor;
    private PixelRect _dragStartBounds;
    private bool _closing;
    private bool _hiddenForCapture;
    private DispatcherTimer? _flashTimer;

    public PinWindow(
        int id,
        BitmapSource image,
        PixelRect originRect,
        Func<string?> saveDirectoryProvider,
        Func<string?>? fileNameTemplateProvider = null,
        Action<BitmapSource>? onPngSaved = null,
        Func<OcrLanguageMode>? ocrLanguageProvider = null,
        Func<SaveFormat>? saveFormatProvider = null,
        Func<ImageQuality>? imageQualityProvider = null,
        double initialZoom = 1.0,
        double initialOpacity = 1.0,
        Action<BitmapSource, string>? onSavedWithPath = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(saveDirectoryProvider);
        _onPngSaved = onPngSaved;
        _onSavedWithPath = onSavedWithPath;
        _id = id;
        _image = image.IsFrozen ? image : image.Clone();
        _saveDirectoryProvider = saveDirectoryProvider;
        _fileNameTemplateProvider = fileNameTemplateProvider;
        _ocrLanguageProvider = ocrLanguageProvider ?? (() => OcrLanguageMode.Auto);
        _saveFormatProvider = saveFormatProvider ?? (() => SaveFormat.Png);
        _imageQualityProvider = imageQualityProvider ?? (() => ImageQuality.Medium);
        _bounds = PinZoom.InitialBounds(originRect);
        _zoom = Math.Clamp(double.IsFinite(initialZoom) ? initialZoom : 1.0, PinZoom.MinZoom, PinZoom.MaxZoom);
        _opacityValue = Math.Clamp(double.IsFinite(initialOpacity) ? initialOpacity : PinZoom.DefaultOpacity, PinZoom.MinOpacity, PinZoom.DefaultOpacity);
        Opacity = _opacityValue;

        Title = $"xhai-pin-{id}";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        ShowActivated = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = 0;
        Top = 0;
        Width = 10;
        Height = 10;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        Focusable = true;

        _imageControl = new Image
        {
            Source = _image,
            Stretch = Stretch.Fill,
            IsHitTestVisible = false,
            SnapsToDevicePixels = true,
        };
        RenderOptions.SetBitmapScalingMode(_imageControl, BitmapScalingMode.HighQuality);

        _frameBorder = new Border
        {
            // 透明背景：多边形选区贴图外接矩形内、多边形外的区域保持透明，只显示多边形内容与边框。
            Background = Brushes.Transparent,
            BorderBrush = NormalBorderBrush,
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(6),
            ClipToBounds = true,
            Child = _imageControl,
            Focusable = true,
            FocusVisualStyle = null,
            IsHitTestVisible = true,
        };
        AutomationProperties.SetName(_frameBorder, Loc.F($"贴图 {id}"));
        _frameBorder.PreviewMouseWheel += OnFramePreviewMouseWheel;

        _contextMenu = BuildContextMenu();
        _clickThroughItem = (MenuItem)_contextMenu.Items[_contextMenu.Items.Count - 3];
        _frameBorder.ContextMenu = _contextMenu;
        ContextMenu = _contextMenu;
        Content = _frameBorder;

        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) =>
        {
            RefreshScale();
            ApplyCurrentBounds(show: true);
        };
        DpiChanged += (_, _) =>
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                if (_closing)
                {
                    return;
                }

                RefreshScale();
                ApplyCurrentBounds(show: true);
            }));
        };
        Closed += (_, _) =>
        {
            _closing = true;
            _flashTimer?.Stop();
        };
    }

    public int PinId => _id;

    /// <summary>v0.24：界面语言即时预览时刷新贴图右键菜单文案/UIA 名（不改变图像、位置、缩放与穿透状态）。</summary>
    public void RefreshLanguage()
    {
        ItemCollection items = _contextMenu.Items;
        if (items.Count == 12)
        {
            SetMenuItemText(items[0], Loc.T("复制图像"), Loc.T("复制图像"));
            SetMenuItemText(items[1], Loc.T("另存为…"), Loc.T("贴图另存为"));
            SetMenuItemText(items[2], Loc.T("提取文字"), Loc.T("提取文字"));
            SetMenuItemText(items[4], Loc.T("向右旋转 90°"), Loc.T("向右旋转 90°"));
            SetMenuItemText(items[5], Loc.T("向左旋转 90°"), Loc.T("向左旋转 90°"));
            SetMenuItemText(items[6], Loc.T("水平翻转"), Loc.T("水平翻转"));
            SetMenuItemText(items[7], Loc.T("垂直翻转"), Loc.T("垂直翻转"));
            SetMenuItemText(items[9], Loc.T("鼠标穿透"), Loc.T("鼠标穿透"));
            SetMenuItemText(items[11], Loc.T("关闭"), Loc.T("关闭贴图"));
        }

        AutomationProperties.SetName(_frameBorder, Loc.F($"贴图 {_id}"));
    }

    private static void SetMenuItemText(object item, string header, string automationName)
    {
        if (item is MenuItem menuItem)
        {
            menuItem.Header = header;
            AutomationProperties.SetName(menuItem, automationName);
        }
    }

    public PixelRect Bounds => _bounds;

    public double Zoom => _zoom;

    public double PinOpacity => _opacityValue;

    public BitmapSource CurrentImage => _image;

    public bool IsClickThrough => _clickThrough;

    private double ScaleX => _scaleX > 0.1 ? _scaleX : 1.0;

    private double ScaleY => _scaleY > 0.1 ? _scaleY : 1.0;

    private ContextMenu BuildContextMenu()
    {
        var menu = new ContextMenu();
        AppTheme.ApplyDarkContextMenuStyle(menu);

        var copyItem = new MenuItem { Header = Loc.T("复制图像") };
        AppTheme.StyleDarkMenuItem(copyItem);
        AutomationProperties.SetName(copyItem, Loc.T("复制图像"));
        copyItem.Click += (_, _) => CopyImage();
        menu.Items.Add(copyItem);

        var saveItem = new MenuItem { Header = Loc.T("另存为…") };
        AppTheme.StyleDarkMenuItem(saveItem);
        AutomationProperties.SetName(saveItem, Loc.T("贴图另存为"));
        saveItem.Click += (_, _) => SaveAsPng();
        menu.Items.Add(saveItem);

        var ocrItem = new MenuItem { Header = Loc.T("提取文字") };
        AppTheme.StyleDarkMenuItem(ocrItem);
        AutomationProperties.SetName(ocrItem, Loc.T("提取文字"));
        ocrItem.Click += (_, _) => ExtractText();
        menu.Items.Add(ocrItem);

        menu.Items.Add(CreateSeparator());

        var rotateRightItem = new MenuItem { Header = Loc.T("向右旋转 90°") };
        AppTheme.StyleDarkMenuItem(rotateRightItem);
        AutomationProperties.SetName(rotateRightItem, Loc.T("向右旋转 90°"));
        rotateRightItem.Click += (_, _) => ApplyTransform(PinTransformKind.RotateRight90);
        menu.Items.Add(rotateRightItem);

        var rotateLeftItem = new MenuItem { Header = Loc.T("向左旋转 90°") };
        AppTheme.StyleDarkMenuItem(rotateLeftItem);
        AutomationProperties.SetName(rotateLeftItem, Loc.T("向左旋转 90°"));
        rotateLeftItem.Click += (_, _) => ApplyTransform(PinTransformKind.RotateLeft90);
        menu.Items.Add(rotateLeftItem);

        var flipHorizontalItem = new MenuItem { Header = Loc.T("水平翻转") };
        AppTheme.StyleDarkMenuItem(flipHorizontalItem);
        AutomationProperties.SetName(flipHorizontalItem, Loc.T("水平翻转"));
        flipHorizontalItem.Click += (_, _) => ApplyTransform(PinTransformKind.FlipHorizontal);
        menu.Items.Add(flipHorizontalItem);

        var flipVerticalItem = new MenuItem { Header = Loc.T("垂直翻转") };
        AppTheme.StyleDarkMenuItem(flipVerticalItem);
        AutomationProperties.SetName(flipVerticalItem, Loc.T("垂直翻转"));
        flipVerticalItem.Click += (_, _) => ApplyTransform(PinTransformKind.FlipVertical);
        menu.Items.Add(flipVerticalItem);

        menu.Items.Add(CreateSeparator());

        var clickThroughItem = new MenuItem { Header = Loc.T("鼠标穿透"), IsCheckable = true, IsChecked = false };
        AppTheme.StyleDarkMenuItem(clickThroughItem);
        AutomationProperties.SetName(clickThroughItem, Loc.T("鼠标穿透"));
        clickThroughItem.Click += (_, _) => SetClickThrough(!_clickThrough);
        menu.Items.Add(clickThroughItem);

        menu.Items.Add(CreateSeparator());

        var closeItem = new MenuItem { Header = Loc.T("关闭") };
        AppTheme.StyleDarkMenuItem(closeItem);
        AutomationProperties.SetName(closeItem, Loc.T("关闭贴图"));
        closeItem.Click += (_, _) => Close();
        menu.Items.Add(closeItem);

        return menu;
    }

    private static Separator CreateSeparator()
    {
        var separator = new Separator();
        AppTheme.StyleDarkSeparator(separator);
        return separator;
    }

    /// <summary>v0.14 截图时隐藏贴图：用 ShowWindow 隐藏/恢复（不激活、不关闭，保持位置/缩放/透明度状态）。</summary>
    public bool SetHiddenForCapture(bool hidden)
    {
        if (_closing || _hwnd == IntPtr.Zero || _hiddenForCapture == hidden)
        {
            return false;
        }

        NativeMethods.ShowWindow(_hwnd, hidden ? NativeMethods.SW_HIDE : NativeMethods.SW_SHOWNOACTIVATE);
        if (!hidden)
        {
            // 恢复显示时保持置顶且不激活（不抢覆盖层/目标窗口焦点）。
            NativeMethods.SetWindowPos(
                _hwnd,
                NativeMethods.HWND_TOPMOST,
                0,
                0,
                0,
                0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        }

        _hiddenForCapture = hidden;
        return true;
    }

    public bool IsHiddenForCapture => _hiddenForCapture;

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        long exStyle = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        NativeMethods.SetWindowLongPtr(
            _hwnd,
            NativeMethods.GWL_EXSTYLE,
            new IntPtr(exStyle | NativeMethods.WS_EX_TOOLWINDOW));
        RefreshScale();
        ApplyCurrentBounds(show: true);
    }

    private void RefreshScale()
    {
        uint dpi = _hwnd != IntPtr.Zero ? NativeMethods.GetDpiForWindow(_hwnd) : 0;
        if (dpi >= 96)
        {
            _scaleX = dpi / 96.0;
            _scaleY = dpi / 96.0;
            return;
        }

        try
        {
            DpiScale d = VisualTreeHelper.GetDpi(this);
            if (d.DpiScaleX > 0.1 && d.DpiScaleY > 0.1)
            {
                _scaleX = d.DpiScaleX;
                _scaleY = d.DpiScaleY;
            }
        }
        catch
        {
            _scaleX = 1.0;
            _scaleY = 1.0;
        }
    }

    private void ApplyCurrentBounds(bool show)
    {
        if (_hwnd == IntPtr.Zero || _closing)
        {
            return;
        }

        // 先让 WPF 逻辑尺寸与目标物理尺寸一致（每屏 DPI 换算），再用 SetWindowPos 精确落在物理像素位置。
        Width = Math.Max(1, _bounds.Width) / ScaleX;
        Height = Math.Max(1, _bounds.Height) / ScaleY;
        uint flags = NativeMethods.SWP_NOACTIVATE | (show ? NativeMethods.SWP_SHOWWINDOW : 0);
        NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, _bounds.X, _bounds.Y, _bounds.Width, _bounds.Height, flags);
    }

    private void ApplyPositionOnly()
    {
        if (_hwnd == IntPtr.Zero || _closing)
        {
            return;
        }

        NativeMethods.SetWindowPos(
            _hwnd,
            NativeMethods.HWND_TOPMOST,
            _bounds.X,
            _bounds.Y,
            _bounds.Width,
            _bounds.Height,
            NativeMethods.SWP_NOACTIVATE);
    }

    private static PixelPoint GetCursorGlobal() =>
        NativeMethods.GetCursorPos(out NativeMethods.POINT pt) ? new PixelPoint(pt.X, pt.Y) : new PixelPoint(0, 0);

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        if (_closing || _dragging)
        {
            return;
        }

        // 悬停即激活，便于直接按 Esc 关闭当前贴图。
        try
        {
            Activate();
            _frameBorder.Focus();
            Keyboard.Focus(_frameBorder);
        }
        catch (Exception ex)
        {
            AppLog.Error("pin activate on hover failed", ex);
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (_closing || e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }

        _dragging = true;
        _dragStartCursor = GetCursorGlobal();
        _dragStartBounds = _bounds;
        CaptureMouse();
        _frameBorder.Focus();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging || _closing)
        {
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed)
        {
            EndDrag();
            return;
        }

        PixelPoint cursor = GetCursorGlobal();
        int dx = cursor.X - _dragStartCursor.X;
        int dy = cursor.Y - _dragStartCursor.Y;
        int newX = _dragStartBounds.X + dx;
        int newY = _dragStartBounds.Y + dy;
        if (newX == _bounds.X && newY == _bounds.Y)
        {
            return;
        }

        _bounds = new PixelRect(newX, newY, _bounds.Width, _bounds.Height);
        ApplyPositionOnly();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (_dragging)
        {
            EndDrag();
            e.Handled = true;
        }
    }

    private void EndDrag()
    {
        if (!_dragging)
        {
            return;
        }

        _dragging = false;
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        _frameBorder.Focus();
        AppLog.Info($"pin action=drag id={_id} bounds=({_bounds.X},{_bounds.Y},{_bounds.Width},{_bounds.Height}) zoom={_zoom:0.##}");
    }

    private void OnFramePreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        HandleWheelDelta(e.Delta);
        e.Handled = true;
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        HandleWheelDelta(e.Delta);
        e.Handled = true;
    }

    private void HandleWheelDelta(int delta)
    {
        if (_closing || delta == 0)
        {
            return;
        }

        PixelPoint anchor = GetCursorGlobal();

        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            (double opacity, bool changed) = PinZoom.AdjustOpacity(_opacityValue, delta);
            _opacityValue = opacity;
            Opacity = opacity;
            if (changed)
            {
                AppLog.Info($"pin action=opacity id={_id} opacity={opacity:0.##}");
            }

            return;
        }

        PinZoomResult result = PinZoom.ZoomAt(_bounds, _image.PixelWidth, _image.PixelHeight, _zoom, delta, anchor);
        if (!result.Changed)
        {
            return;
        }

        _zoom = result.Zoom;
        _bounds = result.Bounds;
        RefreshScale();
        Width = Math.Max(1, _bounds.Width) / ScaleX;
        Height = Math.Max(1, _bounds.Height) / ScaleY;
        ApplyCurrentBounds(show: true);
        _frameBorder.Focus();
        Keyboard.Focus(_frameBorder);
        AppLog.Info($"pin action=zoom id={_id} zoom={_zoom:0.##} bounds=({_bounds.X},{_bounds.Y},{_bounds.Width},{_bounds.Height}) anchor=({anchor.X},{anchor.Y}) image={_image.PixelWidth}x{_image.PixelHeight}");
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (_closing)
        {
            return;
        }

        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            AppLog.Info($"pin action=esc-close id={_id}");
            Close();
        }
    }

    /// <summary>v0.17 鼠标穿透开关（不持久化）：WS_EX_TRANSPARENT 让点击落到下方窗口；禁用时恢复置顶显示。</summary>
    public bool SetClickThrough(bool enabled)
    {
        if (_closing || _hwnd == IntPtr.Zero || _clickThrough == enabled)
        {
            return false;
        }

        if (enabled && _dragging)
        {
            EndDrag();
        }

        long exStyle = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        long updated = PinWindowStyles.SetClickThrough(exStyle, enabled);
        NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(updated));
        _clickThrough = enabled;
        _clickThroughItem.IsChecked = enabled;
        if (!enabled)
        {
            RefreshScale();
            Width = Math.Max(1, _bounds.Width) / ScaleX;
            Height = Math.Max(1, _bounds.Height) / ScaleY;
            ApplyCurrentBounds(show: true);
        }

        AppLog.Info($"pin action=click-through id={_id} enabled={enabled} bounds=({_bounds.X},{_bounds.Y},{_bounds.Width},{_bounds.Height})");
        return true;
    }

    /// <summary>v0.17 旋转/翻转当前贴图图像：保持当前缩放，窗口中心不变，尺寸按变换后的图像像素与缩放适配。</summary>
    private void ApplyTransform(PinTransformKind kind)
    {
        if (_closing)
        {
            return;
        }

        try
        {
            int width = _image.PixelWidth;
            int height = _image.PixelHeight;
            BitmapSource source = _image;
            if (source.Format != PixelFormats.Bgra32)
            {
                var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
                converted.Freeze();
                source = converted;
            }

            int stride = checked(width * 4);
            var pixels = new byte[checked(stride * height)];
            source.CopyPixels(pixels, stride, 0);
            byte[] transformed = PinImageTransform.TransformBgra(pixels, width, height, kind);
            (int newWidth, int newHeight) = PinImageTransform.GetTransformedSize(width, height, kind);
            BitmapSource newImage = BitmapSource.Create(newWidth, newHeight, 96, 96, PixelFormats.Bgra32, null, transformed, newWidth * 4);
            newImage.Freeze();
            _image = newImage;
            _imageControl.Source = newImage;

            (int displayWidth, int displayHeight) = PinZoom.ComputePixelSize(newWidth, newHeight, _zoom);
            int centerX = (int)Math.Round(_bounds.X + _bounds.Width / 2.0, MidpointRounding.AwayFromZero);
            int centerY = (int)Math.Round(_bounds.Y + _bounds.Height / 2.0, MidpointRounding.AwayFromZero);
            _bounds = new PixelRect(centerX - displayWidth / 2, centerY - displayHeight / 2, displayWidth, displayHeight);
            RefreshScale();
            Width = Math.Max(1, _bounds.Width) / ScaleX;
            Height = Math.Max(1, _bounds.Height) / ScaleY;
            ApplyCurrentBounds(show: true);
            AppLog.Info($"pin action=transform kind={kind} id={_id} image={newWidth}x{newHeight} zoom={_zoom:0.##} bounds=({_bounds.X},{_bounds.Y},{_bounds.Width},{_bounds.Height})");
            FlashBorder(SuccessBorderBrush);
        }
        catch (Exception ex)
        {
            AppLog.Error($"pin transform failed id={_id} kind={kind}", ex);
            FlashBorder(ErrorBorderBrush);
        }
    }

    /// <summary>v0.17 贴图 OCR：对当前（变换后）图像打开 OCR 结果面板（使用当前 OCR 语言设置与逐行复制/可编辑能力）。</summary>
    private void ExtractText()
    {
        if (_closing)
        {
            return;
        }

        try
        {
            OcrLanguageMode language = _ocrLanguageProvider();
            AppLog.Info($"pin action=ocr-start id={_id} image={_image.PixelWidth}x{_image.PixelHeight} zoom={_zoom:0.##} language={OcrLanguageModes.ToSettingsValue(language)}");
            var window = new OcrResultWindow(_image, language) { Owner = this };
            window.ShowDialog();
            AppLog.Info($"pin action=ocr-done id={_id}");
        }
        catch (Exception ex)
        {
            AppLog.Error($"pin ocr failed id={_id}", ex);
            FlashBorder(ErrorBorderBrush);
        }

        if (!_closing)
        {
            _frameBorder.Focus();
        }
    }

    private void CopyImage()
    {
        try
        {
            ClipboardWriter.Copy(_image);
            AppLog.Info($"pin action=copy id={_id} width={_image.PixelWidth} height={_image.PixelHeight} zoom={_zoom:0.##}");
            FlashBorder(SuccessBorderBrush);
        }
        catch (Exception ex)
        {
            AppLog.Error("pin copy failed", ex);
            FlashBorder(ErrorBorderBrush);
        }
    }

    private void SaveAsPng()
    {
        string directory = CaptureNaming.ResolveSaveDirectory(_saveDirectoryProvider());
        try
        {
            Directory.CreateDirectory(directory);
        }
        catch (Exception ex)
        {
            AppLog.Error($"pin create save dir failed: {directory}", ex);
            directory = CaptureNaming.GetDefaultDirectory();
        }

        // v0.18：保存格式/质量跟随当前设置；贴图无关联窗口，{window}/{app} 为空；{w}/{h}=贴图图像尺寸。
        SaveFormat format = _saveFormatProvider();
        if (!Enum.IsDefined(format))
        {
            format = SaveFormat.Png;
        }

        ImageQuality quality = _imageQualityProvider();
        if (!Enum.IsDefined(quality))
        {
            quality = ImageQuality.Medium;
        }

        var dialog = new SaveFileDialog
        {
            Title = Loc.F($"贴图另存为 {SaveFormats.GetDisplayName(format)}"),
            Filter = SaveFormats.GetDialogFilter(format),
            DefaultExt = SaveFormats.GetExtension(format),
            AddExtension = true,
            OverwritePrompt = true,
            FileName = CaptureNaming.FormatFileName(DateTime.Now, CaptureFileType.Pin, _fileNameTemplateProvider?.Invoke(), CaptureNaming.NextSequence(), format, _image.PixelWidth, _image.PixelHeight, null, null),
            InitialDirectory = Directory.Exists(directory) ? directory : string.Empty,
            RestoreDirectory = true,
        };

        if (dialog.ShowDialog(this) != true)
        {
            _frameBorder.Focus();
            return;
        }

        string path = CaptureNaming.EnsureExtension(dialog.FileName, format);
        try
        {
            ImageWriter.Save(_image, path, format, quality);
            AppLog.Info($"pin action=save id={_id} path=\"{path}\" width={_image.PixelWidth} height={_image.PixelHeight} zoom={_zoom:0.##} format={SaveFormats.ToSettingsValue(format)} quality={ImageQualities.ToSettingsValue(quality)}");
            FlashBorder(SuccessBorderBrush);
            if (_onPngSaved is not null)
            {
                try
                {
                    _onPngSaved(_image);
                }
                catch (Exception callbackEx)
                {
                    AppLog.Error("pin png-saved callback failed", callbackEx);
                }
            }

            if (_onSavedWithPath is not null)
            {
                try
                {
                    _onSavedWithPath(_image, path);
                }
                catch (Exception callbackEx)
                {
                    AppLog.Error("pin saved-with-path callback failed", callbackEx);
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("pin save failed", ex);
            FlashBorder(ErrorBorderBrush);
        }

        _frameBorder.Focus();
    }

    private void FlashBorder(Brush brush)
    {
        _frameBorder.BorderBrush = brush;
        _flashTimer ??= new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(450) };
        _flashTimer.Stop();
        _flashTimer.Tick -= OnFlashTimerTick;
        _flashTimer.Tick += OnFlashTimerTick;
        _flashTimer.Start();
    }

    private void OnFlashTimerTick(object? sender, EventArgs e)
    {
        _flashTimer?.Stop();
        if (!_closing)
        {
            _frameBorder.BorderBrush = NormalBorderBrush;
        }
    }

    private static Brush FrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
