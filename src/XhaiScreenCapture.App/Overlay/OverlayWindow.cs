using System.Collections.Concurrent;
using XhaiScreenCapture.Core.Ui;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using XhaiScreenCapture.App.Capture;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Rendering;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.App.Windows;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Magnifier;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.App.Overlay;

/// <summary>
/// 单个显示器的冻结覆盖窗口。窗口本身不透明（不使用 AllowsTransparency），
/// 在自绘画布中以物理像素坐标系绘制冻结图、暗遮罩、高亮/选区、标注预览与选区边框，
/// 工具栏与文字输入框作为 WPF 子控件叠加。一个覆盖窗口只负责其所在显示器内的选区。
/// </summary>
internal sealed class OverlayWindow : Window
{
    private const double SelectionBorderDip = 2.0;
    private const double HandleSizeDip = 10.0;
    private const double HandleHitToleranceDip = 8.0;
    private const double ClickThresholdDip = 4.0;

    private static readonly Brush DimBrush = FrozenBrush(0x80, 0x00, 0x00, 0x00);
    // v0.8 深色浮层与风格 A 协调：选区/角标/放大镜/提示条统一 #202020 + #3A3A3A 描边 + #38BDF8 强调色。
    private static readonly Brush AccentBrush = FrozenBrush(0xFF, 0x38, 0xBD, 0xF8);
    private static readonly Brush BorderShadowBrush = FrozenBrush(0x66, 0x00, 0x00, 0x00);
    private static readonly Brush BadgeBackgroundBrush = FrozenBrush(0xF2, 0x20, 0x20, 0x20);
    private static readonly Brush BadgeTextBrush = FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Brush MagnifierBackgroundBrush = FrozenBrush(0xF5, 0x20, 0x20, 0x20);
    private static readonly Brush MagnifierHintBrush = FrozenBrush(0xFF, 0xC5, 0xC5, 0xC5);
    private static readonly Brush MagnifierFeedbackBrush = FrozenBrush(0xFF, 0x6C, 0xCB, 0x5F);
    private static readonly Brush MagnifierErrorBrush = FrozenBrush(0xFF, 0xFF, 0x99, 0xA4);
    private static readonly Brush GuideMonitorBrush = FrozenBrush(0xFF, 0xFC, 0xE1, 0x00);
    private static readonly Brush GuideWindowBrush = FrozenBrush(0xFF, 0x38, 0xBD, 0xF8);
    private static readonly ConcurrentDictionary<RgbColor, SolidColorBrush> MagnifierBrushCache = new();
    private static Typeface BadgeTypeface => AppTheme.CreateTypeface(FontWeights.Normal);
    private static Typeface InputTypeface => AppTheme.CreateTypeface(FontWeights.SemiBold);
    private static readonly CultureInfo UiCulture = CultureInfo.GetCultureInfo("zh-CN");
    private static readonly (SelectionHandle Handle, double Fx, double Fy)[] HandleAnchors =
    {
        (SelectionHandle.TopLeft, 0, 0),
        (SelectionHandle.Top, 0.5, 0),
        (SelectionHandle.TopRight, 1, 0),
        (SelectionHandle.Right, 1, 0.5),
        (SelectionHandle.BottomRight, 1, 1),
        (SelectionHandle.Bottom, 0.5, 1),
        (SelectionHandle.BottomLeft, 0, 1),
        (SelectionHandle.Left, 0, 0.5),
    };

    private readonly CaptureSession _session;
    private readonly FrozenFrame _frame;
    private readonly CaptureOptions _options;
    private readonly OverlayView _view;
    private readonly Canvas _chrome;
    private readonly ToolbarControl _toolbar;
    private readonly AnnotationHistory _history = new();
    private readonly PolygonCapture _polygon = new();
    private readonly Border _hintBar;
    private readonly TextBlock _hintText;
    private DispatcherTimer? _hintTimer;
    private string? _noticeText;
    private DateTime _noticeUntilUtc;
    private string? _lastHintLog;

    private double _scaleX = 1.0;
    private double _scaleY = 1.0;
    private bool _scaleReady;

    private bool _closing;
    private bool _contentRenderedReported;
    private HwndSource? _hwndSource;
    private IntPtr _savedImeContext;
    private bool _imeSuppressed;

    private PixelRect? _hoverRect;
    private IntPtr _hoverWindowHandle;
    private IntPtr _dragStartWindowHandle;
    private IntPtr _selectionWindowHandle;
    private bool _isSelecting;
    private PixelPoint _dragAnchor;
    private PixelPoint _dragCurrent;
    private PixelRect _dragStartHover;

    private bool _hasSelection;
    private PixelRect _selection;

    private bool _isResizing;
    private SelectionHandle _resizeHandle;
    private PixelRect _resizeOriginal;

    // v0.14 选区整体拖动（选择工具内空白处拖动，或任意工具下空格+拖动；仅矩形选区）
    private bool _isDraggingSelection;
    private PixelRect _selectionDragOriginal;
    private PixelPoint _selectionDragAnchor;

    // v0.14 标注选择/编辑（选择工具）
    private int _selectedAnnotationIndex = -1;
    private bool _isMovingAnnotation;
    private int _moveAnnotationIndex = -1;
    private Annotation? _moveAnnotationOriginal;
    private PixelPoint _moveAnnotationAnchor;
    private Annotation? _annotationMovePreview;

    private bool _isDrawing;
    private PixelPoint _drawStart;
    private Annotation? _draft;
    private List<PixelPoint>? _draftPoints;

    // v0.8 多边形截图
    private PixelPoint _polygonHover;
    private bool _hasPolygonHover;
    private bool _isDraggingPolygonVertex;
    private int _polygonDragIndex = -1;

    private ToolKind _activeTool = ToolKind.Rectangle;
    private RgbColor _activeColor = RgbColor.Red;
    private bool _activeColorFromCustom;
    private IReadOnlyList<RgbColor> _recentCustomColors = Array.Empty<RgbColor>();
    private StrokeWidthTier _activeWidth = StrokeWidthTier.Medium;

    private bool _isEditingText;
    private int _editingTextIndex = -1;
    private PixelPoint _textAnchor;
    private TextBox? _textBox;

    // 放大镜 / 取色
    private bool _hasCursorSample;
    private Point _lastCursorDip;
    private PixelPoint _lastCursorGlobal;
    private bool _cursorOverToolbar;
    private string? _pickFeedbackText;
    private DateTime _pickFeedbackUntilUtc;
    private DispatcherTimer? _feedbackTimer;

    // 边缘/窗口吸附
    private SnapTargetSet? _snapTargets;
    private SnapGuide? _activeSnapX;
    private SnapGuide? _activeSnapY;

