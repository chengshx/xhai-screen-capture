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
using XhaiScreenCapture.App.Windows;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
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
    private static readonly Brush AccentBrush = FrozenBrush(0xFF, 0x0A, 0x84, 0xFF);
    private static readonly Brush BorderShadowBrush = FrozenBrush(0x66, 0x00, 0x00, 0x00);
    private static readonly Brush BadgeBackgroundBrush = FrozenBrush(0xF2, 0x17, 0x19, 0x1F);
    private static readonly Brush BadgeTextBrush = FrozenBrush(0xFF, 0xF5, 0xF5, 0xF7);
    private static readonly Typeface BadgeTypeface = new(new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface InputTypeface = new(new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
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
    private readonly OverlayView _view;
    private readonly Canvas _chrome;
    private readonly ToolbarControl _toolbar;
    private readonly AnnotationHistory _history = new();

    private double _scaleX = 1.0;
    private double _scaleY = 1.0;
    private bool _scaleReady;

    private bool _closing;
    private bool _contentRenderedReported;

    private PixelRect? _hoverRect;
    private bool _isSelecting;
    private PixelPoint _dragAnchor;
    private PixelPoint _dragCurrent;
    private PixelRect _dragStartHover;

    private bool _hasSelection;
    private PixelRect _selection;

    private bool _isResizing;
    private SelectionHandle _resizeHandle;
    private PixelRect _resizeOriginal;

    private bool _isDrawing;
    private PixelPoint _drawStart;
    private Annotation? _draft;
    private List<PixelPoint>? _draftPoints;

    private ToolKind _activeTool = ToolKind.Rectangle;
    private RgbColor _activeColor = RgbColor.Red;
    private StrokeWidthTier _activeWidth = StrokeWidthTier.Medium;

    private bool _isEditingText;
    private PixelPoint _textAnchor;
    private TextBox? _textBox;

    public OverlayWindow(CaptureSession session, MonitorInfo monitor, FrozenFrame frame)
    {
        _session = session;
        Monitor = monitor;
        _frame = frame;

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

        _view = new OverlayView(this);
        _toolbar = new ToolbarControl { Visibility = Visibility.Collapsed };
        WireToolbar();

        _chrome = new Canvas { Background = null };
        _chrome.Children.Add(_toolbar);

        var root = new Grid { Background = Brushes.Black };
        root.Children.Add(_view);
        root.Children.Add(_chrome);
        Content = root;

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        DpiChanged += OnDpiChanged;
        PreviewKeyDown += OnPreviewKeyDown;
        ContentRendered += OnContentRendered;
        Closing += OnClosing;
        Closed += OnClosed;
    }

    public MonitorInfo Monitor { get; }

    public IntPtr Handle { get; private set; }

    public bool HasSelection => _hasSelection;

    public PixelRect SelectionGlobal => _selection;

    public bool IsEditingText => _isEditingText;

    public bool IsPointerBusy => _isSelecting || _isResizing || _isDrawing;

    private double ScaleX => _scaleX > 0 ? _scaleX : 1.0;

    private double ScaleY => _scaleY > 0 ? _scaleY : 1.0;

    /// <summary>标注线宽/字号/阴影使用的等比缩放（显示器 DpiX 与 DpiY 通常一致）。</summary>
    private double RenderScale => (ScaleX + ScaleY) / 2.0;

    // ------------------------------------------------------------------ 生命周期

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        Handle = new WindowInteropHelper(this).Handle;

        // 不出现在 Alt+Tab / 任务栏；不使用 WS_EX_LAYERED（AllowsTransparency=false）。
        long exStyle = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE).ToInt64();
        NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle | NativeMethods.WS_EX_TOOLWINDOW));

        EnforcePhysicalBounds();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RefreshScale();
        EnforcePhysicalBounds();
        if (_hasSelection)
        {
            RepositionToolbar();
        }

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
            RepositionToolbar();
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
        // 会话结束时所有状态随窗口一并释放；这里不需要额外操作。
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
        FocusView();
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
        _toolbar.Visibility = Visibility.Visible;
        UpdateToolbarState();
        RepositionToolbar();

        PixelRect local = MonitorLayout.ToLocal(Monitor, _selection);
        AppLog.Info($"selection local=({local.X},{local.Y},{_selection.Width},{_selection.Height}) global=({_selection.X},{_selection.Y}) monitor={Monitor.DeviceName} scale={RenderScale:0.###} physical");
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
            AppLog.Info($"action=undo applied={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount}");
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
            AppLog.Info($"action=redo applied={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount}");
            UpdateToolbarState();
            _view.InvalidateVisual();
        }
    }

    public void MoveSelectionBy(int dx, int dy)
    {
        if (!_hasSelection || IsPointerBusy || _isEditingText)
        {
            return;
        }

        PixelRect moved = SelectionInteraction.Move(_selection, dx, dy, Monitor.Bounds);
        if (moved == _selection)
        {
            return;
        }

        _selection = moved;
        PixelRect local = MonitorLayout.ToLocal(Monitor, _selection);
        AppLog.Info($"selection-moved local=({local.X},{local.Y},{_selection.Width},{_selection.Height})");
        RepositionToolbar();
        _view.InvalidateVisual();
    }

    public BitmapSource ComposeOutput()
    {
        CommitTextEditIfAny();
        return ExportComposer.Compose(
            _frame.Original,
            _frame.Bounds,
            _selection,
            _history.Snapshot(),
            RenderScale,
            _frame.GetPixelated);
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
            _activeTool = tool;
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

            CommitTextEditIfAny();
            _activeColor = color;
            UpdateToolbarState();
            FocusView();
        };

        _toolbar.WidthSelected += width =>
        {
            if (!_hasSelection)
            {
                return;
            }

            CommitTextEditIfAny();
            _activeWidth = width;
            UpdateToolbarState();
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
            _session.CommitCopy(this);
        };
    }

    private void UpdateToolbarState()
    {
        _toolbar.UpdateState(_activeTool, _activeColor, _activeWidth, _history.UndoCount > 0, _history.RedoCount > 0);
    }

    private void RepositionToolbar()
    {
        if (!_hasSelection || _toolbar.Visibility != Visibility.Visible)
        {
            return;
        }

        _toolbar.Width = double.NaN;
        _toolbar.Height = double.NaN;
        _toolbar.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Size desired = _toolbar.DesiredSize;
        if (desired.Width <= 0 || desired.Height <= 0 || double.IsNaN(desired.Width) || double.IsNaN(desired.Height))
        {
            return;
        }

        _toolbar.Width = desired.Width;
        _toolbar.Height = desired.Height;

        ToolbarPlacementResult placement = ToolbarPlacement.Compute(_selection, Monitor, desired.Width, desired.Height);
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

    // ------------------------------------------------------------------ 鼠标事件

    public void HandleMouseMove(MouseEventArgs e)
    {
        if (_closing || _session.IsClosing)
        {
            return;
        }

        if (ReferenceEquals(_session.SelectionOwner, this) == false && _session.SelectionOwner is not null)
        {
            _view.Cursor = Cursors.Arrow;
            return;
        }

        Point position = e.GetPosition(_view);
        PixelPoint pInclusive = DipToGlobal(position, inclusive: true);
        PixelPoint p = MonitorLayout.ClampPointExclusive(Monitor, pInclusive);

        if (_isSelecting)
        {
            _dragCurrent = pInclusive;
            _view.InvalidateVisual();
            return;
        }

        if (_isResizing)
        {
            _selection = SelectionInteraction.Resize(_resizeOriginal, _resizeHandle, pInclusive, Monitor.Bounds);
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
            return;
        }

        UpdateCursor(pInclusive);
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

        if (_session.SelectionOwner is not null && !ReferenceEquals(_session.SelectionOwner, this))
        {
            // 其他显示器已有选区：切到本窗口时先提交对方未完成的文字，不改变已有选区。
            _session.CommitPendingTextEdit();
            e.Handled = true;
            return;
        }

        if (!_hasSelection)
        {
            // 用当前光标位置重新确认悬停窗口，避免极快“移动+点击”时用到过期的 _hoverRect。
            UpdateHoverFromCursor();
            _isSelecting = true;
            _dragAnchor = pInclusive;
            _dragCurrent = pInclusive;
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

        // 选区已确定：优先命中缩放手柄，其次处理文字工具 / 双击完成 / 绘制标注。
        if (!_isResizing && !_isDrawing)
        {
            SelectionHandle handle = SelectionInteraction.HitTestHandle(_selection, pInclusive, HandleTolerancePx);
            if (handle != SelectionHandle.None)
            {
                _isResizing = true;
                _resizeHandle = handle;
                _resizeOriginal = _selection;
                _view.CaptureMouse();
                UpdateCursor(pInclusive);
                e.Handled = true;
                return;
            }
        }

        if (!_selection.Contains(p))
        {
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

        // 选区内双击 = 复制并退出（文字工具除外，避免与点击输入文字冲突）。
        if (e.ClickCount == 2)
        {
            _session.CommitCopy(this);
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

        if (_isSelecting)
        {
            _isSelecting = false;
            if (_view.IsMouseCaptured)
            {
                _view.ReleaseMouseCapture();
            }

            PixelRect rect;
            if (SelectionInteraction.IsClick(_dragAnchor, _dragCurrent, ClickThresholdPx))
            {
                // 单击（未拖拽）：选中悬停高亮的窗口；桌面/Shell 回退为整屏。
                rect = _dragStartHover;
            }
            else
            {
                rect = SelectionInteraction.NormalizeSelection(_dragAnchor, _dragCurrent, Monitor.Bounds);
            }

            rect = rect.Intersect(Monitor.Bounds);
            if (rect.IsEmpty)
            {
                rect = SelectionInteraction.NormalizeSelection(_dragAnchor, _dragCurrent, Monitor.Bounds);
            }

            if (rect.IsEmpty || rect.Width < 1 || rect.Height < 1)
            {
                _hoverRect = _dragStartHover;
                _view.InvalidateVisual();
                e.Handled = true;
                return;
            }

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

            PixelRect localResized = MonitorLayout.ToLocal(Monitor, _selection);
            AppLog.Info($"selection-resized local=({localResized.X},{localResized.Y},{_selection.Width},{_selection.Height}) handle={_resizeHandle}");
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

        if ((_isSelecting || _isResizing || _isDrawing) && !_view.IsMouseCaptured)
        {
            // 异常丢失鼠标捕获时复位，避免停在拖拽状态。
            _isSelecting = false;
            _isResizing = false;
            _isDrawing = false;
            _draft = null;
            _draftPoints = null;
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
        else if (_isResizing && _resizeHandle != SelectionHandle.None)
        {
            cursor = CursorForHandle(_resizeHandle);
        }
        else if (_hasSelection && !_isDrawing && !_isSelecting && !_isEditingText)
        {
            SelectionHandle handle = SelectionInteraction.HitTestHandle(_selection, pInclusive, HandleTolerancePx);
            cursor = handle != SelectionHandle.None
                ? CursorForHandle(handle)
                : _selection.Contains(pInclusive) ? Cursors.Cross : Cursors.Arrow;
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
        PixelRect rect = target?.Bounds ?? Monitor.Bounds;
        rect = rect.Intersect(Monitor.Bounds);
        if (rect.IsEmpty || rect.Width < 1 || rect.Height < 1)
        {
            rect = Monitor.Bounds;
        }

        if (_hoverRect != rect)
        {
            _hoverRect = rect;
            _view.InvalidateVisual();
        }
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
                _draft = new MosaicAnnotation(_draftPoints, AnnotationMetrics.MosaicBlockPx) { Color = _activeColor, Width = _activeWidth };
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
            default:
                return false;
        }
    }

    // ------------------------------------------------------------------ 文字输入

    private void BeginTextEdit(PixelPoint anchor)
    {
        if (_isEditingText)
        {
            return;
        }

        _isEditingText = true;
        _textAnchor = anchor;

        Color color = Color.FromRgb(_activeColor.R, _activeColor.G, _activeColor.B);
        var colorBrush = new SolidColorBrush(color);
        colorBrush.Freeze();

        var textBox = new TextBox
        {
            Text = string.Empty,
            FontFamily = InputTypeface.FontFamily,
            FontSize = AnnotationMetrics.TextFontDip,
            FontWeight = FontWeights.SemiBold,
            Foreground = colorBrush,
            CaretBrush = Brushes.White,
            SelectionBrush = AccentBrush,
            Background = FrozenBrush(0x66, 0x00, 0x00, 0x00),
            BorderBrush = colorBrush,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(2, 0, 2, 0),
            MinWidth = 110,
            AcceptsReturn = false,
            AcceptsTab = false,
            VerticalContentAlignment = VerticalAlignment.Top,
            FocusVisualStyle = null,
            SnapsToDevicePixels = true,
        };
        AutomationProperties.SetName(textBox, "文字标注输入");
        InputMethod.SetIsInputMethodEnabled(textBox, true); // WPF TextBox 原生支持 TSF/IME 中文输入
        SpellCheck.SetIsEnabled(textBox, false);
        textBox.PreviewKeyDown += TextBox_PreviewKeyDown;

        Point anchorDip = GlobalToDip(anchor);
        double left = Math.Clamp(anchorDip.X - 3, 0, Math.Max(0, _view.ActualWidth - 130));
        double top = Math.Clamp(anchorDip.Y - 3, 0, Math.Max(0, _view.ActualHeight - 44));
        Canvas.SetLeft(textBox, left);
        Canvas.SetTop(textBox, top);

        _textBox = textBox;
        _chrome.Children.Add(textBox);
        _view.InvalidateVisual();

        textBox.Focus();
        Keyboard.Focus(textBox);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (ReferenceEquals(_textBox, textBox) && _isEditingText)
            {
                textBox.Focus();
                Keyboard.Focus(textBox);
            }
        }));
    }

    private void TextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!ReferenceEquals(sender, _textBox))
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
            CommitTextEdit();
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
        _chrome.Children.Remove(textBox);
        textBox.PreviewKeyDown -= TextBox_PreviewKeyDown;

        string text = textBox.Text.Trim();
        if (text.Length > 0)
        {
            var annotation = new TextAnnotation(_textAnchor, text)
            {
                Color = _activeColor,
                Width = _activeWidth,
            };
            _history.Add(annotation);
            AppLog.Info($"annotation tool=Text text=\"{text.Replace('\n', ' ')}\" history={_history.AppliedCount} undo={_history.UndoCount} redo={_history.RedoCount}");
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
        _chrome.Children.Remove(textBox);
        textBox.PreviewKeyDown -= TextBox_PreviewKeyDown;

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

        // 2) 计算当前高亮区域（选区 / 拖拽中的选区 / 悬停窗口）。
        PixelRect? highlight = null;
        bool selectingClick = false;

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
            for (int i = 0; i < _history.AppliedCount; i++)
            {
                AnnotationRenderer.DrawOne(dc, _history[i], renderScale, _frame.GetPixelated, mon);
            }

            if (_draft is not null)
            {
                AnnotationRenderer.DrawOne(dc, _draft, renderScale, _frame.GetPixelated, mon);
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
    }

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

    private void DrawBadge(DrawingContext dc, PixelRect globalRect, bool selectionBadge)
    {
        PixelRect local = MonitorLayout.ToLocal(Monitor, globalRect);
        string text = $"{globalRect.Width} × {globalRect.Height}   ({local.X}, {local.Y})";

        double pixelsPerDip = 1.0;
        try
        {
            DpiScale dpi = VisualTreeHelper.GetDpi(_view);
            pixelsPerDip = dpi.PixelsPerDip;
        }
        catch
        {
            // 使用默认 1.0。
        }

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
                (topLeft.X, topLeft.Y + 6),
            };

        Rect toolbarRect = default;
        bool hasToolbar = _toolbar.Visibility == Visibility.Visible &&
                          !double.IsNaN(_toolbar.Width) && !double.IsNaN(_toolbar.Height) &&
                          _toolbar.Width > 0 && _toolbar.Height > 0;
        if (hasToolbar)
        {
            toolbarRect = new Rect(Canvas.GetLeft(_toolbar), Canvas.GetTop(_toolbar), _toolbar.Width, _toolbar.Height);
            toolbarRect.Inflate(2, 2);
        }

        double x = Math.Clamp(candidates[0].X, margin, maxX);
        double y = Math.Clamp(candidates[0].Y, margin, maxY);
        bool placed = !hasToolbar;
        foreach ((double candidateX, double candidateY) in candidates)
        {
            double cx = Math.Clamp(candidateX, margin, maxX);
            double cy = Math.Clamp(candidateY, margin, maxY);
            if (hasToolbar && new Rect(cx, cy, boxW, boxH).IntersectsWith(toolbarRect))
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
            // 极端小选区兜底：放在选区内部左上角。
            x = Math.Clamp(topLeft.X + 4, margin, maxX);
            y = Math.Clamp(topLeft.Y + 4, margin, maxY);
        }

        var borderPen = new Pen(FrozenBrush(0x40, 0xFF, 0xFF, 0xFF), 1.0);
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
