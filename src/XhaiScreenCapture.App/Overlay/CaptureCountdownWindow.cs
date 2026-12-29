using System.Diagnostics;
using XhaiScreenCapture.Core.Ui;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Display;

namespace XhaiScreenCapture.App.Overlay;

/// <summary>
/// v0.14 延时截图倒计时浮层：屏幕上方居中的胶囊提示（「3 · 2 · 1」+「按 Esc 或右键取消」）。
/// - 不抢焦点（ShowActivated=false + WS_EX_NOACTIVATE + WS_EX_TRANSPARENT），不阻挡用户操作目标界面（如展开下拉菜单）；
/// - 通过轮询 GetAsyncKeyState 捕获 Esc 与鼠标右键（不依赖窗口焦点），倒计时期间按 Esc/右键取消，不进入截图；
/// - 倒计时结束先关闭浮层并 DwmFlush，再回调开始冻结画面，保证浮层不进入截图。
/// </summary>
internal sealed class CaptureCountdownWindow : Window
{
    private static readonly Brush CapsuleBackground = FrozenBrush(0xF2, 0x20, 0x20, 0x20);
    private static readonly Brush CapsuleBorder = FrozenBrush(0xFF, 0x3A, 0x3A, 0x3A);
    private static readonly Brush NumberBackground = FrozenBrush(0xFF, 0x25, 0x63, 0xEB);
    private static readonly Brush TextPrimary = FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Brush TextSecondary = FrozenBrush(0xFF, 0xC5, 0xC5, 0xC5);

    private readonly int _seconds;
    private readonly MonitorInfo _monitor;
    private readonly Action<string> _onFinished;
    private readonly Action<string> _onCanceled;
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = new();
    private readonly Border _capsule;
    private readonly TextBlock _numberText;
    private readonly TextBlock _hintText;

    private IntPtr _hwnd;
    private int _lastShownSeconds;
    private bool _previousEscDown;
    private bool _previousRightDown;
    private bool _completed;
    private bool _started;