    public OverlayWindow(CaptureSession session, MonitorInfo monitor, FrozenFrame frame, CaptureOptions options)
    {
        _session = session;
        Monitor = monitor;
        _frame = frame;
        _options = options;
        if (session.IsGifSelectionMode)
        {
            _activeTool = ToolKind.Select;
        }

        Title = "xhai-screen-capture-overlay";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = false;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = 0;
        Top = 0;
        Width = 320;
        Height = 240;
        Background = Brushes.Black;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        Focusable = true;

        // 覆盖层非文字输入状态不需要输入法：禁用窗口级 IME，避免微软拼音等把快捷键报告为 ImeProcessed
        // 或弹出组字候选窗；文字标注的 TextBox 会显式重新启用 IME（InputMethod.SetIsInputMethodEnabled(textBox, true)）。
        InputMethod.SetIsInputMethodEnabled(this, false);

        _view = new OverlayView(this);
        _toolbar = new ToolbarControl { Visibility = Visibility.Collapsed };
        _toolbar.SetShowLabels(options.ToolbarLabels);
        _toolbar.SetCustomColor(options.CustomColor);
        _recentCustomColors = options.RecentCustomColors;
        AppTheme.FontChanged += OnAppThemeFontChanged;
        WireToolbar();
        _toolbar.MouseEnter += (_, _) =>
        {
            _cursorOverToolbar = true;
            _view.InvalidateVisual();
        };
        _toolbar.MouseLeave += (_, _) =>
        {
            _cursorOverToolbar = false;
            _view.InvalidateVisual();
        };

        _hintText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF),
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        _hintBar = new Border
        {
            Background = FrozenBrush(0xE6, 0x20, 0x20, 0x20),
            BorderBrush = FrozenBrush(0xFF, 0x3A, 0x3A, 0x3A),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 6, 12, 6),
            Child = _hintText,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed,
            SnapsToDevicePixels = true,
            UseLayoutRounding = true,
        };
        AutomationProperties.SetName(_hintBar, Loc.T("截图提示条"));

        _chrome = new Canvas { Background = null };
        _chrome.Children.Add(_hintBar);
        _chrome.Children.Add(_toolbar);

        var root = new Grid { Background = Brushes.Black };
        root.Children.Add(_view);
        root.Children.Add(_chrome);
        Content = root;

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        DpiChanged += OnDpiChanged;
        PreviewKeyDown += OnPreviewKeyDown;
        KeyDown += OnPreviewKeyDown;
        Activated += (_, _) =>
        {
            if (_closing)
            {
                return;
            }

            if (_isEditingText)
            {
                RestoreImeForTextInput();
            }
            else
            {
                FocusView();
            }
        };
        ContentRendered += OnContentRendered;
        Closing += OnClosing;
        Closed += OnClosed;
    }

    public MonitorInfo Monitor { get; }

    public FrozenFrame Frame => _frame;

    public IntPtr Handle { get; private set; }

    public bool HasSelection => _hasSelection;

    public PixelRect SelectionGlobal => _selection;

    public bool IsEditingText => _isEditingText;

    public bool IsPolygonEditing => _polygon.IsEditing;

    public bool IsPolygonSelection => _polygon.IsClosed;

    public int PolygonVertexCount => _polygon.VertexCount;

    public bool HasSelectedAnnotation => _selectedAnnotationIndex >= 0 && _selectedAnnotationIndex < _history.AppliedCount;

    public int SelectedAnnotationIndex => HasSelectedAnnotation ? _selectedAnnotationIndex : -1;

    public bool HasSelectedTextAnnotation => TryGetSelectedAnnotation(out Annotation? selected) && selected is TextAnnotation;

    public bool IsPointerBusy => _isSelecting || _isResizing || _isDrawing || _isDraggingPolygonVertex || _isDraggingSelection || _isMovingAnnotation;

    private double ScaleX => _scaleX > 0 ? _scaleX : 1.0;

    private double ScaleY => _scaleY > 0 ? _scaleY : 1.0;

    /// <summary>标注线宽/字号/阴影使用的等比缩放（显示器 DpiX 与 DpiY 通常一致）。</summary>
    private double RenderScale => (ScaleX + ScaleY) / 2.0;

    // ------------------------------------------------------------------ 生命周期

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        Handle = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(Handle);
        _hwndSource?.AddHook(OverlayWndProc);

        // 不出现在 Alt+Tab / 任务栏；不使用 WS_EX_LAYERED（AllowsTransparency=false）。
        long exStyle = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle | NativeMethods.WS_EX_TOOLWINDOW));

        EnforcePhysicalBounds();
    }

    /// <summary>
    /// 空闲/快捷键状态关闭本窗口的 IME 上下文：中文输入法（如微软拼音）不会再吞掉 C/Esc/Enter 等按键，
    /// 也不会因按 C 弹出组字候选窗；进入文字标注编辑前再恢复上下文，保证 TextBox 中文输入法正常。
    /// </summary>
    private void SuppressIme()
    {
        if (Handle == IntPtr.Zero || _imeSuppressed || _isEditingText)
        {
            return;
        }

        _savedImeContext = NativeMethods.ImmAssociateContext(Handle, IntPtr.Zero);
        _imeSuppressed = true;
    }

    private void RestoreImeForTextInput()
    {
        if (Handle == IntPtr.Zero || !_imeSuppressed)
        {
            return;
        }

        NativeMethods.ImmAssociateContext(Handle, _savedImeContext);
        _imeSuppressed = false;
        _savedImeContext = IntPtr.Zero;
    }

    private IntPtr OverlayWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_DISPLAYCHANGE && !_closing)
        {
            AppLog.Info($"event=display-change window=overlay monitor={Monitor.DeviceName}");
            _session.NotifyDisplayChanged("overlay");
        }

        return IntPtr.Zero;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RefreshScale();
        EnforcePhysicalBounds();
        if (_hasSelection)
        {
            RepositionToolbar();
        }

        RefreshHint();
        _view.InvalidateVisual();
    }

    private void OnDpiChanged(object sender, DpiChangedEventArgs e)
    {
        RefreshScale();

        // WPF 处理 WM_DPICHANGED 时可能按建议矩形调整窗口大小；下一轮消息循环再强制回显示器物理边界，
        // 确保跨不同 DPI 显示器时覆盖窗口仍铺满目标屏幕。
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (_closing)
            {
                return;
            }

            EnforcePhysicalBounds();
            RefreshScale();
            UpdateCursorSampleFromSystemCursor();
            RepositionToolbar();
            RefreshHint();
            PositionHint();
            _view.InvalidateVisual();
        }));
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        _session.HandleKey(e, this);
    }

    private void OnContentRendered(object? sender, EventArgs e)
    {
        if (_contentRenderedReported)
        {
            return;
        }

        _contentRenderedReported = true;
        _session.NotifyContentRendered(this);

        // 首帧渲染完成、窗口激活稳定后再确保一次键盘焦点（并关闭空闲态 IME），
        // 避免中文输入法/激活时序导致第一次按键落在窗口而没有进入快捷键处理。
        if (!_isEditingText)
        {
            EnsureViewFocusAndSuppressIme();
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_session.IsClosing || _closing)
        {
            return;
        }

        // 用户通过 Alt+F4 等方式尝试关闭单个覆盖窗口时，取消整个截图会话。
        e.Cancel = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() => _session.Cancel()));
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        AppTheme.FontChanged -= OnAppThemeFontChanged;
        _hwndSource?.RemoveHook(OverlayWndProc);
        _hwndSource = null;
    }

    private void OnAppThemeFontChanged()
    {
        _toolbar.RefreshTheme();
        if (_textBox is not null)
        {
            _textBox.FontFamily = AppTheme.FontFamily;
        }

        _view?.InvalidateVisual();
    }

    public void EnforcePhysicalBounds()
    {
        if (Handle == IntPtr.Zero || _closing)
        {
            return;
        }

        PixelRect b = Monitor.Bounds;
        NativeMethods.SetWindowPos(
            Handle,
            NativeMethods.HWND_TOPMOST,
            b.X,
            b.Y,
            b.Width,
            b.Height,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
    }

    public void ActivateForInput()
    {
        try
        {
            Activate();
        }
        catch (Exception ex)
        {
            AppLog.Error("Activate 覆盖窗口失败", ex);
        }

        if (Handle != IntPtr.Zero && NativeMethods.GetForegroundWindow() != Handle)
        {
            ForceForeground(Handle);
        }

        FocusView();
    }

    /// <summary>当 Windows 前台锁阻止 SetForegroundWindow 时，附加到当前前台线程再重试。</summary>
    private static void ForceForeground(IntPtr hwnd)
    {
        uint currentThread = NativeMethods.GetCurrentThreadId();
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        uint foregroundThread = foreground == IntPtr.Zero ? 0 : NativeMethods.GetWindowThreadProcessId(foreground, out _);
        bool attached = false;
        try
        {
            if (foregroundThread != 0 && foregroundThread != currentThread)
            {
                attached = NativeMethods.AttachThreadInput(currentThread, foregroundThread, true);
            }

            NativeMethods.BringWindowToTop(hwnd);
            NativeMethods.SetForegroundWindow(hwnd);
            NativeMethods.SetFocus(hwnd);
        }
        finally
        {
            if (attached)
            {
                NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
            }
        }
    }

    public void FocusView()
    {
        _view.Focus();
        Keyboard.Focus(_view);
        if (!_isEditingText)
        {
            SuppressIme();
        }

        // 窗口刚显示/激活（WM_ACTIVATE 尚未处理完）时立即 Focus 可能未生效；在输入与空闲优先级各兜底重试一次。
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(EnsureViewFocusAndSuppressIme));
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(EnsureViewFocusAndSuppressIme));
    }

    private void EnsureViewFocusAndSuppressIme()
    {
        if (_closing || _isEditingText)
        {
            return;
        }

        if (!_view.IsKeyboardFocused)
        {
            _view.Focus();
            Keyboard.Focus(_view);
        }

        SuppressIme();
    }

    public void ActivateInitialHover()
    {
        if (_hasSelection || _isSelecting || _session.SelectionOwner is not null)
        {
            return;
        }

        RefreshScale();
        _session.ActivateHover(this);
        UpdateHoverFromCursor();
        UpdateCursorSampleFromSystemCursor();
        FocusView();
        _view.InvalidateVisual();
    }

    public void CloseForSession()
    {
        if (_closing)
        {
            return;
        }

        _closing = true;
        try
        {
            if (_view.IsMouseCaptured)
            {
                _view.ReleaseMouseCapture();
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("释放鼠标捕获失败", ex);
        }

        _textBox = null;
        _isEditingText = false;
        _editingTextIndex = -1;
        _isMovingAnnotation = false;
        _isDraggingSelection = false;
        _moveAnnotationOriginal = null;
        _annotationMovePreview = null;
        _moveAnnotationIndex = -1;
        if (_feedbackTimer is not null)
        {
            _feedbackTimer.Stop();
            _feedbackTimer = null;
        }

        try
        {
            Close();
        }
        catch (Exception ex)
        {
            AppLog.Error("关闭覆盖窗口失败", ex);
        }
    }

    private void RefreshScale()
    {
        try
        {
            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            if (dpi.DpiScaleX > 0.1 && dpi.DpiScaleY > 0.1)
            {
                if (Math.Abs(_scaleX - dpi.DpiScaleX) > 0.0001 || Math.Abs(_scaleY - dpi.DpiScaleY) > 0.0001)
                {
                    AppLog.Info($"overlay dpi monitor={Monitor.DeviceName} scale={dpi.DpiScaleX:0.###}x{dpi.DpiScaleY:0.###}");
                }

                _scaleX = dpi.DpiScaleX;
                _scaleY = dpi.DpiScaleY;
                _scaleReady = true;
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("读取 WPF DPI 失败", ex);
        }
    }

    // ------------------------------------------------------------------ 会话回调 / 工具栏

    public void OnBecameOwner()
    {
        if (_hasSelection)
        {
            _toolbar.Visibility = _session.IsGifSelectionMode ? Visibility.Collapsed : Visibility.Visible;
            if (!_session.IsGifSelectionMode)
            {
                UpdateToolbarState();
                RepositionToolbar();
            }

            if (_session.IsGifSelectionMode)
            {
                PixelRect localGif = MonitorLayout.ToLocal(Monitor, _selection);
                AppLog.Info($"gif-selection local=({localGif.X},{localGif.Y},{_selection.Width},{_selection.Height}) global=({_selection.X},{_selection.Y}) monitor={Monitor.DeviceName} scale={RenderScale:0.###}");
            }
            else
            {
                PixelRect local = MonitorLayout.ToLocal(Monitor, _selection);
                AppLog.Info($"selection local=({local.X},{local.Y},{_selection.Width},{_selection.Height}) global=({_selection.X},{_selection.Y}) monitor={Monitor.DeviceName} scale={RenderScale:0.###} physical polygon={(_polygon.IsClosed ? _polygon.VertexCount : 0)}");
            }
        }
        else
        {
            _toolbar.Visibility = Visibility.Collapsed;
        }

        RefreshHint();
        FocusView();
        _view.InvalidateVisual();
    }

    // ------------------------------------------------------------------ v0.8 多边形截图 / 顶部提示条

    public void RefreshHint()
    {
        if (_closing)
        {
            return;
        }

        string? text = null;
        string mode = "idle";
        if (DateTime.UtcNow < _noticeUntilUtc && !string.IsNullOrEmpty(_noticeText))
        {
            text = _noticeText;
            mode = "notice";
        }
        else if (_polygon.IsEditing)
        {
            text = Loc.F($"多边形截图：左键添加顶点（{_polygon.VertexCount}）· Backspace 撤销 · 双击/Enter 闭合 · Esc/右键取消");
            mode = "polygon-edit";
        }
        else if (_session.IsGifSelectionMode && (_hasSelection || ReferenceEquals(_session.SelectionOwner, this) || ReferenceEquals(_session.HoverMonitor, this)))
        {
            text = _hasSelection
                ? Loc.T("调整选区 · 方向键微移 · Enter 开始录制 · Esc 取消")
                : Loc.T("拖拽选择录制区域 · Enter 开始录制 · Esc 取消");
            mode = "gif-select";
        }
        else if (!_hasSelection && _session.SelectionOwner is null && ReferenceEquals(_session.HoverMonitor, this))
        {
            text = Loc.T("拖拽框选 / 单击选窗 · G 多边形截图 · C 取色 · Esc 取消");
            mode = "idle";
        }

        if (text is null)
        {
            _hintBar.Visibility = Visibility.Collapsed;
            _lastHintLog = null;
            return;
        }

        _hintText.Text = text;
        AutomationProperties.SetName(_hintBar, _session.IsGifSelectionMode ? Loc.T("GIF 录制提示条") : Loc.T("截图提示条"));
        AutomationProperties.SetName(_hintText, text);
        _hintBar.Visibility = Visibility.Visible;
        string signature = mode + "|" + text;
        if (!string.Equals(_lastHintLog, signature, StringComparison.Ordinal))
        {
            _lastHintLog = signature;
            AppLog.Info($"overlay-hint mode={mode} text=\"{text}\"");
        }

        PositionHint();
    }

    private void PositionHint()
    {
        if (_hintBar.Visibility != Visibility.Visible)
        {
            return;
        }

        double viewWidth = _view.ActualWidth > 1 ? _view.ActualWidth : Width;
        if (viewWidth <= 1 || double.IsNaN(viewWidth) || double.IsInfinity(viewWidth))
        {
            return;
        }

        _hintBar.Measure(new Size(Math.Max(120, viewWidth - 24), double.PositiveInfinity));
        double width = _hintBar.DesiredSize.Width;
        if (double.IsNaN(width) || double.IsInfinity(width) || width <= 0)
        {
            width = Math.Max(120, viewWidth - 24);
        }

        Canvas.SetLeft(_hintBar, Math.Max(8, (viewWidth - width) / 2.0));
        Canvas.SetTop(_hintBar, 12);
    }

    public void ShowOverlayNotice(string message)
    {
        if (_closing || string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        _noticeText = message;
        _noticeUntilUtc = DateTime.UtcNow.AddSeconds(3.2);
        if (_hintTimer is null)
        {
            _hintTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            _hintTimer.Tick += (_, _) =>
            {
                if (_closing)
                {
                    _hintTimer?.Stop();
                    return;
                }

                if (DateTime.UtcNow >= _noticeUntilUtc)
                {
                    _noticeText = null;
                    _hintTimer?.Stop();
                    _lastHintLog = null;
                    RefreshHint();
                }
            };
        }

        _hintTimer.Start();
        _lastHintLog = null;
        RefreshHint();
        AppLog.Info($"overlay-notice text=\"{message}\"");
    }

    public void BeginPolygonCapture()
    {
        if (_closing)
        {
            return;
        }

        if (_isEditingText)
        {
            CancelTextEdit();
        }

        bool hadSelection = _hasSelection;
        _hasSelection = false;
        _selection = default;
        _selectionWindowHandle = IntPtr.Zero;
        _history.Clear();
        ClearAnnotationSelectionState();
        _draft = null;
        _draftPoints = null;
        _isDrawing = false;
        _isSelecting = false;
        _isResizing = false;
        _isDraggingPolygonVertex = false;
        _polygonDragIndex = -1;
        _hasPolygonHover = false;
        _activeTool = ToolKind.Rectangle;
        _polygon.Begin();
        _toolbar.Visibility = Visibility.Collapsed;
        _view.Cursor = Cursors.Cross;
        UpdateCursorSampleFromSystemCursor();
        RefreshHint();
        AppLog.Info($"polygon begin clearedSelection={hadSelection}");
        _view.InvalidateVisual();
    }

    public void EndPolygonCapture()
    {
        _polygon.Cancel();
        _hasPolygonHover = false;
        _isDraggingPolygonVertex = false;
        _polygonDragIndex = -1;
        _hasSelection = false;
        _selection = default;
        _selectionWindowHandle = IntPtr.Zero;
        ClearAnnotationSelectionState();
        _toolbar.Visibility = Visibility.Collapsed;
        RefreshHint();
        _view.InvalidateVisual();
    }

    public void OnReturnedToNormalOverlay()
    {
        RefreshHint();
        UpdateHoverFromCursor();
        UpdateCursorSampleFromSystemCursor();
        UpdateCursor(GetCursorGlobal());
        FocusView();
        _view.InvalidateVisual();
    }

    public void UndoPolygonVertex()
    {
        if (!_polygon.IsEditing)
        {
            return;
        }

        bool removed = _polygon.UndoLastVertex();
        AppLog.Info($"polygon vertex undo removed={removed} count={_polygon.VertexCount}");
        RefreshHint();
        _view.InvalidateVisual();
    }

    public void ClosePolygonFromKey()
    {
        if (!_polygon.IsEditing)
        {
            return;
        }

        if (!_polygon.CanClose)
        {
            AppLog.Info($"polygon close ignored vertices={_polygon.VertexCount}");
            RefreshHint();
            return;
        }

        CompletePolygon("key");
    }

    private void CompletePolygon(string source)
    {
        if (!_polygon.TryClose(out PixelRect bounds))
        {
            AppLog.Info($"polygon close ignored vertices={_polygon.VertexCount}");
            return;
        }

        _hasSelection = true;
        _selection = bounds;
        _selectionWindowHandle = IntPtr.Zero;
        _hasPolygonHover = false;
        _isDraggingPolygonVertex = false;
        _polygonDragIndex = -1;
        AppLog.Info($"polygon closed vertices={_polygon.VertexCount} bounds=({bounds.X},{bounds.Y},{bounds.Width},{bounds.Height}) area={PolygonGeometry.Area(_polygon.Vertices):0.#} source={source}");
        _session.SetSelectionOwner(this);
        UpdateCursor(GetCursorGlobal());
        FocusView();
        _view.InvalidateVisual();
    }

    public void ClearHover()
    {
        if (_hoverRect is not null)
        {
            _hoverRect = null;
            _view.InvalidateVisual();
        }
    }

    public void CommitTextEditIfAny()
    {
        if (_isEditingText)
        {
            CommitTextEdit();
        }
    }

    public void Undo()
    {
        if (!_hasSelection)
        {
            return;
        }

        if (_history.Undo())
        {
            NormalizeAnnotationSelectionAfterHistory("undo");
            AppLog.Info($"action=undo applied={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount} selected={SelectedAnnotationIndex}");
            UpdateToolbarState();
            _view.InvalidateVisual();
        }
    }

    public void Redo()
    {
        if (!_hasSelection)
        {
            return;
        }

        if (_history.Redo())
        {
            NormalizeAnnotationSelectionAfterHistory("redo");
            AppLog.Info($"action=redo applied={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount} selected={SelectedAnnotationIndex}");
            UpdateToolbarState();
            _view.InvalidateVisual();
        }
    }

    private bool TryGetSelectedAnnotation(out Annotation annotation)
    {
        if (_selectedAnnotationIndex >= 0 && _selectedAnnotationIndex < _history.AppliedCount)
        {
            annotation = _history[_selectedAnnotationIndex];
            return true;
        }

        annotation = null!;
        return false;
    }

    private void ClearAnnotationSelectionState()
    {
        _selectedAnnotationIndex = -1;
        _isMovingAnnotation = false;
        _moveAnnotationOriginal = null;
        _moveAnnotationAnchor = default;
        _annotationMovePreview = null;
        _moveAnnotationIndex = -1;
    }

    private void NormalizeAnnotationSelectionAfterHistory(string action)
    {
        if (_selectedAnnotationIndex < 0)
        {
            return;
        }

        if (_selectedAnnotationIndex >= _history.AppliedCount)
        {
            AppLog.Info($"annotation-deselect reason={action} index={_selectedAnnotationIndex} applied={_history.AppliedCount}");
            _selectedAnnotationIndex = -1;
        }
    }

    private void SelectAnnotation(int index)
    {
        if (index < 0 || index >= _history.AppliedCount)
        {
            return;
        }

        _selectedAnnotationIndex = index;
        Annotation annotation = _history[index];
        PixelRect bounds = AnnotationEditing.GetBounds(annotation, RenderScale);
        AppLog.Info($"annotation-select index={index} tool={annotation.Tool} color={annotation.Color.ToHex()} width={annotation.Width} bounds=({bounds.X},{bounds.Y},{bounds.Width},{bounds.Height})");
        UpdateToolbarState();
        _view.InvalidateVisual();
    }

    private void ClearAnnotationSelection(string reason)
    {
        if (_selectedAnnotationIndex < 0)
        {
            return;
        }

        AppLog.Info($"annotation-deselect reason={reason} index={_selectedAnnotationIndex}");
        _selectedAnnotationIndex = -1;
        UpdateToolbarState();
        _view.InvalidateVisual();
    }

    /// <summary>v0.14 选择工具：方向键 / Shift+方向键移动选中标注（1 / 10 物理像素），进统一撤销栈。</summary>
    public void MoveSelectedAnnotationBy(int dx, int dy)
    {
        if ((dx == 0 && dy == 0) || !TryGetSelectedAnnotation(out Annotation selected) || IsPointerBusy || _isEditingText)
        {
            return;
        }

        Annotation moved = AnnotationEditing.Translate(selected, dx, dy);
        int index = _selectedAnnotationIndex;
        if (_history.Replace(index, moved))
        {
            AppLog.Info($"annotation-move source=keys index={index} tool={moved.Tool} dx={dx} dy={dy} applied={_history.AppliedCount} undo={_history.UndoCount}");
            UpdateToolbarState();
            _view.InvalidateVisual();
        }
    }

    /// <summary>v0.14 选择工具：Delete / Backspace 删除选中标注（进撤销栈，Ctrl+Z 可恢复）。</summary>
    public void DeleteSelectedAnnotation()
    {
        if (!TryGetSelectedAnnotation(out Annotation selected) || IsPointerBusy || _isEditingText)
        {
            return;
        }

        int index = _selectedAnnotationIndex;
        ToolKind tool = selected.Tool;
        _history.RemoveAt(index);
        _selectedAnnotationIndex = -1;
        AppLog.Info($"annotation-delete index={index} tool={tool} applied={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount}");
        UpdateToolbarState();
        _view.InvalidateVisual();
    }

    /// <summary>v0.14 选择工具：Enter 或双击文字标注重新编辑文字，确认后更新（进撤销栈）。</summary>
    public void EditSelectedText()
    {
        if (TryGetSelectedAnnotation(out Annotation selected) && selected is TextAnnotation text && !_isEditingText)
        {
            AppLog.Info($"annotation-edit-text begin index={_selectedAnnotationIndex} text=\"{text.Text}\"");
            BeginTextEdit(text.Position, text, _selectedAnnotationIndex);
        }
    }

    /// <summary>
    /// v0.16 自动打码：把 OCR 命中区域转为区域马赛克标注（使用当前马赛克样式/强度快照），
    /// 全部标注作为单独一步进入统一撤销/重做栈；预览与导出共用同一渲染路径。
    /// </summary>
    public void ApplyAutoRedact(IReadOnlyList<AutoRedactRegion> regions)
    {
        if (!_hasSelection || regions is null || regions.Count == 0)
        {
            return;
        }

        CommitTextEditIfAny();
        var annotations = new List<Annotation>(regions.Count);
        foreach (AutoRedactRegion region in regions)
        {
            PixelRect b = region.Bounds;
            if (b.Width <= 0 || b.Height <= 0)
            {
                continue;
            }

            annotations.Add(new RegionMosaicAnnotation(
                new PixelPoint(b.Left, b.Top),
                new PixelPoint(b.Right, b.Bottom),
                _options.MosaicBlockSize)
            {
                Style = _options.MosaicStyle,
                Color = _activeColor,
                Width = _activeWidth,
            });
        }

        if (annotations.Count == 0)
        {
            return;
        }

        ClearAnnotationSelectionState();
        _history.AddRange(annotations);
        AppLog.Info($"autoredact applied count={annotations.Count} style={MosaicModes.ToSettingsValue(_options.MosaicStyle)} block={_options.MosaicBlockSize} history={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount}");
        UpdateToolbarState();
        _view.InvalidateVisual();
    }

    public void MoveSelectionBy(int dx, int dy)
    {
        if (!_hasSelection || IsPointerBusy || _isEditingText || _polygon.IsEditing)
        {
            return;
        }

        // v0.14：选中标注时方向键移动标注；未选中时保持原有选区微移行为。
        if (TryGetSelectedAnnotation(out _))
        {
            MoveSelectedAnnotationBy(dx, dy);
            return;
        }

        PixelRect moved;
        if (_polygon.IsClosed)
        {
            moved = _polygon.Translate(dx, dy, Monitor.Bounds);
        }
        else
        {
            moved = SelectionInteraction.Move(_selection, dx, dy, Monitor.Bounds);
        }

        if (moved == _selection)
        {
            return;
        }

        _selection = moved;
        PixelRect local = MonitorLayout.ToLocal(Monitor, _selection);
        AppLog.Info($"selection-moved local=({local.X},{local.Y},{_selection.Width},{_selection.Height}) polygon={(_polygon.IsClosed ? _polygon.VertexCount : 0)}");
        RepositionToolbar();
        _view.InvalidateVisual();
    }

    public BitmapSource ComposeOutput()
    {
        CommitTextEditIfAny();
        IReadOnlyList<PixelPoint>? polygonVertices = _polygon.IsClosed ? _polygon.Vertices.ToArray() : null;
        return ExportComposer.Compose(
            _frame.Original,
            _frame.Bounds,
            _selection,
            _history.Snapshot(),
            RenderScale,
            _frame.GetPixelated,
            polygonVertices,
            _frame.GetMosaic);
    }

    private bool IsPointInSelection(PixelPoint point)
    {
        if (!_hasSelection)
        {
            return false;
        }

        return _polygon.IsClosed ? PolygonGeometry.Contains(_polygon.Vertices, point) : _selection.Contains(point);
    }

    /// <summary>选区冻结原图裁剪（不含任何标注），用于 OCR 提取文字。</summary>
    public BitmapSource CropSelectionOriginalBitmap()
    {
        PixelRect local = MonitorLayout.ToLocal(Monitor, _selection);
        var cropped = new CroppedBitmap(_frame.Original, new Int32Rect(local.X, local.Y, _selection.Width, _selection.Height));
        cropped.Freeze();
        return cropped;
    }

    /// <summary>长截图模式：隐藏冻结覆盖窗口，让用户看到并滚动真实页面。</summary>
    public void SuspendForLongCapture()
    {
        if (_closing)
        {
            return;
        }

        if (_isEditingText)
        {
            CommitTextEdit();
        }

        if (_feedbackTimer is not null)
        {
            _feedbackTimer.Stop();
            _feedbackTimer = null;
        }

        _pickFeedbackText = null;
        _cursorOverToolbar = false;
        try
        {
            if (_view.IsMouseCaptured)
            {
                _view.ReleaseMouseCapture();
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("长截图挂起时释放鼠标捕获失败", ex);
        }

        Hide();
    }

    /// <summary>取消长截图后恢复冻结覆盖层（选区、标注、工具栏保持原样）。</summary>
    public void ResumeFromLongCapture()
    {
        if (_closing)
        {
            return;
        }

        Show();
        RefreshScale();
        EnforcePhysicalBounds();
        if (_hasSelection)
        {
            RepositionToolbar();
        }

        _view.InvalidateVisual();
    }

    private void WireToolbar()
    {
        _toolbar.ToolSelected += tool =>
        {
            if (!_hasSelection)
            {
                return;
            }

            CommitTextEditIfAny();
            if (_activeTool == ToolKind.Select && tool != ToolKind.Select)
            {
                ClearAnnotationSelection("tool-change");
            }
            else if (_activeTool != ToolKind.Select && tool == ToolKind.Select)
            {
                ClearAnnotationSelectionState();
            }

            _activeTool = tool;
            AppLog.Info($"tool={tool} selected={_activeTool == ToolKind.Select}");
            UpdateToolbarState();
            FocusView();
            _view.InvalidateVisual();
        };

        _toolbar.ColorSelected += color =>
        {
            if (!_hasSelection)
            {
                return;
            }

            ApplyActiveColor(color, fromCustom: false);
            FocusView();
        };

        _toolbar.CustomColorClicked += OpenCustomColorPicker;

        _toolbar.WidthSelected += width =>
        {
            if (!_hasSelection)
            {
                return;
            }

            CommitTextEditIfAny();
            _activeWidth = width;
            if (TryGetSelectedAnnotation(out Annotation selected))
            {
                int index = _selectedAnnotationIndex;
                Annotation updated = AnnotationEditing.Restyle(selected, width);
                if (_history.Replace(index, updated))
                {
                    AppLog.Info($"annotation-edit-width index={index} tool={updated.Tool} width={width} applied={_history.AppliedCount} undo={_history.UndoCount}");
                }
            }

            UpdateToolbarState();
            _view.InvalidateVisual();
            FocusView();
        };

        _toolbar.UndoClicked += () =>
        {
            CommitTextEditIfAny();
            Undo();
            FocusView();
        };

        _toolbar.RedoClicked += () =>
        {
            CommitTextEditIfAny();
            Redo();
            FocusView();
        };

        _toolbar.SaveClicked += () =>
        {
            if (!_hasSelection)
            {
                return;
            }

            CommitTextEditIfAny();
            _session.RequestSave(this);
        };

        _toolbar.DoneClicked += () =>
        {
            if (!_hasSelection)
            {
                return;
            }

            CommitTextEditIfAny();
            if (_session.IsGifSelectionMode)
            {
                _session.CommitGifRegion(this);
            }
            else
            {
                _session.CommitCopy(this);
            }
        };

        _toolbar.LongCaptureClicked += () =>
        {
            if (!_hasSelection)
            {
                return;
            }

            CommitTextEditIfAny();
            _session.StartLongCapture(this);
        };

        _toolbar.PinClicked += () =>
        {
            if (!_hasSelection)
            {
                return;
            }

            CommitTextEditIfAny();
            _session.PinSelection(this);
        };

        _toolbar.OcrClicked += () =>
        {
            if (!_hasSelection)
            {
                return;
            }

            CommitTextEditIfAny();
            _session.ExtractText(this);
        };

        _toolbar.AutoRedactClicked += () =>
        {
            if (!_hasSelection)
            {
                return;
            }

            CommitTextEditIfAny();
            _session.AutoRedact(this);
        };

        _toolbar.QrClicked += () =>
        {
            if (!_hasSelection)
            {
                return;
            }

            CommitTextEditIfAny();
            _session.RecognizeQr(this);
        };

        _toolbar.CancelClicked += () =>
        {
            if (_isEditingText)
            {
                CancelTextEdit();
                AppLog.Info("cancel-button text-edit-canceled");
                FocusView();
                return;
            }

            _session.CancelFromButton(this);
        };
    }

    /// <summary>v0.24：切换当前标注颜色（5 色与自定义色共用）；若选中标注则同步改色。</summary>
    private void ApplyActiveColor(RgbColor color, bool fromCustom)
    {
        CommitTextEditIfAny();
        _activeColor = color;
        _activeColorFromCustom = fromCustom;
        if (TryGetSelectedAnnotation(out Annotation selected))
        {
            int index = _selectedAnnotationIndex;
            Annotation updated = AnnotationEditing.Recolor(selected, color);
            if (_history.Replace(index, updated))
            {
                AppLog.Info($"annotation-edit-color index={index} tool={updated.Tool} color={color.ToHex()} applied={_history.AppliedCount} undo={_history.UndoCount}");
            }
        }

        UpdateToolbarState();
        _view.InvalidateVisual();
    }

    /// <summary>v0.24：打开自定义颜色选择器（风格 A 弹窗，HSV/HEX/RGB/最近颜色）；确定后设为当前标注颜色并持久化。</summary>
    private void OpenCustomColorPicker()
    {
        if (!_hasSelection)
        {
            return;
        }

        CommitTextEditIfAny();
        RgbColor initial = _toolbar.CustomColor;
        var picker = new ColorPickerWindow(initial, _recentCustomColors);
        bool? accepted = picker.ShowDialog();
        if (accepted == true && picker.SelectedColor is RgbColor chosen)
        {
            _toolbar.SetCustomColor(chosen);
            _recentCustomColors = CustomColorRules.AddRecent(_recentCustomColors, chosen);
            _options.OnCustomColorChanged?.Invoke(chosen, _recentCustomColors);
            ApplyActiveColor(chosen, fromCustom: true);
            AppLog.Info($"custom-color selected color={chosen.ToHex()} recent={_recentCustomColors.Count}");
        }

        FocusView();
    }

    private void UpdateToolbarState()
    {
        RgbColor displayColor = _activeColor;
        StrokeWidthTier displayWidth = _activeWidth;
        if (TryGetSelectedAnnotation(out Annotation selected))
        {
            // 选中标注时工具栏高亮该标注的实际颜色/线宽。
            displayColor = selected.Color;
            displayWidth = selected.Width;
        }

        bool customSelected = displayColor == _toolbar.CustomColor
            && (_activeColorFromCustom || !RgbColor.Palette.Contains(displayColor));
        _toolbar.UpdateState(_activeTool, displayColor, displayWidth, _history.UndoCount > 0, _history.RedoCount > 0, customSelected);
    }

    private void RepositionToolbar()
    {
        if (!_hasSelection || _toolbar.Visibility != Visibility.Visible)
        {
            return;
        }

        double scaleX = ScaleX > 0.1 ? ScaleX : 1.0;
        double selectionWidthDip = _selection.Width / scaleX;
        // v0.6 放大工具栏：最大宽度下限 1180 DIP（单行纯图标估算 1152 DIP，常见 658 选区不换行）；
        // 窄选区/文字标签/窄屏仍由 ToolbarLayout.ComputeMaxWidth 收紧到显示器可用宽度并按需换行。
        double maxWidth = ToolbarLayout.ComputeMaxWidth(Monitor.Bounds.Width / scaleX, selectionWidthDip);
        _toolbar.MaxWidth = maxWidth;
        _toolbar.Width = double.NaN;
        _toolbar.Height = double.NaN;
        _toolbar.Measure(new Size(maxWidth, double.PositiveInfinity));
        Size desired = _toolbar.DesiredSize;
        if (desired.Width <= 0 || desired.Height <= 0 || double.IsNaN(desired.Width) || double.IsNaN(desired.Height))
        {
            return;
        }

        // v0.8：保存/完成/取消操作组固定在右下侧。
        // v0.10：逻辑组（StackPanel 子容器，组内不换行）换行，颜色 5 色始终同行。
        // v0.11：默认标签两行锚定（工具+捕获扩展 / 颜色/线宽/撤销重做+操作组），行间距 8。
        // v0.12：默认标签两行时工具栏宽度按内容收缩（DesiredSize 由 ToolbarPanel 按实际内容计算，约 1306 DIP），
        //        不再固定铺满 maxWidth；第二行组间 space-between 均布。纯图标/窄屏回退保持 maxWidth（与 v0.11 一致）。
        double toolbarWidth = Math.Min(maxWidth, desired.Width);
        if (toolbarWidth <= 0 || double.IsNaN(toolbarWidth) || double.IsInfinity(toolbarWidth))
        {
            return;
        }

        _toolbar.Width = toolbarWidth;
        _toolbar.Height = desired.Height;

        ToolbarPlacementResult placement = ToolbarPlacement.Compute(_selection, Monitor, toolbarWidth, desired.Height);
        Canvas.SetLeft(_toolbar, placement.Left);
        Canvas.SetTop(_toolbar, placement.Top);
    }

    // ------------------------------------------------------------------ 坐标换算

    private Point GlobalToDip(PixelPoint globalPoint) =>
        new((globalPoint.X - Monitor.Bounds.X) / ScaleX, (globalPoint.Y - Monitor.Bounds.Y) / ScaleY);

    private PixelPoint DipToGlobal(Point dipPoint, bool inclusive)
    {
        int x = Monitor.Bounds.X + (int)Math.Floor(dipPoint.X * ScaleX + 0.0001);
        int y = Monitor.Bounds.Y + (int)Math.Floor(dipPoint.Y * ScaleY + 0.0001);
        var point = new PixelPoint(x, y);
        return inclusive ? MonitorLayout.ClampPointInclusive(Monitor, point) : MonitorLayout.ClampPointExclusive(Monitor, point);
    }

    private int ClickThresholdPx => Math.Max(3, (int)Math.Round(ClickThresholdDip * RenderScale));

    private int HandleTolerancePx => Math.Max(6, (int)Math.Round(HandleHitToleranceDip * RenderScale));

    private static PixelPoint GetCursorGlobal() =>
        NativeMethods.GetCursorPos(out NativeMethods.POINT pt) ? new PixelPoint(pt.X, pt.Y) : new PixelPoint(0, 0);

    // ------------------------------------------------------------------ 放大镜 / 取色 / 吸附 辅助

    private bool IsPickFeedbackActive => _pickFeedbackText is not null && DateTime.UtcNow < _pickFeedbackUntilUtc;

    private bool IsMagnifierVisible => _options.MagnifierEnabled && _hasCursorSample && !_isEditingText && !_cursorOverToolbar;

    private void UpdateCursorSample(Point positionDip, PixelPoint globalExclusive)
    {
        double maxX = Math.Max(0, _view.ActualWidth);
        double maxY = Math.Max(0, _view.ActualHeight);
        _lastCursorDip = new Point(Math.Clamp(positionDip.X, 0, maxX), Math.Clamp(positionDip.Y, 0, maxY));
        _lastCursorGlobal = globalExclusive;
        _hasCursorSample = true;
        _cursorOverToolbar = false;
    }

    private void UpdateCursorSampleFromSystemCursor()
    {
        PixelPoint cursor = GetCursorGlobal();
        PixelPoint sample = MonitorLayout.ClampPointExclusive(Monitor, cursor);
        double viewWidth = _view.ActualWidth > 0 ? _view.ActualWidth : Monitor.Bounds.Width / ScaleX;
        double viewHeight = _view.ActualHeight > 0 ? _view.ActualHeight : Monitor.Bounds.Height / ScaleY;
        var dip = new Point((cursor.X - Monitor.Bounds.X) / ScaleX, (cursor.Y - Monitor.Bounds.Y) / ScaleY);
        _lastCursorDip = new Point(Math.Clamp(dip.X, 0, viewWidth), Math.Clamp(dip.Y, 0, viewHeight));
        _lastCursorGlobal = sample;
        _hasCursorSample = true;
    }

    private static bool IsAltDown() => (NativeMethods.GetAsyncKeyState(0x12) & 0x8000) != 0;

    private SnapTargetSet GetSnapTargets()
    {
        if (_snapTargets is null)
        {
            List<PixelRect> windowRects = WindowProbe.GetVisibleWindowRects((uint)Environment.ProcessId);
            _snapTargets = SnapTargetSet.Build(Monitor.Bounds, windowRects);
            AppLog.Info($"snap-targets monitor={Monitor.DeviceName} windows={windowRects.Count} x={_snapTargets.XTargets.Count} y={_snapTargets.YTargets.Count}");
        }

        return _snapTargets;
    }

    private PixelPoint ApplyDragSnap(PixelPoint rawInclusive)
    {
        SnapOutcome outcome = SnapEngine.SnapDragCorner(
            _dragAnchor,
            rawInclusive,
            Monitor.Bounds,
            GetSnapTargets(),
            _options.SnapThresholdPx,
            _options.SnapEnabled,
            bypass: IsAltDown());
        _activeSnapX = outcome.X;
        _activeSnapY = outcome.Y;
        return outcome.Point;
    }

    private PixelRect ApplyResizeSnap(PixelRect proposed)
    {
        ResizeSnapOutcome outcome = SnapEngine.SnapResize(
            proposed,
            _resizeHandle,
            Monitor.Bounds,
            GetSnapTargets(),
            _options.SnapThresholdPx,
            _options.SnapEnabled,
            bypass: IsAltDown());
        _activeSnapX = outcome.X;
        _activeSnapY = outcome.Y;
        return outcome.Rect;
    }

    private static string DescribeSnap(SnapGuide? x, SnapGuide? y)
    {
        var parts = new List<string>(2);
        if (x is SnapGuide gx) parts.Add($"x={gx.Coordinate} kind={gx.Kind} dist={gx.Distance}");
        if (y is SnapGuide gy) parts.Add($"y={gy.Coordinate} kind={gy.Kind} dist={gy.Distance}");
        return string.Join(" ", parts);
    }

    /// <summary>
    /// 取色按 C：从本屏冻结帧读取 cursorGlobal 处的物理像素，复制 #RRGGBB 文本到剪贴板；
    /// 在放大镜信息区（或放大镜关闭时的顶部 Toast）给出短暂反馈，不退出截图、不产生图片。
    /// </summary>
    public void PickColorAtCursor(PixelPoint cursorGlobal)
    {
        if (_closing || _session.IsClosing)
        {
            return;
        }

        PixelPoint pixel = MonitorLayout.ClampPointExclusive(Monitor, cursorGlobal);
        RgbColor color = _frame.GetSampledColor(pixel);
        string hex = color.ToHex();

        bool clipboardOk;
        try
        {
            ClipboardWriter.CopyText(hex);
            clipboardOk = true;
        }
        catch (Exception ex)
        {
            AppLog.Error("复制颜色文本失败", ex);
            clipboardOk = false;
        }

        _pickFeedbackText = clipboardOk ? Loc.F($"已复制 {hex}") : Loc.T("复制颜色失败");
        _pickFeedbackUntilUtc = DateTime.UtcNow.AddMilliseconds(1500);
        EnsureFeedbackTimer();

        AppLog.Info($"action=pick-color hex={hex} rgb=({color.R},{color.G},{color.B}) global=({pixel.X},{pixel.Y}) monitor={Monitor.DeviceName} monitorScale={RenderScale:0.###} clipboardOk={clipboardOk}");
        _view.InvalidateVisual();
    }

    private void EnsureFeedbackTimer()
    {
        if (_feedbackTimer is null)
        {
            _feedbackTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(120),
            };
            _feedbackTimer.Tick += (_, _) =>
            {
                if (DateTime.UtcNow >= _pickFeedbackUntilUtc)
                {
                    _feedbackTimer?.Stop();
                    _pickFeedbackText = null;
                    _view.InvalidateVisual();
                }
            };
        }

        if (!_feedbackTimer.IsEnabled)
        {
            _feedbackTimer.Start();
        }
    }

    // ------------------------------------------------------------------ 鼠标事件

    public void HandleMouseMove(MouseEventArgs e)
    {
        if (_closing || _session.IsClosing)
        {
            return;
        }

        Point position = e.GetPosition(_view);
        PixelPoint pInclusive = DipToGlobal(position, inclusive: true);
        PixelPoint p = MonitorLayout.ClampPointExclusive(Monitor, pInclusive);
        UpdateCursorSample(position, p);

        if (_session.SelectionOwner is not null && !ReferenceEquals(_session.SelectionOwner, this))
        {
            _view.Cursor = Cursors.Arrow;
            _view.InvalidateVisual(); // 非选区归属屏也显示跟随光标的放大镜
            return;
        }

        if (_polygon.IsEditing)
        {
            _polygonHover = PolygonGeometry.ClampPoint(pInclusive, Monitor.Bounds);
            _hasPolygonHover = true;
            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            return;
        }

        if (_isDraggingPolygonVertex)
        {
            PixelPoint clamped = PolygonGeometry.ClampPoint(pInclusive, Monitor.Bounds);
            if (_polygon.MoveVertex(_polygonDragIndex, clamped, Monitor.Bounds))
            {
                _selection = _polygon.Bounds;
                RepositionToolbar();
            }

            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            return;
        }

        if (_isDraggingSelection)
        {
            PixelRect moved = SelectionInteraction.Move(
                _selectionDragOriginal,
                pInclusive.X - _selectionDragAnchor.X,
                pInclusive.Y - _selectionDragAnchor.Y,
                Monitor.Bounds);
            if (moved != _selection)
            {
                _selection = moved;
                RepositionToolbar();
            }

            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            return;
        }

        if (_isMovingAnnotation)
        {
            if (_moveAnnotationOriginal is not null)
            {
                Annotation preview = AnnotationEditing.Translate(
                    _moveAnnotationOriginal,
                    pInclusive.X - _moveAnnotationAnchor.X,
                    pInclusive.Y - _moveAnnotationAnchor.Y);
                if (!Equals(preview, _annotationMovePreview))
                {
                    _annotationMovePreview = preview;
                }
            }

            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            return;
        }

        if (_isSelecting)
        {
            _dragCurrent = ApplyDragSnap(pInclusive);
            _view.InvalidateVisual();
            return;
        }

        if (_isResizing)
        {
            PixelRect proposed = SelectionInteraction.Resize(_resizeOriginal, _resizeHandle, pInclusive, Monitor.Bounds);
            _selection = ApplyResizeSnap(proposed);
            RepositionToolbar();
            _view.InvalidateVisual();
            UpdateCursor(pInclusive);
            return;
        }

        if (_isDrawing)
        {
            UpdateDraft(p);
            _view.InvalidateVisual();
            return;
        }

        if (!_hasSelection)
        {
            _session.ActivateHover(this);
            UpdateHoverFromCursor();
            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            return;
        }

        UpdateCursor(pInclusive);
        _view.InvalidateVisual();
    }

    public void HandleMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (_closing || _session.IsClosing)
        {
            return;
        }

        Point position = e.GetPosition(_view);
        PixelPoint pInclusive = DipToGlobal(position, inclusive: true);
        PixelPoint p = MonitorLayout.ClampPointExclusive(Monitor, pInclusive);
        UpdateCursorSample(position, p);

        if (_session.SelectionOwner is not null && !ReferenceEquals(_session.SelectionOwner, this))
        {
            // 其他显示器已有选区：切到本窗口时先提交对方未完成的文字，不改变已有选区。
            _session.CommitPendingTextEdit();
            e.Handled = true;
            return;
        }

        if (_polygon.IsEditing)
        {
            if (e.ClickCount >= 2)
            {
                if (_polygon.CanClose)
                {
                    CompletePolygon("double-click");
                }
                else
                {
                    AppLog.Info($"polygon close ignored vertices={_polygon.VertexCount}");
                    RefreshHint();
                }

                e.Handled = true;
                return;
            }

            PixelPoint vertex = PolygonGeometry.ClampPoint(pInclusive, Monitor.Bounds);
            if (_polygon.AddVertex(vertex, Monitor.Bounds))
            {
                _polygonHover = vertex;
                _hasPolygonHover = true;
                AppLog.Info($"polygon vertex added count={_polygon.VertexCount} point=({vertex.X},{vertex.Y})");
                RefreshHint();
            }

            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            e.Handled = true;
            return;
        }

        if (!_hasSelection)
        {
            // 用当前光标位置重新确认悬停窗口，避免极快“移动+点击”时用到过期的 _hoverRect。
            UpdateHoverFromCursor();
            _dragStartWindowHandle = _hoverWindowHandle;
            _isSelecting = true;
            _dragAnchor = pInclusive;
            _dragCurrent = pInclusive;
            _snapTargets = null; // 每次拖拽前重新枚举当前可见窗口边框作为吸附候选
            _activeSnapX = null;
            _activeSnapY = null;
            _dragStartHover = _hoverRect ?? Monitor.Bounds;
            _dragStartHover = _dragStartHover.Intersect(Monitor.Bounds);
            if (_dragStartHover.IsEmpty)
            {
                _dragStartHover = Monitor.Bounds;
            }

            _view.CaptureMouse();
            FocusView();
            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            e.Handled = true;
            return;
        }

        if (_isEditingText)
        {
            // 点击输入框以外区域：先提交当前文字，再处理本次点击。
            CommitTextEdit();
        }

        // 多边形闭合选区：优先命中顶点手柄（拖动调整顶点，外接矩形/输出随之更新）。
        if (_polygon.IsClosed && !_isResizing && !_isDrawing)
        {
            int vertexIndex = _polygon.HitTestVertex(pInclusive, HandleTolerancePx);
            if (vertexIndex >= 0)
            {
                _isDraggingPolygonVertex = true;
                _polygonDragIndex = vertexIndex;
                _dragAnchor = pInclusive;
                _view.CaptureMouse();
                UpdateCursor(pInclusive);
                e.Handled = true;
                return;
            }
        }

        // 矩形选区已确定：优先命中缩放手柄，其次处理文字工具 / 双击完成 / 绘制标注。
        if (!_polygon.IsClosed && !_isResizing && !_isDrawing)
        {
            SelectionHandle handle = SelectionInteraction.HitTestHandle(_selection, pInclusive, HandleTolerancePx);
            if (handle != SelectionHandle.None)
            {
                _isResizing = true;
                _resizeHandle = handle;
                _resizeOriginal = _selection;
                _snapTargets = null;
                _activeSnapX = null;
                _activeSnapY = null;
                _view.CaptureMouse();
                UpdateCursor(pInclusive);
                e.Handled = true;
                return;
            }
        }

        bool insideSelection = IsPointInSelection(p);

        // v0.14 选择工具：点标注选中/拖动，点空白取消选中并拖动整体选区（多边形不支持整体拖动）。
        if (_activeTool == ToolKind.Select)
        {
            if (!insideSelection)
            {
                ClearAnnotationSelection("outside-click");
                e.Handled = true;
                return;
            }

            int hitIndex = AnnotationEditing.HitTest(_history.Snapshot(), p, RenderScale);
            if (hitIndex >= 0)
            {
                if (hitIndex != _selectedAnnotationIndex)
                {
                    SelectAnnotation(hitIndex);
                }

                Annotation hit = _history[hitIndex];
                if (e.ClickCount >= 2)
                {
                    if (hit is TextAnnotation textAnnotation)
                    {
                        _isMovingAnnotation = false;
                        _moveAnnotationOriginal = null;
                        _annotationMovePreview = null;
                        _moveAnnotationIndex = -1;
                        AppLog.Info($"annotation-edit-text begin index={hitIndex} source=double-click text=\"{textAnnotation.Text}\"");
                        BeginTextEdit(textAnnotation.Position, textAnnotation, hitIndex);
                    }

                    e.Handled = true;
                    return;
                }

                _isMovingAnnotation = true;
                _moveAnnotationIndex = hitIndex;
                _moveAnnotationOriginal = hit;
                _moveAnnotationAnchor = pInclusive;
                _annotationMovePreview = null;
                _view.CaptureMouse();
                UpdateCursor(pInclusive);
                e.Handled = true;
                return;
            }

            ClearAnnotationSelection("blank-click");
            if (!_polygon.IsClosed)
            {
                _isDraggingSelection = true;
                _selectionDragOriginal = _selection;
                _selectionDragAnchor = pInclusive;
                _view.CaptureMouse();
                UpdateCursor(pInclusive);
                AppLog.Info("selection-move begin source=select-blank");
                e.Handled = true;
                return;
            }

            e.Handled = true;
            return;
        }

        if (!insideSelection)
        {
            e.Handled = true;
            return;
        }

        // v0.14 可选：任意工具下按住空格在选区内拖动 → 整体移动选区（仅矩形；多边形不支持）。
        if (Keyboard.IsKeyDown(Key.Space) && !_polygon.IsClosed)
        {
            ClearAnnotationSelection("space-drag");
            _isDraggingSelection = true;
            _selectionDragOriginal = _selection;
            _selectionDragAnchor = pInclusive;
            _view.CaptureMouse();
            UpdateCursor(pInclusive);
            AppLog.Info("selection-move begin source=space-drag");
            e.Handled = true;
            return;
        }

        if (_activeTool == ToolKind.Text)
        {
            if (!_isEditingText)
            {
                BeginTextEdit(p);
            }

            e.Handled = true;
            return;
        }

        // 选区内双击 = 复制并退出（文字工具除外，避免与点击输入文字冲突）；GIF 选区模式下为确认开始录制。
        if (e.ClickCount == 2)
        {
            if (_session.IsGifSelectionMode)
            {
                _session.CommitGifRegion(this);
            }
            else
            {
                _session.CommitCopy(this);
            }

            e.Handled = true;
            return;
        }

        if (_activeTool == ToolKind.Counter)
        {
            PlaceCounter(p);
            e.Handled = true;
            return;
        }

        BeginAnnotation(p);
        e.Handled = true;
    }

    public void HandleMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (_closing || _session.IsClosing)
        {
            return;
        }

        Point position = e.GetPosition(_view);
        PixelPoint pInclusive = DipToGlobal(position, inclusive: true);
        PixelPoint p = MonitorLayout.ClampPointExclusive(Monitor, pInclusive);

        if (_isDraggingSelection)
        {
            _isDraggingSelection = false;
            if (_view.IsMouseCaptured)
            {
                _view.ReleaseMouseCapture();
            }

            PixelRect final = SelectionInteraction.Move(
                _selectionDragOriginal,
                pInclusive.X - _selectionDragAnchor.X,
                pInclusive.Y - _selectionDragAnchor.Y,
                Monitor.Bounds);
            if (final != _selection)
            {
                _selection = final;
            }

            if (final != _selectionDragOriginal)
            {
                PixelRect localDragged = MonitorLayout.ToLocal(Monitor, _selection);
                PixelRect rawDragged = _selectionDragOriginal.Translate(pInclusive.X - _selectionDragAnchor.X, pInclusive.Y - _selectionDragAnchor.Y);
                AppLog.Info($"selection-moved source=drag local=({localDragged.X},{localDragged.Y},{_selection.Width},{_selection.Height}) clamped={final != rawDragged}");
            }

            RepositionToolbar();
            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            e.Handled = true;
            return;
        }

        if (_isMovingAnnotation)
        {
            _isMovingAnnotation = false;
            if (_view.IsMouseCaptured)
            {
                _view.ReleaseMouseCapture();
            }

            Annotation? original = _moveAnnotationOriginal;
            Annotation? preview = _annotationMovePreview;
            int index = _moveAnnotationIndex;
            _moveAnnotationOriginal = null;
            _annotationMovePreview = null;
            _moveAnnotationIndex = -1;
            if (original is not null && preview is not null && index >= 0 && index < _history.AppliedCount && !Equals(original, preview))
            {
                Annotation moved = AnnotationEditing.Translate(
                    original,
                    pInclusive.X - _moveAnnotationAnchor.X,
                    pInclusive.Y - _moveAnnotationAnchor.Y);
                if (_history.Replace(index, moved))
                {
                    AppLog.Info($"annotation-move source=drag index={index} tool={moved.Tool} dx={pInclusive.X - _moveAnnotationAnchor.X} dy={pInclusive.Y - _moveAnnotationAnchor.Y} applied={_history.AppliedCount} undo={_history.UndoCount}");
                }
            }

            UpdateToolbarState();
            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            e.Handled = true;
            return;
        }

        if (_isDraggingPolygonVertex)
        {
            _isDraggingPolygonVertex = false;
            if (_view.IsMouseCaptured)
            {
                _view.ReleaseMouseCapture();
            }

            PixelPoint clamped = PolygonGeometry.ClampPoint(pInclusive, Monitor.Bounds);
            _polygon.MoveVertex(_polygonDragIndex, clamped, Monitor.Bounds);
            int movedIndex = _polygonDragIndex;
            _polygonDragIndex = -1;
            PixelPoint movedVertex = _polygon.Vertices[Math.Clamp(movedIndex, 0, _polygon.VertexCount - 1)];
            _selection = _polygon.Bounds;
            PixelRect localPolygon = MonitorLayout.ToLocal(Monitor, _selection);
            AppLog.Info($"polygon vertex moved index={movedIndex} vertex=({movedVertex.X},{movedVertex.Y}) bounds=({localPolygon.X},{localPolygon.Y},{localPolygon.Width},{localPolygon.Height})");
            RepositionToolbar();
            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            e.Handled = true;
            return;
        }

        if (_polygon.IsEditing)
        {
            e.Handled = true;
            return;
        }

        if (_isSelecting)
        {
            _isSelecting = false;
            if (_view.IsMouseCaptured)
            {
                _view.ReleaseMouseCapture();
            }

            PixelRect rect;
            SnapGuide? snapX = null;
            SnapGuide? snapY = null;
            if (SelectionInteraction.IsClick(_dragAnchor, pInclusive, ClickThresholdPx))
            {
                // 单击（未拖拽）：选中悬停高亮的窗口；桌面/Shell 回退为整屏；不参与吸附。
                rect = _dragStartHover;
            }
            else
            {
                _dragCurrent = ApplyDragSnap(pInclusive);
                snapX = _activeSnapX;
                snapY = _activeSnapY;
                rect = SelectionInteraction.NormalizeSelection(_dragAnchor, _dragCurrent, Monitor.Bounds);
            }

            rect = rect.Intersect(Monitor.Bounds);
            if (rect.IsEmpty)
            {
                rect = SelectionInteraction.NormalizeSelection(_dragAnchor, _dragCurrent, Monitor.Bounds);
            }

            _activeSnapX = null;
            _activeSnapY = null;

            if (rect.IsEmpty || rect.Width < 1 || rect.Height < 1)
            {
                _hoverRect = _dragStartHover;
                _view.InvalidateVisual();
                e.Handled = true;
                return;
            }

            if (snapX is not null || snapY is not null)
            {
                AppLog.Info($"snap applied gesture=drag {DescribeSnap(snapX, snapY)}");
            }

            // v0.18：单击选中悬停窗口时记录关联窗口（{window}/{app}）；拖拽选区时留空，保存时按选区中心探测。
            bool clickWindow = SelectionInteraction.IsClick(_dragAnchor, pInclusive, ClickThresholdPx);
            _selectionWindowHandle = clickWindow ? _dragStartWindowHandle : IntPtr.Zero;
            _hasSelection = true;
            _selection = rect;
            _hoverRect = null;
            _session.SetSelectionOwner(this);
            e.Handled = true;
            return;
        }

        if (_isResizing)
        {
            _isResizing = false;
            if (_view.IsMouseCaptured)
            {
                _view.ReleaseMouseCapture();
            }

            PixelRect finalProposed = SelectionInteraction.Resize(_resizeOriginal, _resizeHandle, pInclusive, Monitor.Bounds);
            _selection = ApplyResizeSnap(finalProposed);
            SnapGuide? snapX = _activeSnapX;
            SnapGuide? snapY = _activeSnapY;
            _activeSnapX = null;
            _activeSnapY = null;

            PixelRect localResized = MonitorLayout.ToLocal(Monitor, _selection);
            AppLog.Info($"selection-resized local=({localResized.X},{localResized.Y},{_selection.Width},{_selection.Height}) handle={_resizeHandle}");
            if (snapX is not null || snapY is not null)
            {
                AppLog.Info($"snap applied gesture=resize {DescribeSnap(snapX, snapY)}");
            }

            RepositionToolbar();
            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            e.Handled = true;
            return;
        }

        if (_isDrawing)
        {
            _isDrawing = false;
            if (_view.IsMouseCaptured)
            {
                _view.ReleaseMouseCapture();
            }

            FinalizeDraft(p);
            UpdateCursor(pInclusive);
            _view.InvalidateVisual();
            e.Handled = true;
        }
    }

    public void HandleMouseRightButtonDown(MouseButtonEventArgs e)
    {
        if (_closing || _session.IsClosing)
        {
            return;
        }

        if (_isEditingText)
        {
            // 文字输入中右键：结束本次文字输入但不退出截图。
            CommitTextEdit();
            e.Handled = true;
            return;
        }

        if (_polygon.IsEditing)
        {
            if (IsPointerBusy || _session.AnyPointerBusy())
            {
                return;
            }

            e.Handled = true;
            _session.CancelPolygonEditing(this);
            return;
        }

        if (IsPointerBusy || _session.AnyPointerBusy())
        {
            // 拖拽/调整过程中右键不取消。
            return;
        }

        e.Handled = true;
        _session.Cancel();
    }

    public void HandleLostMouseCapture()
    {
        if (_closing || _session.IsClosing)
        {
            return;
        }

        if ((_isSelecting || _isResizing || _isDrawing || _isDraggingPolygonVertex || _isDraggingSelection || _isMovingAnnotation) && !_view.IsMouseCaptured)
        {
            // 异常丢失鼠标捕获时复位，避免停在拖拽状态。
            _isSelecting = false;
            _isResizing = false;
            _isDrawing = false;
            _draft = null;
            _draftPoints = null;
            _isDraggingPolygonVertex = false;
            _polygonDragIndex = -1;
            _isDraggingSelection = false;
            _isMovingAnnotation = false;
            _moveAnnotationOriginal = null;
            _annotationMovePreview = null;
            _moveAnnotationIndex = -1;
            _activeSnapX = null;
            _activeSnapY = null;
            _cursorOverToolbar = false;
            UpdateHoverFromCursor();
            _view.InvalidateVisual();
        }
    }

    private void UpdateCursor(PixelPoint pInclusive)
    {
        Cursor cursor;
        if (_session.SelectionOwner is not null && !ReferenceEquals(_session.SelectionOwner, this))
        {
            cursor = Cursors.Arrow;
        }
        else if (_polygon.IsEditing)
        {
            cursor = Cursors.Cross;
        }
        else if (_isDraggingPolygonVertex || _isDraggingSelection || _isMovingAnnotation)
        {
            cursor = Cursors.SizeAll;
        }
        else if (_isResizing && _resizeHandle != SelectionHandle.None)
        {
            cursor = CursorForHandle(_resizeHandle);
        }
        else if (_hasSelection && !_isDrawing && !_isSelecting && !_isEditingText)
        {
            if (_polygon.IsClosed)
            {
                if (_polygon.HitTestVertex(pInclusive, HandleTolerancePx) >= 0)
                {
                    cursor = Cursors.SizeAll;
                }
                else if (PolygonGeometry.Contains(_polygon.Vertices, pInclusive))
                {
                    cursor = _activeTool == ToolKind.Select
                        ? (AnnotationEditing.HitTest(_history.Snapshot(), pInclusive, RenderScale) >= 0 ? Cursors.SizeAll : Cursors.Arrow)
                        : Cursors.Cross;
                }
                else
                {
                    cursor = Cursors.Arrow;
                }
            }
            else
            {
                SelectionHandle handle = SelectionInteraction.HitTestHandle(_selection, pInclusive, HandleTolerancePx);
                if (handle != SelectionHandle.None)
                {
                    cursor = CursorForHandle(handle);
                }
                else if (_selection.Contains(pInclusive))
                {
                    cursor = _activeTool == ToolKind.Select
                        ? Cursors.SizeAll
                        : Cursors.Cross;
                }
                else
                {
                    cursor = Cursors.Arrow;
                }
            }
        }
        else
        {
            cursor = Cursors.Cross;
        }

        if (!ReferenceEquals(_view.Cursor, cursor))
        {
            _view.Cursor = cursor;
        }
    }

    private static Cursor CursorForHandle(SelectionHandle handle) => handle switch
    {
        SelectionHandle.TopLeft or SelectionHandle.BottomRight => Cursors.SizeNWSE,
        SelectionHandle.TopRight or SelectionHandle.BottomLeft => Cursors.SizeNESW,
        SelectionHandle.Left or SelectionHandle.Right => Cursors.SizeWE,
        SelectionHandle.Top or SelectionHandle.Bottom => Cursors.SizeNS,
        _ => Cursors.Cross,
    };

    private void UpdateHoverFromCursor()
    {
        if (_hasSelection || _isSelecting || _session.SelectionOwner is not null)
        {
            return;
        }

        PixelPoint cursor = GetCursorGlobal();
        WindowTarget? target = WindowProbe.FindWindowAt(cursor, (uint)Environment.ProcessId);
        IntPtr hoverHandle = target?.Handle ?? IntPtr.Zero;
        PixelRect rect = target?.Bounds ?? Monitor.Bounds;
        rect = rect.Intersect(Monitor.Bounds);
        if (rect.IsEmpty || rect.Width < 1 || rect.Height < 1)
        {
            rect = Monitor.Bounds;
            hoverHandle = IntPtr.Zero;
        }

        if (_hoverRect != rect || _hoverWindowHandle != hoverHandle)
        {
            _hoverRect = rect;
            _hoverWindowHandle = hoverHandle;
            _view.InvalidateVisual();
        }
    }

    /// <summary>v0.18：本次选区的关联窗口标题与进程名（选窗/悬停目标或选区中心探测；取不到为空串）。</summary>
    public (string Title, string App) GetAssociatedWindowIdentity()
    {
        IntPtr handle = _selectionWindowHandle;
        if (handle == IntPtr.Zero && _hasSelection)
        {
            PixelRect selection = SelectionGlobal;
            var center = new PixelPoint(selection.X + (selection.Width / 2), selection.Y + (selection.Height / 2));
            WindowTarget? target = WindowProbe.FindWindowAt(center, (uint)Environment.ProcessId);
            if (target is WindowTarget hit)
            {
                handle = hit.Handle;
            }
        }

        return WindowProbe.GetWindowIdentity(handle);
    }

    // ------------------------------------------------------------------ 标注草稿

    private void BeginAnnotation(PixelPoint p)
    {
        _isDrawing = true;
        _drawStart = p;
        _draftPoints = null;

        switch (_activeTool)
        {
            case ToolKind.Rectangle:
                _draft = new RectangleAnnotation(p, p) { Color = _activeColor, Width = _activeWidth };
                break;
            case ToolKind.Ellipse:
                _draft = new EllipseAnnotation(p, p) { Color = _activeColor, Width = _activeWidth };
                break;
            case ToolKind.Arrow:
                _draft = new ArrowAnnotation(p, p) { Color = _activeColor, Width = _activeWidth };
                break;
            case ToolKind.Pen:
                _draftPoints = new List<PixelPoint> { p };
                _draft = new FreehandAnnotation(_draftPoints) { Color = _activeColor, Width = _activeWidth };
                break;
            case ToolKind.Mosaic:
                _draftPoints = new List<PixelPoint> { p };
                _draft = new MosaicAnnotation(_draftPoints, _options.MosaicBlockSize) { Color = _activeColor, Width = _activeWidth, Style = _options.MosaicStyle };
                break;
            case ToolKind.Line:
                _draft = new LineAnnotation(p, p) { Color = _activeColor, Width = _activeWidth };
                break;
            case ToolKind.Highlighter:
                _draftPoints = new List<PixelPoint> { p };
                _draft = new HighlighterAnnotation(_draftPoints) { Color = _activeColor, Width = _activeWidth };
                break;
            case ToolKind.RegionMosaic:
                _draft = new RegionMosaicAnnotation(p, p, _options.MosaicBlockSize) { Color = _activeColor, Width = _activeWidth, Style = _options.MosaicStyle };
                break;
            default:
                _isDrawing = false;
                _draft = null;
                return;
        }

        _view.CaptureMouse();
        UpdateCursor(p);
        _view.InvalidateVisual();
    }

    private void UpdateDraft(PixelPoint p)
    {
        switch (_draft)
        {
            case RectangleAnnotation rect:
                _draft = rect with { End = p };
                break;
            case EllipseAnnotation ellipse:
                _draft = ellipse with { End = p };
                break;
            case ArrowAnnotation arrow:
                _draft = arrow with { End = p };
                break;
            case FreehandAnnotation freehand when _draftPoints is not null:
                AppendDraftPoint(p);
                _draft = freehand with { Points = _draftPoints };
                break;
            case MosaicAnnotation mosaic when _draftPoints is not null:
                AppendDraftPoint(p);
                _draft = mosaic with { Points = _draftPoints };
                break;
            case LineAnnotation line:
                _draft = line with { End = p };
                break;
            case HighlighterAnnotation highlighter when _draftPoints is not null:
                AppendDraftPoint(p);
                _draft = highlighter with { Points = _draftPoints };
                break;
            case RegionMosaicAnnotation regionMosaic:
                _draft = regionMosaic with { End = p };
                break;
        }
    }

    private void AppendDraftPoint(PixelPoint p)
    {
        if (_draftPoints is null || _draftPoints.Count == 0)
        {
            return;
        }

        PixelPoint last = _draftPoints[^1];
        if (Math.Abs(last.X - p.X) + Math.Abs(last.Y - p.Y) >= 1)
        {
            _draftPoints.Add(p);
        }
    }

    private void FinalizeDraft(PixelPoint p)
    {
        Annotation? draft = _draft;
        List<PixelPoint>? points = _draftPoints;
        _draft = null;
        _draftPoints = null;

        if (draft is null)
        {
            return;
        }

        // 用抬起点做最后一次更新（鼠标移动很快时可能还没收到最后一个 Move 事件）。
        switch (draft)
        {
            case RectangleAnnotation rect:
                draft = rect with { End = p };
                break;
            case EllipseAnnotation ellipse:
                draft = ellipse with { End = p };
                break;
            case ArrowAnnotation arrow:
                draft = arrow with { End = p };
                break;
            case FreehandAnnotation freehand when points is not null:
                if (points.Count == 0 || points[^1] != p)
                {
                    points.Add(p);
                }

                draft = freehand with { Points = points };
                break;
            case MosaicAnnotation mosaic when points is not null:
                if (points.Count == 0 || points[^1] != p)
                {
                    points.Add(p);
                }

                draft = mosaic with { Points = points };
                break;
            case LineAnnotation line:
                draft = line with { End = p };
                break;
            case HighlighterAnnotation highlighter when points is not null:
                if (points.Count == 0 || points[^1] != p)
                {
                    points.Add(p);
                }

                draft = highlighter with { Points = points };
                break;
            case RegionMosaicAnnotation regionMosaic:
                draft = regionMosaic with { End = p };
                break;
        }

        if (!IsDraftValid(draft))
        {
            return;
        }

        _history.Add(draft);
        AppLog.Info($"annotation tool={draft.Tool} width={draft.Width} color={draft.Color.ToHex()} history={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount}");
        UpdateToolbarState();
    }

    private static bool IsDraftValid(Annotation draft)
    {
        switch (draft)
        {
            case RectangleAnnotation rect:
                PixelRect r = PixelRect.FromPoints(rect.Start, rect.End);
                return r.Width >= 2 && r.Height >= 2;
            case EllipseAnnotation ellipse:
                PixelRect e = PixelRect.FromPoints(ellipse.Start, ellipse.End);
                return e.Width >= 2 && e.Height >= 2;
            case ArrowAnnotation arrow:
                int dx = arrow.End.X - arrow.Start.X;
                int dy = arrow.End.Y - arrow.Start.Y;
                return dx * dx + dy * dy >= 9;
            case FreehandAnnotation freehand:
                return freehand.Points.Count >= 2;
            case MosaicAnnotation mosaic:
                return mosaic.Points.Count >= 2;
            case LineAnnotation line:
                int lx = line.End.X - line.Start.X;
                int ly = line.End.Y - line.Start.Y;
                return lx * lx + ly * ly >= 9;
            case HighlighterAnnotation highlighter:
                return highlighter.Points.Count >= 2;
            case RegionMosaicAnnotation regionMosaic:
                PixelRect m = PixelRect.FromPoints(regionMosaic.Start, regionMosaic.End);
                return m.Width >= 2 && m.Height >= 2;
            default:
                return false;
        }
    }

    /// <summary>
    /// 序号标注：点击即放置圆形数字序号。规则：每次截图会话从 1 开始；下一个序号 = 当前生效序号中的最大序号 + 1
    /// （撤销最高序号后再放序号会复用该序号；重做恢复原序号；多边形重新开始清空历史时重新从 1 开始）。
    /// </summary>
    private void PlaceCounter(PixelPoint center)
    {
        int number = CounterNumbering.Next(_history.Snapshot());
        var annotation = new CounterAnnotation(center, number)
        {
            Color = _activeColor,
            Width = _activeWidth,
        };
        _history.Add(annotation);
        AppLog.Info($"annotation tool=Counter number={number} center=({center.X},{center.Y}) color={_activeColor.ToHex()} history={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount}");
        UpdateToolbarState();
        _view.InvalidateVisual();
    }

    // ------------------------------------------------------------------ 文字输入

    private void BeginTextEdit(PixelPoint anchor, TextAnnotation? existing = null, int existingIndex = -1)
    {
        if (_isEditingText)
        {
            return;
        }

        _isEditingText = true;
        _editingTextIndex = existing is not null && existingIndex >= 0 ? existingIndex : -1;
        _textAnchor = existing?.Position ?? anchor;
        RestoreImeForTextInput();

        double fontSizeDip = TextStyles.NormalizeFontDip(existing?.FontSizeDip ?? TextStyles.GetFontDip(_options.TextSize));
        RgbColor editColorValue = existing?.Color ?? _activeColor;
        Color color = Color.FromRgb(editColorValue.R, editColorValue.G, editColorValue.B);
        if (existing?.Background == TextBackground.White)
        {
            color = Color.FromRgb(0x11, 0x18, 0x27);
        }
        else if (existing?.Background == TextBackground.Black)
        {
            color = Colors.White;
        }

        var colorBrush = new SolidColorBrush(color);
        colorBrush.Freeze();

        double inputWidth = Math.Clamp(_view.ActualWidth - 24, 160, 360);
        var textBox = new TextBox
        {
            Text = existing?.Text ?? string.Empty,
            Width = inputWidth,
            MinHeight = Math.Max(34, fontSizeDip * 1.6 + 8),
            MaxHeight = Math.Max(120, _view.ActualHeight - 40),
            FontSize = fontSizeDip,
            FontWeight = FontWeights.SemiBold,
            Foreground = colorBrush,
            CaretBrush = Brushes.White,
            SelectionBrush = FrozenBrush(0x66, 0x38, 0xBD, 0xF8),
            Background = FrozenBrush(0xCC, 0x20, 0x20, 0x20),
            BorderBrush = colorBrush,
            BorderThickness = new Thickness(1.5),
            MinWidth = 140,
            AcceptsReturn = true,
            AcceptsTab = false,
            TextWrapping = TextWrapping.Wrap,
            VerticalContentAlignment = VerticalAlignment.Top,
        };
        AppTheme.StyleDarkTextBox(textBox, multiline: true);
        textBox.Foreground = colorBrush;
        textBox.CaretBrush = Brushes.White;
        textBox.SelectionBrush = FrozenBrush(0x66, 0x38, 0xBD, 0xF8);
        textBox.Background = FrozenBrush(0xCC, 0x20, 0x20, 0x20);
        textBox.BorderBrush = colorBrush;
        textBox.BorderThickness = new Thickness(1.5);
        textBox.Padding = new Thickness(6, 4, 6, 4);
        textBox.FontSize = fontSizeDip;
        textBox.FontWeight = FontWeights.SemiBold;
        textBox.VerticalContentAlignment = VerticalAlignment.Top;
        textBox.AcceptsReturn = true;
        textBox.TextWrapping = TextWrapping.Wrap;
        AutomationProperties.SetName(textBox, Loc.T("文字标注输入"));
        InputMethod.SetIsInputMethodEnabled(textBox, true); // WPF TextBox 原生支持 TSF/IME 中文输入
        SpellCheck.SetIsEnabled(textBox, false);
        textBox.PreviewKeyDown += TextBox_PreviewKeyDown;

        Point anchorDip = GlobalToDip(_textAnchor);
        double left = Math.Clamp(anchorDip.X - 3, 0, Math.Max(0, _view.ActualWidth - Math.Min(130, inputWidth)));
        double top = Math.Clamp(anchorDip.Y - 3, 0, Math.Max(0, _view.ActualHeight - 44));
        Canvas.SetLeft(textBox, left);
        Canvas.SetTop(textBox, top);

        _textBox = textBox;
        _chrome.Children.Add(textBox);
        _view.InvalidateVisual();

        textBox.Focus();
        Keyboard.Focus(textBox);
        textBox.CaretIndex = textBox.Text.Length;
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (ReferenceEquals(_textBox, textBox) && _isEditingText)
            {
                textBox.Focus();
                Keyboard.Focus(textBox);
                textBox.CaretIndex = textBox.Text.Length;
            }
        }));
    }

    private void TextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!ReferenceEquals(sender, _textBox) || sender is not TextBox textBox)
        {
            return;
        }

        // 输入法组字期间 WPF 送来的是 Key.ImeProcessed；Enter/Esc 只在非组字状态生效。
        if (e.Key == Key.ImeProcessed)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                // v0.16：Shift+Enter 在光标处插入换行；普通 Enter 仍确认提交。
                int caret = textBox.CaretIndex;
                int selectionLength = textBox.SelectionLength;
                string current = textBox.Text ?? string.Empty;
                textBox.Text = current.Remove(caret, selectionLength).Insert(caret, "\n");
                textBox.CaretIndex = caret + 1;
            }
            else
            {
                CommitTextEdit();
            }
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            CancelTextEdit();
        }
    }

    private void CommitTextEdit()
    {
        if (!_isEditingText || _textBox is null)
        {
            return;
        }

        TextBox textBox = _textBox;
        _textBox = null;
        _isEditingText = false;
        int editingIndex = _editingTextIndex;
        _editingTextIndex = -1;
        _chrome.Children.Remove(textBox);
        textBox.PreviewKeyDown -= TextBox_PreviewKeyDown;
        SuppressIme();

        string text = TextStyles.NormalizeMultilineText(textBox.Text);
        if (editingIndex >= 0)
        {
            // v0.14：双击/Enter 重新编辑已有文字标注 → 更新（进统一撤销栈），空文本视为取消保留原文。
            // v0.16：多行文本一并更新，保留原字号/底色/颜色/位置。
            if (editingIndex < _history.AppliedCount && _history[editingIndex] is TextAnnotation existing)
            {
                if (text.Length > 0 && !string.Equals(text, existing.Text, StringComparison.Ordinal))
                {
                    TextAnnotation updated = AnnotationEditing.WithText(existing, text);
                    if (_history.Replace(editingIndex, updated))
                    {
                        AppLog.Info($"annotation-edit-text index={editingIndex} text=\"{text.Replace('\n', ' ')}\" lines={TextStyles.SplitLines(text).Count} font={updated.FontSizeDip:0.#} bg={TextStyles.ToSettingsValue(updated.Background)} applied={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount}");
                    }
                }
                else
                {
                    AppLog.Info($"annotation-edit-text index={editingIndex} ignored reason={(text.Length == 0 ? "empty" : "unchanged")}");
                }

                UpdateToolbarState();
            }
        }
        else if (text.Length > 0)
        {
            var annotation = new TextAnnotation(_textAnchor, text)
            {
                Color = _activeColor,
                Width = _activeWidth,
                FontSizeDip = TextStyles.GetFontDip(_options.TextSize),
                Background = _options.TextBackground,
            };
            _history.Add(annotation);
            AppLog.Info($"annotation tool=Text text=\"{text.Replace('\n', ' ')}\" lines={TextStyles.SplitLines(text).Count} font={annotation.FontSizeDip:0.#} bg={TextStyles.ToSettingsValue(annotation.Background)} history={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount}");
            UpdateToolbarState();
        }

        FocusView();
        _view.InvalidateVisual();
    }

    private void CancelTextEdit()
    {
        if (!_isEditingText || _textBox is null)
        {
            return;
        }

        TextBox textBox = _textBox;
        _textBox = null;
        _isEditingText = false;
        _editingTextIndex = -1;
        _chrome.Children.Remove(textBox);
        textBox.PreviewKeyDown -= TextBox_PreviewKeyDown;
        SuppressIme();

        FocusView();
        _view.InvalidateVisual();
    }

    // ------------------------------------------------------------------ 自绘：冻结图 + 遮罩 + 选区 + 标注

    public void RenderView(DrawingContext dc)
    {
        double width = _view.ActualWidth;
        double height = _view.ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        // 不透明底：即使冻结图绘制出现异常也不会露出桌面。
        dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, width, height));

        if (!_scaleReady)
        {
            RefreshScale();
        }

        double renderScale = RenderScale;
        PixelRect mon = Monitor.Bounds;

        // 1) 物理像素坐标系：global physical px → 覆盖窗口 DIP。
        var physicalToDip = new Matrix(
            1.0 / ScaleX, 0,
            0, 1.0 / ScaleY,
            -mon.X / ScaleX, -mon.Y / ScaleY);
        dc.PushTransform(new MatrixTransform(physicalToDip));

        dc.DrawImage(_frame.Original, new Rect(mon.X, mon.Y, mon.Width, mon.Height));

        bool selectingClick = false;
        if (_polygon.IsEditing || _polygon.IsClosed)
        {
            DrawPolygonPhysical(dc, mon, renderScale);
        }
        else
        {
            // 2) 计算当前高亮区域（选区 / 拖拽中的选区 / 悬停窗口）。
            PixelRect? highlight = null;

            if (_hasSelection)
            {
                highlight = _selection;
            }
            else if (_isSelecting)
            {
                selectingClick = SelectionInteraction.IsClick(_dragAnchor, _dragCurrent, ClickThresholdPx);
                highlight = selectingClick
                    ? _dragStartHover
                    : SelectionInteraction.NormalizeSelection(_dragAnchor, _dragCurrent, mon);
            }
            else if (_session.SelectionOwner is null && ReferenceEquals(_session.HoverMonitor, this))
            {
                PixelRect hover = _hoverRect ?? mon;
                hover = hover.Intersect(mon);
                highlight = hover.IsEmpty ? mon : hover;
            }

            // 3) 选区外（或未高亮区域）半透明黑遮罩。
            if (highlight is PixelRect active)
            {
                active = active.Intersect(mon);
                if (active.IsEmpty)
                {
                    dc.DrawRectangle(DimBrush, null, new Rect(mon.X, mon.Y, mon.Width, mon.Height));
                }
                else
                {
                    if (active.Left > mon.Left)
                    {
                        dc.DrawRectangle(DimBrush, null, new Rect(mon.Left, mon.Top, active.Left - mon.Left, mon.Height));
                    }

                    if (active.Right < mon.Right)
                    {
                        dc.DrawRectangle(DimBrush, null, new Rect(active.Right, mon.Top, mon.Right - active.Right, mon.Height));
                    }

                    if (active.Top > mon.Top)
                    {
                        dc.DrawRectangle(DimBrush, null, new Rect(active.Left, mon.Top, active.Width, active.Top - mon.Top));
                    }

                    if (active.Bottom < mon.Bottom)
                    {
                        dc.DrawRectangle(DimBrush, null, new Rect(active.Left, active.Bottom, active.Width, mon.Bottom - active.Bottom));
                    }
                }
            }
            else
            {
                dc.DrawRectangle(DimBrush, null, new Rect(mon.X, mon.Y, mon.Width, mon.Height));
            }

            // 4) 标注（已提交 + 草稿）：在选区内裁剪，与导出保持同一绘制代码。
            if (_hasSelection)
            {
                dc.PushClip(new RectangleGeometry(new Rect(_selection.X, _selection.Y, _selection.Width, _selection.Height)));
                DrawAppliedAnnotations(dc, renderScale, mon);

                if (_draft is not null)
                {
                    AnnotationRenderer.DrawOne(dc, _draft, renderScale, _frame.GetPixelated, mon, _frame.GetMosaic);
                }

                dc.Pop();
            }

            // 5) 边框与缩放手柄。
            if (highlight is PixelRect bordered)
            {
                bordered = bordered.Intersect(mon);
                if (!bordered.IsEmpty)
                {
                    DrawFrame(dc, bordered, SelectionBorderDip * renderScale, selectionStyle: _hasSelection || !selectingClick);
                }
            }

            if (_hasSelection && !_isDrawing && !_isEditingText)
            {
                DrawHandles(dc, _selection, renderScale);
            }

            // v0.14 选中标注高亮选框（虚线框 + 四角控制点，仅界面提示，不进入最终输出）。
            DrawAnnotationSelection(dc, renderScale);

            // 吸附参考线（仅拖拽/调整时显示，不进入最终输出）。
            DrawSnapGuides(dc, mon, renderScale);
        }

        dc.Pop(); // 结束物理坐标系变换

        // 6) DIP 坐标系：尺寸/位置提示标签。
        PixelRect? badgeRect = null;
        if (_hasSelection)
        {
            badgeRect = _selection;
        }
        else if (_isSelecting)
        {
            badgeRect = selectingClick ? _dragStartHover : SelectionInteraction.NormalizeSelection(_dragAnchor, _dragCurrent, mon);
        }
        else if (_session.SelectionOwner is null && ReferenceEquals(_session.HoverMonitor, this))
        {
            PixelRect hover = (_hoverRect ?? mon).Intersect(mon);
            badgeRect = hover.IsEmpty ? mon : hover;
        }

        if (badgeRect is PixelRect rect)
        {
            DrawBadge(dc, rect, selectionBadge: _hasSelection || _isSelecting);
        }

        // 7) DIP 坐标系：放大镜（含取色提示）；放大镜不可见时若有取色反馈则显示顶部 Toast。
        if (IsMagnifierVisible)
        {
            DrawMagnifier(dc, width, height);
        }
        else if (IsPickFeedbackActive)
        {
            DrawToast(dc, width, _pickFeedbackText!);
        }
    }

    private void DrawAppliedAnnotations(DrawingContext dc, double renderScale, PixelRect mon)
    {
        for (int i = 0; i < _history.AppliedCount; i++)
        {
            Annotation annotation = i == _moveAnnotationIndex && _annotationMovePreview is not null
                ? _annotationMovePreview
                : _history[i];
            AnnotationRenderer.DrawOne(dc, annotation, renderScale, _frame.GetPixelated, mon, _frame.GetMosaic);
        }
    }

    /// <summary>v0.14 选中标注的明显高亮选框：青色虚线框 + 阴影 + 四角白色方形控制点（界面提示，不进入输出）。</summary>
    private void DrawAnnotationSelection(DrawingContext dc, double renderScale)
    {
        if (_selectedAnnotationIndex < 0 || _selectedAnnotationIndex >= _history.AppliedCount || _isEditingText)
        {
            return;
        }

        Annotation annotation = _moveAnnotationIndex == _selectedAnnotationIndex && _annotationMovePreview is not null
            ? _annotationMovePreview
            : _history[_selectedAnnotationIndex];
        PixelRect bounds = AnnotationEditing.GetBounds(annotation, renderScale);
        if (bounds.IsEmpty)
        {
            return;
        }

        var rect = new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        double thickness = Math.Max(1.5, 1.8 * renderScale);
        var dash = new DashStyle(new[] { 4.0, 3.0 }, 0);
        dash.Freeze();
        var shadowPen = new Pen(BorderShadowBrush, Math.Max(3.0, thickness * 2.2))
        {
            DashStyle = dash,
        };
        shadowPen.Freeze();
        var highlightPen = new Pen(AccentBrush, thickness)
        {
            DashStyle = dash,
        };
        highlightPen.Freeze();
        dc.DrawRectangle(null, shadowPen, rect);
        dc.DrawRectangle(null, highlightPen, rect);

        double handleSize = 7.0 * renderScale;
        var handlePen = new Pen(AccentBrush, Math.Max(1.0, 1.4 * renderScale));
        handlePen.Freeze();
        foreach (Point corner in new[]
        {
            new Point(bounds.Left, bounds.Top),
            new Point(bounds.Right, bounds.Top),
            new Point(bounds.Right, bounds.Bottom),
            new Point(bounds.Left, bounds.Bottom),
        })
        {
            dc.DrawRoundedRectangle(
                Brushes.White,
                handlePen,
                new Rect(corner.X - handleSize / 2.0, corner.Y - handleSize / 2.0, handleSize, handleSize),
                1.5,
                1.5);
        }
    }

    private void DrawPolygonPhysical(DrawingContext dc, PixelRect mon, double renderScale)
    {
        dc.DrawRectangle(DimBrush, null, new Rect(mon.X, mon.Y, mon.Width, mon.Height));
        IReadOnlyList<PixelPoint> vertices = _polygon.Vertices;
        if (_polygon.IsClosed)
        {
            if (vertices.Count < 3)
            {
                return;
            }

            Geometry polygon = BuildPolygonGeometry(vertices, closed: true, filled: true);
            dc.PushClip(polygon);
            dc.DrawImage(_frame.Original, new Rect(mon.X, mon.Y, mon.Width, mon.Height));
            DrawAppliedAnnotations(dc, renderScale, mon);

            if (_draft is not null)
            {
                AnnotationRenderer.DrawOne(dc, _draft, renderScale, _frame.GetPixelated, mon, _frame.GetMosaic);
            }

            dc.Pop();

            DrawPolygonOutline(dc, polygon, renderScale);
            if (!_isDrawing && !_isEditingText)
            {
                DrawPolygonVertexHandles(dc, vertices, renderScale, activeIndex: _isDraggingPolygonVertex ? _polygonDragIndex : -1);
            }

            DrawAnnotationSelection(dc, renderScale);
            return;
        }

        // 逐点编辑：≥3 个预览顶点（含光标处的橡皮筋终点）时暂时提亮多边形内部。
        if (_hasPolygonHover && vertices.Count >= 2)
        {
            var preview = new List<PixelPoint>(vertices) { _polygonHover };
            if (PolygonGeometry.IsValidPolygon(preview))
            {
                Geometry previewGeometry = BuildPolygonGeometry(preview, closed: true, filled: true);
                dc.PushClip(previewGeometry);
                dc.DrawImage(_frame.Original, new Rect(mon.X, mon.Y, mon.Width, mon.Height));
                dc.Pop();
            }
        }

        var mainPen = new Pen(AccentBrush, Math.Max(1.0, 2.2 * renderScale))
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        mainPen.Freeze();
        var shadowPen = new Pen(BorderShadowBrush, Math.Max(2.0, 4.0 * renderScale))
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        shadowPen.Freeze();

        if (vertices.Count >= 2)
        {
            Geometry lines = BuildPolygonGeometry(vertices, closed: false, filled: false);
            dc.DrawGeometry(null, shadowPen, lines);
            dc.DrawGeometry(null, mainPen, lines);
        }

        if (_hasPolygonHover && vertices.Count >= 1)
        {
            var rubberPen = new Pen(AccentBrush, Math.Max(1.0, 1.8 * renderScale))
            {
                DashStyle = new DashStyle(new[] { 4.0, 3.0 }, 0),
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
            };
            rubberPen.Freeze();
            Point last = ToPoint(vertices[^1]);
            Point cursor = ToPoint(_polygonHover);
            dc.DrawLine(shadowPen, last, cursor);
            dc.DrawLine(rubberPen, last, cursor);
            if (vertices.Count == 0)
            {
                double r = 3.0 * renderScale;
                dc.DrawEllipse(Brushes.White, new Pen(AccentBrush, Math.Max(1.0, 1.5 * renderScale)), cursor, r, r);
            }
        }

        foreach (PixelPoint vertex in vertices)
        {
            double radius = 4.5 * renderScale;
            Point center = ToPoint(vertex);
            dc.DrawEllipse(Brushes.White, new Pen(AccentBrush, Math.Max(1.0, 1.8 * renderScale)), center, radius, radius);
        }
    }

    private static Geometry BuildPolygonGeometry(IReadOnlyList<PixelPoint> vertices, bool closed, bool filled)
    {
        var geometry = new StreamGeometry();
        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(ToPoint(vertices[0]), isFilled: filled, isClosed: closed);
            for (int i = 1; i < vertices.Count; i++)
            {
                ctx.LineTo(ToPoint(vertices[i]), isStroked: true, isSmoothJoin: false);
            }
        }

        geometry.Freeze();
        return geometry;
    }

    private static void DrawPolygonOutline(DrawingContext dc, Geometry polygon, double renderScale)
    {
        var shadowPen = new Pen(BorderShadowBrush, Math.Max(2.0, 4.5 * renderScale))
        {
            LineJoin = PenLineJoin.Round,
        };
        shadowPen.Freeze();
        var mainPen = new Pen(AccentBrush, Math.Max(1.0, 2.2 * renderScale))
        {
            LineJoin = PenLineJoin.Round,
        };
        mainPen.Freeze();
        dc.DrawGeometry(null, shadowPen, polygon);
        dc.DrawGeometry(null, mainPen, polygon);

        var innerPen = new Pen(FrozenBrush(0xB0, 0xFF, 0xFF, 0xFF), Math.Max(1.0, 1.0 * renderScale))
        {
            LineJoin = PenLineJoin.Round,
        };
        innerPen.Freeze();
        dc.DrawGeometry(null, innerPen, polygon);
    }

    private static void DrawPolygonVertexHandles(DrawingContext dc, IReadOnlyList<PixelPoint> vertices, double renderScale, int activeIndex)
    {
        for (int i = 0; i < vertices.Count; i++)
        {
            double radius = (i == activeIndex ? 6.0 : 5.0) * renderScale;
            Point center = ToPoint(vertices[i]);
            Brush fill = i == activeIndex ? AccentBrush : Brushes.White;
            var pen = new Pen(AccentBrush, Math.Max(1.0, 1.8 * renderScale));
            pen.Freeze();
            dc.DrawEllipse(fill, pen, center, radius, radius);
        }
    }

    private static Point ToPoint(PixelPoint p) => new(p.X, p.Y);

    private static void DrawFrame(DrawingContext dc, PixelRect rect, double borderPx, bool selectionStyle)
    {
        var r = new Rect(rect.X, rect.Y, rect.Width, rect.Height);
        var shadowPen = new Pen(BorderShadowBrush, Math.Max(1.0, borderPx * 2.0));
        shadowPen.Freeze();
        var mainPen = new Pen(AccentBrush, Math.Max(1.0, borderPx));
        mainPen.Freeze();

        dc.DrawRectangle(null, shadowPen, r);
        dc.DrawRectangle(null, mainPen, r);

        if (selectionStyle)
        {
            // 内侧 1px 浅色描边，在深色/浅色背景上都更清晰。
            var innerPen = new Pen(FrozenBrush(0xB0, 0xFF, 0xFF, 0xFF), 1.0);
            innerPen.Freeze();
            var inner = new Rect(rect.X + borderPx, rect.Y + borderPx, Math.Max(0, rect.Width - borderPx * 2), Math.Max(0, rect.Height - borderPx * 2));
            if (inner.Width > 0 && inner.Height > 0)
            {
                dc.DrawRectangle(null, innerPen, inner);
            }
        }
    }

    private static void DrawHandles(DrawingContext dc, PixelRect selection, double renderScale)
    {
        double half = HandleSizeDip * renderScale / 2.0;
        double radius = Math.Min(half, 2.5 * renderScale);
        var handlePen = new Pen(AccentBrush, Math.Max(1.0, 1.5 * renderScale));
        handlePen.Freeze();

        foreach ((SelectionHandle _, double fx, double fy) in HandleAnchors)
        {
            double cx = selection.Left + selection.Width * fx;
            double cy = selection.Top + selection.Height * fy;
            var handleRect = new Rect(cx - half, cy - half, half * 2, half * 2);
            dc.DrawRoundedRectangle(Brushes.White, handlePen, handleRect, radius, radius);
        }
    }

    private double GetPixelsPerDip()
    {
        try
        {
            return VisualTreeHelper.GetDpi(_view).PixelsPerDip;
        }
        catch
        {
            return 1.0;
        }
    }

    private void DrawSnapGuides(DrawingContext dc, PixelRect mon, double renderScale)
    {
        if (_activeSnapX is SnapGuide gx)
        {
            DrawGuideLine(dc, mon, vertical: true, gx.Coordinate, gx.Kind, renderScale);
        }

        if (_activeSnapY is SnapGuide gy)
        {
            DrawGuideLine(dc, mon, vertical: false, gy.Coordinate, gy.Kind, renderScale);
        }
    }

    private static void DrawGuideLine(DrawingContext dc, PixelRect mon, bool vertical, int coordinate, SnapTargetKind kind, double scale)
    {
        Brush brush = kind == SnapTargetKind.MonitorEdge ? GuideMonitorBrush : GuideWindowBrush;
        var shadowPen = new Pen(BorderShadowBrush, Math.Max(3.0, 4.0 * scale));
        shadowPen.Freeze();
        var pen = new Pen(brush, Math.Max(1.5, 2.0 * scale));
        pen.Freeze();

        Point p1 = vertical ? new Point(coordinate, mon.Top) : new Point(mon.Left, coordinate);
        Point p2 = vertical ? new Point(coordinate, mon.Bottom) : new Point(mon.Right, coordinate);
        dc.DrawLine(shadowPen, p1, p2);
        dc.DrawLine(pen, p1, p2);
    }

    /// <summary>
    /// 放大镜：在 DIP 坐标系绘制 15×15 物理像素邻域（每格 11 DIP）、像素网格、中心像素高亮框、
    /// 全局物理坐标与 #RRGGBB / RGB 文本，以及取色反馈或“按 C 复制颜色”提示。
    /// 像素数据来自冻结帧缓冲区（FrozenFrame.GetNeighborhood），不重新截屏。
    /// </summary>
    private void DrawMagnifier(DrawingContext dc, double viewWidth, double viewHeight)
    {
        if (!_hasCursorSample)
        {
            return;
        }

        MagnifierPlacement placement = MagnifierLayout.Compute(_lastCursorDip.X, _lastCursorDip.Y, viewWidth, viewHeight);
        const int size = MagnifierMetrics.SampleSize;
        const int radius = MagnifierMetrics.SampleRadius;
        RgbColor[] neighborhood = _frame.GetNeighborhood(_lastCursorGlobal, radius);
        RgbColor center = neighborhood[radius * size + radius];
        double pixelsPerDip = GetPixelsPerDip();

        var panelRect = new Rect(placement.LeftDip, placement.TopDip, MagnifierMetrics.PanelWidthDip, MagnifierMetrics.PanelHeightDip);
        var panelPen = new Pen(FrozenBrush(0xFF, 0x3A, 0x3A, 0x3A), 1.0);
        panelPen.Freeze();
        dc.DrawRoundedRectangle(MagnifierBackgroundBrush, panelPen, panelRect, 10, 10);

        double gridLeft = placement.GridLeftDip;
        double gridTop = placement.GridTopDip;
        double cell = MagnifierMetrics.CellDip;
        double gridSize = MagnifierMetrics.GridSizeDip;

        dc.PushClip(new RectangleGeometry(new Rect(gridLeft, gridTop, gridSize, gridSize)));
        for (int row = 0; row < size; row++)
        {
            for (int col = 0; col < size; col++)
            {
                RgbColor color = neighborhood[row * size + col];
                // 每格多画 0.3 DIP 防止相邻格之间露出细缝；交界处随后由网格线覆盖。
                dc.DrawRectangle(
                    GetMagnifierBrush(color),
                    null,
                    new Rect(gridLeft + col * cell, gridTop + row * cell, cell + 0.3, cell + 0.3));
            }
        }

        var gridPen = new Pen(FrozenBrush(0x66, 0x00, 0x00, 0x00), MagnifierMetrics.GridLineDip);
        gridPen.Freeze();
        var gridLightPen = new Pen(FrozenBrush(0x3A, 0xFF, 0xFF, 0xFF), 0.5);
        gridLightPen.Freeze();
        for (int i = 1; i < size; i++)
        {
            double offset = i * cell;
            dc.DrawLine(gridPen, new Point(gridLeft + offset, gridTop), new Point(gridLeft + offset, gridTop + gridSize));
            dc.DrawLine(gridPen, new Point(gridLeft, gridTop + offset), new Point(gridLeft + gridSize, gridTop + offset));
            dc.DrawLine(gridLightPen, new Point(gridLeft + offset + 0.5, gridTop), new Point(gridLeft + offset + 0.5, gridTop + gridSize));
            dc.DrawLine(gridLightPen, new Point(gridLeft, gridTop + offset + 0.5), new Point(gridLeft + gridSize, gridTop + offset + 0.5));
        }

        dc.Pop();

        var gridBorderPen = new Pen(FrozenBrush(0x99, 0xFF, 0xFF, 0xFF), 1.0);
        gridBorderPen.Freeze();
        dc.DrawRectangle(null, gridBorderPen, new Rect(gridLeft, gridTop, gridSize, gridSize));

        // 中心高亮框：光标所在物理像素对应的格子。
        var centerRect = new Rect(gridLeft + radius * cell, gridTop + radius * cell, cell, cell);
        var centerOuterPen = new Pen(FrozenBrush(0xE6, 0x00, 0x00, 0x00), 3.5);
        centerOuterPen.Freeze();
        var centerInnerPen = new Pen(FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF), 1.8);
        centerInnerPen.Freeze();
        dc.DrawRectangle(null, centerOuterPen, centerRect);
        dc.DrawRectangle(null, centerInnerPen, centerRect);

        double infoLeft = placement.LeftDip + MagnifierMetrics.PanelPaddingDip;
        double infoTop = gridTop + gridSize + MagnifierMetrics.GridInfoGapDip;
        double lineHeight = MagnifierMetrics.InfoLineHeightDip;

        var coordinates = new FormattedText(
            $"X {_lastCursorGlobal.X}  Y {_lastCursorGlobal.Y}",
            UiCulture,
            FlowDirection.LeftToRight,
            BadgeTypeface,
            MagnifierMetrics.InfoFontSizeDip,
            BadgeTextBrush,
            pixelsPerDip);
        dc.DrawText(coordinates, new Point(infoLeft, infoTop));

        var colorLine = new FormattedText(
            $"{center.ToHex()}  {center.ToRgbString()}",
            UiCulture,
            FlowDirection.LeftToRight,
            BadgeTypeface,
            MagnifierMetrics.InfoFontSizeDip,
            BadgeTextBrush,
            pixelsPerDip);
        dc.DrawText(colorLine, new Point(infoLeft, infoTop + lineHeight));

        bool feedbackActive = IsPickFeedbackActive;
        string thirdText = feedbackActive ? _pickFeedbackText! : Loc.T("按 C 复制颜色");
        Brush thirdBrush = feedbackActive
            ? (_pickFeedbackText!.StartsWith(Loc.T("已复制"), StringComparison.Ordinal) ? MagnifierFeedbackBrush : MagnifierErrorBrush)
            : MagnifierHintBrush;
        var thirdLine = new FormattedText(
            thirdText,
            UiCulture,
            FlowDirection.LeftToRight,
            BadgeTypeface,
            11.0,
            thirdBrush,
            pixelsPerDip);
        dc.DrawText(thirdLine, new Point(infoLeft, infoTop + lineHeight * 2));
    }

    private void DrawToast(DrawingContext dc, double viewWidth, string text)
    {
        bool success = text.StartsWith(Loc.T("已复制"), StringComparison.Ordinal);
        double pixelsPerDip = GetPixelsPerDip();
        var formatted = new FormattedText(
            text,
            UiCulture,
            FlowDirection.LeftToRight,
            BadgeTypeface,
            13.0,
            success ? MagnifierFeedbackBrush : MagnifierErrorBrush,
            pixelsPerDip);

        double width = formatted.Width + 28;
        double height = formatted.Height + 14;
        double x = Math.Max(8, (viewWidth - width) / 2);
        const double y = 24;
        var borderPen = new Pen(success ? MagnifierFeedbackBrush : MagnifierErrorBrush, 1.0);
        borderPen.Freeze();
        dc.DrawRoundedRectangle(MagnifierBackgroundBrush, borderPen, new Rect(x, y, width, height), 8, 8);
        dc.DrawText(formatted, new Point(x + 14, y + 7));
    }

    private static SolidColorBrush GetMagnifierBrush(RgbColor color) =>
        MagnifierBrushCache.GetOrAdd(color, static c =>
        {
            var brush = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
            brush.Freeze();
            return brush;
        });

    private void DrawBadge(DrawingContext dc, PixelRect globalRect, bool selectionBadge)
    {
        PixelRect local = MonitorLayout.ToLocal(Monitor, globalRect);
        bool snapActive = (_isSelecting || _isResizing) && (_activeSnapX is not null || _activeSnapY is not null);
        string text = $"{globalRect.Width} × {globalRect.Height}   ({local.X}, {local.Y})" + (snapActive ? Loc.T("  · 吸附") : string.Empty) + (IsPolygonSelection ? Loc.T("  · 多边形") : string.Empty);

        double pixelsPerDip = GetPixelsPerDip();

        var formatted = new FormattedText(
            text,
            UiCulture,
            FlowDirection.LeftToRight,
            BadgeTypeface,
            12.5,
            BadgeTextBrush,
            pixelsPerDip);

        const double padX = 9;
        const double padY = 4;
        const double margin = 4;
        double boxW = formatted.Width + padX * 2;
        double boxH = formatted.Height + padY * 2;
        double maxX = Math.Max(margin, _view.ActualWidth - boxW - margin);
        double maxY = Math.Max(margin, _view.ActualHeight - boxH - margin);

        Point topLeft = GlobalToDip(new PixelPoint(globalRect.Left, globalRect.Top));
        Point bottomLeft = GlobalToDip(new PixelPoint(globalRect.Left, globalRect.Bottom));

        // 候选位置按优先级排列：选区标签默认在选区外侧上方；若与工具栏重叠，
        // 依次尝试选区内部左上、内部左下、外侧下方，避免尺寸标签被工具栏遮住。
        (double X, double Y)[] candidates = selectionBadge
            ? new[]
            {
                (topLeft.X, topLeft.Y - boxH - 6),
                (topLeft.X, topLeft.Y + 6),
                (topLeft.X, bottomLeft.Y - boxH - 6),
                (topLeft.X, bottomLeft.Y + 6),
            }
            : new[]
            {
                (topLeft.X, topLeft.Y - boxH - 6),
                (topLeft.X, bottomLeft.Y + 6),
                (topLeft.X, topLeft.Y + 6),
            };

        var obstacles = new List<Rect>(2);
        Rect? toolbarObstacle = null;
        bool hasToolbar = _toolbar.Visibility == Visibility.Visible &&
                          !double.IsNaN(_toolbar.Width) && !double.IsNaN(_toolbar.Height) &&
                          _toolbar.Width > 0 && _toolbar.Height > 0;
        if (hasToolbar)
        {
            Rect toolbarRect = new Rect(Canvas.GetLeft(_toolbar), Canvas.GetTop(_toolbar), _toolbar.Width, _toolbar.Height);
            toolbarRect.Inflate(2, 2);
            toolbarObstacle = toolbarRect;
            obstacles.Add(toolbarRect);
        }

        if (IsMagnifierVisible)
        {
            // 尺寸标签避让放大镜面板，避免悬停窗口左上角时标签被放大镜遮住。
            MagnifierPlacement magnifier = MagnifierLayout.Compute(_lastCursorDip.X, _lastCursorDip.Y, _view.ActualWidth, _view.ActualHeight);
            var magnifierRect = new Rect(magnifier.LeftDip, magnifier.TopDip, MagnifierMetrics.PanelWidthDip, MagnifierMetrics.PanelHeightDip);
            magnifierRect.Inflate(4, 4);
            obstacles.Add(magnifierRect);
        }

        double x = Math.Clamp(candidates[0].X, margin, maxX);
        double y = Math.Clamp(candidates[0].Y, margin, maxY);
        bool placed = obstacles.Count == 0;
        foreach ((double candidateX, double candidateY) in candidates)
        {
            double cx = Math.Clamp(candidateX, margin, maxX);
            double cy = Math.Clamp(candidateY, margin, maxY);
            var box = new Rect(cx, cy, boxW, boxH);
            if (obstacles.Any(obstacle => obstacle.IntersectsWith(box)))
            {
                continue;
            }

            x = cx;
            y = cy;
            placed = true;
            break;
        }

        if (!placed)
        {
            // 次优兜底：至少避开工具栏（放大镜绘制在标签之上，实在避不开时由放大镜覆盖标签边角）。
            foreach ((double candidateX, double candidateY) in candidates)
            {
                double cx = Math.Clamp(candidateX, margin, maxX);
                double cy = Math.Clamp(candidateY, margin, maxY);
                if (toolbarObstacle is Rect toolbar && new Rect(cx, cy, boxW, boxH).IntersectsWith(toolbar))
                {
                    continue;
                }

                x = cx;
                y = cy;
                placed = true;
                break;
            }
        }

        if (!placed)
        {
            // 极端小选区兜底：放在选区内部左上角。
            x = Math.Clamp(topLeft.X + 4, margin, maxX);
            y = Math.Clamp(topLeft.Y + 4, margin, maxY);
        }

        var borderPen = new Pen(FrozenBrush(0xFF, 0x3A, 0x3A, 0x3A), 1.0);
        borderPen.Freeze();
        dc.DrawRoundedRectangle(BadgeBackgroundBrush, borderPen, new Rect(x, y, boxW, boxH), 6, 6);
        dc.DrawText(formatted, new Point(x + padX, y + padY));
    }

    private static Brush FrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