    public CaptureCountdownWindow(int seconds, MonitorInfo monitor, Action<string> onFinished, Action<string> onCanceled)
    {
        if (seconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), "倒计时秒数必须大于 0。");
        }

        ArgumentNullException.ThrowIfNull(monitor);
        ArgumentNullException.ThrowIfNull(onFinished);
        ArgumentNullException.ThrowIfNull(onCanceled);
        _seconds = seconds;
        _monitor = monitor;
        _onFinished = onFinished;
        _onCanceled = onCanceled;

        Title = Loc.T("延时截图倒计时");
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Focusable = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = 0;
        Top = 0;
        Width = 380;
        Height = 92;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        _numberText = new TextBlock
        {
            FontFamily = AppUiThemeFont,
            FontSize = 28,
            FontWeight = FontWeights.Bold,
            Foreground = TextPrimary,
            Text = seconds.ToString(),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var numberBadge = new Border
        {
            Width = 54,
            Height = 54,
            CornerRadius = new CornerRadius(27),
            Background = NumberBackground,
            Child = _numberText,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
        };

        var titleText = new TextBlock
        {
            Text = Loc.T("延时截图"),
            FontFamily = AppUiThemeFont,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = TextPrimary,
        };
        _hintText = new TextBlock
        {
            Text = Loc.T("按 Esc 或右键取消"),
            FontFamily = AppUiThemeFont,
            FontSize = 12,
            Foreground = TextSecondary,
            Margin = new Thickness(0, 2, 0, 0),
        };
        var textStack = new StackPanel
        {
            Margin = new Thickness(14, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Children = { titleText, _hintText },
        };

        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { numberBadge, textStack },
        };
        _capsule = new Border
        {
            Background = CapsuleBackground,
            BorderBrush = CapsuleBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(46),
            Padding = new Thickness(19, 12, 26, 12),
            Child = content,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
            UseLayoutRounding = true,
        };
        AutomationProperties.SetName(_capsule, Loc.F($"延时截图倒计时 {seconds} 秒"));
        AutomationProperties.SetName(_numberText, Loc.F($"倒计时 {seconds} 秒"));
        AutomationProperties.SetName(_hintText, Loc.T("按 Esc 或右键取消"));
        Content = _capsule;
        IsHitTestVisible = false;

        _timer = new DispatcherTimer(DispatcherPriority.Input, Dispatcher) { Interval = TimeSpan.FromMilliseconds(40) };
        _timer.Tick += OnTick;
        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) => PositionOnMonitor();
        Closed += (_, _) =>
        {
            if (!_completed)
            {
                CompleteCanceled("closed");
            }
        };
    }

    private static FontFamily AppUiThemeFont => AppTheme.FontFamily;

    /// <summary>当前显示在胶囊中的秒数（测试/日志可用）。</summary>
    public int ShownSeconds => _lastShownSeconds;

    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        _lastShownSeconds = _seconds;
        UpdateDisplay(_seconds);
        _previousEscDown = IsKeyDown(0x1B);
        _previousRightDown = IsKeyDown(0x02);
        _clock.Restart();
        // Show 之前先按显示器缩放放置近似位置，避免首帧在屏幕左上角闪烁；Window.Loaded/SourceInitialized 再精确校正。
        double scale = _monitor.ScaleX > 0.1 ? _monitor.ScaleX : 1.0;
        Left = (_monitor.Bounds.X + Math.Max(0, (_monitor.Bounds.Width - Width * scale) / 2.0)) / scale;
        Top = (_monitor.Bounds.Y + 36 * scale) / scale;
        AppLog.Info($"countdown start delay={_seconds} monitor={_monitor.DeviceName} bounds=({_monitor.Bounds.X},{_monitor.Bounds.Y},{_monitor.Bounds.Width},{_monitor.Bounds.Height})");
        Show();
        PositionOnMonitor();
        _timer.Start();
    }

    /// <summary>外部取消（例如程序退出）。</summary>
    public void Cancel(string reason = "external")
    {
        if (_completed)
        {
            return;
        }

        CompleteCanceled(reason);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        long exStyle = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        exStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TRANSPARENT;
        NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));
        PositionOnMonitor();
    }

    private void PositionOnMonitor()
    {
        if (_hwnd == IntPtr.Zero)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
        }

        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        double scale = _monitor.ScaleX > 0.1 ? _monitor.ScaleX : 1.0;
        int widthPx = (int)Math.Round(Width * scale);
        int heightPx = (int)Math.Round(Height * scale);
        int x = _monitor.Bounds.X + Math.Max(0, (_monitor.Bounds.Width - widthPx) / 2);
        int y = _monitor.Bounds.Y + (int)Math.Round(36 * scale);
        NativeMethods.SetWindowPos(
            _hwnd,
            NativeMethods.HWND_TOPMOST,
            x,
            y,
            widthPx,
            heightPx,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_completed)
        {
            return;
        }

        bool escDown = IsKeyDown(0x1B);
        bool rightDown = IsKeyDown(0x02);
        if (escDown && !_previousEscDown)
        {
            CompleteCanceled("esc");
            return;
        }

        if (rightDown && !_previousRightDown)
        {
            CompleteCanceled("right-click");
            return;
        }

        _previousEscDown = escDown;
        _previousRightDown = rightDown;

        double remainingSeconds = _seconds - _clock.Elapsed.TotalSeconds;
        if (remainingSeconds <= 0)
        {
            CompleteFinished();
            return;
        }

        int shown = Math.Max(1, (int)Math.Ceiling(remainingSeconds));
        if (shown != _lastShownSeconds)
        {
            UpdateDisplay(shown);
        }
    }

    private void UpdateDisplay(int seconds)
    {
        int previous = _lastShownSeconds;
        _lastShownSeconds = seconds;
        _numberText.Text = seconds.ToString();
        AutomationProperties.SetName(_capsule, Loc.F($"延时截图倒计时 {seconds} 秒"));
        AutomationProperties.SetName(_numberText, Loc.F($"倒计时 {seconds} 秒"));
        if (previous != seconds)
        {
            AppLog.Info($"countdown tick remaining={seconds}");
        }
    }

    private void CompleteCanceled(string reason)
    {
        if (_completed)
        {
            return;
        }

        _completed = true;
        _timer.Stop();
        _clock.Stop();
        AppLog.Info($"countdown cancel reason={reason}");
        try
        {
            Close();
        }
        catch (Exception ex)
        {
            AppLog.Error("countdown close failed", ex);
        }

        _onCanceled(reason);
    }

    private void CompleteFinished()
    {
        if (_completed)
        {
            return;
        }

        _completed = true;
        _timer.Stop();
        _clock.Stop();
        AppLog.Info("countdown finish");
        try
        {
            Close();
            // 确保浮层从桌面合成中移除后再冻结画面，避免倒计时胶囊进入截图。
            NativeMethods.DwmFlush();
        }
        catch (Exception ex)
        {
            AppLog.Error("countdown finish close failed", ex);
        }

        _onFinished("finished");
    }

    private static bool IsKeyDown(int virtualKey) => (NativeMethods.GetAsyncKeyState(virtualKey) & 0x8000) != 0;

    private static Brush FrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
