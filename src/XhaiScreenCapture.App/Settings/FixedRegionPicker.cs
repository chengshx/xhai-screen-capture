using System.Globalization;
using XhaiScreenCapture.Core.Ui;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using XhaiScreenCapture.App.Capture;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.App.Windows;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.App.Settings;

/// <summary>
/// v0.16 固定区域框选器：复用冻结截图与现有选区交互语义（拖拽框选 / 悬停点击选窗口 / 方向键 1px、Shift+方向键 10px 微调），
/// 仅矩形选区；Enter 确认返回全局物理像素区域，Esc 取消返回 null。通过嵌套 DispatcherFrame 在设置窗口内同步等待结果。
/// </summary>
internal static class FixedRegionPicker
{
    public static PixelRect? Pick()
    {
        List<MonitorInfo> monitors = MonitorEnumerator.Enumerate();
        if (monitors.Count == 0)
        {
            return null;
        }

        List<FrozenFrame> frames = ScreenCapturer.CaptureAll(monitors, includeCursor: false);
        var controller = new PickerController();
        foreach (MonitorInfo monitor in monitors)
        {
            FrozenFrame frame = frames.First(f => f.Bounds == monitor.Bounds);
            controller.Windows.Add(new PickerWindow(monitor, frame, controller));
        }

        DispatcherFrame dispatcherFrame = new();
        controller.Frame = dispatcherFrame;
        try
        {
            foreach (PickerWindow window in controller.Windows)
            {
                window.Show();
            }

            PixelPoint cursor = NativeMethods.GetCursorPos(out NativeMethods.POINT pt) ? new PixelPoint(pt.X, pt.Y) : new PixelPoint(0, 0);
            PickerWindow? initial = controller.Windows.FirstOrDefault(w => w.Monitor.Bounds.ContainsInclusive(cursor)) ?? controller.Windows.FirstOrDefault();
            if (initial is not null)
            {
                initial.Activate();
                initial.FocusView();
            }

            Dispatcher.PushFrame(dispatcherFrame);
        }
        finally
        {
            foreach (PickerWindow window in controller.Windows)
            {
                try
                {
                    window.Close();
                }
                catch (Exception ex)
                {
                    AppLog.Error("fixed-region-pick close window failed", ex);
                }
            }
        }

        return controller.Result;
    }

    internal sealed class PickerController
    {
        public List<PickerWindow> Windows { get; } = new();

        public DispatcherFrame? Frame { get; set; }

        public PixelRect? Selection { get; set; }

        public PixelRect? HoverRect { get; set; }

        public PixelRect? Result { get; private set; }

        public bool Completed { get; private set; }

        public void InvalidateAll()
        {
            foreach (PickerWindow window in Windows)
            {
                window.InvalidatePicker();
            }
        }

        public void Complete(PixelRect region)
        {
            if (Completed)
            {
                return;
            }

            Completed = true;
            Result = region;
            if (Frame is not null)
            {
                Frame.Continue = false;
            }
        }

        public void Cancel()
        {
            if (Completed)
            {
                return;
            }

            Completed = true;
            Result = null;
            if (Frame is not null)
            {
                Frame.Continue = false;
            }
        }
    }

    internal sealed class PickerWindow : Window
    {
        private readonly PickerController _controller;
        private readonly PickerView _view;
        private bool _dragging;
        private PixelPoint _dragAnchor;
        private PixelPoint _dragCurrent;
        private bool _dragMoved;

        public PickerWindow(MonitorInfo monitor, FrozenFrame frame, PickerController controller)
        {
            Monitor = monitor;
            Frame = frame;
            _controller = controller;
            double scaleX = monitor.ScaleX > 0 ? monitor.ScaleX : 1.0;
            double scaleY = monitor.ScaleY > 0 ? monitor.ScaleY : 1.0;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            AllowsTransparency = false;
            Background = Brushes.Black;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = monitor.Bounds.X / scaleX;
            Top = monitor.Bounds.Y / scaleY;
            Width = monitor.Bounds.Width / scaleX;
            Height = monitor.Bounds.Height / scaleY;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            Title = Loc.T("框选固定区域");

            _view = new PickerView(this, monitor, frame);
            Content = _view;
            _view.Focusable = true;
            _view.FocusVisualStyle = null;

            PreviewKeyDown += OnPreviewKeyDown;
            _view.MouseLeftButtonDown += OnMouseLeftButtonDown;
            _view.MouseMove += OnMouseMove;
            _view.MouseLeftButtonUp += OnMouseLeftButtonUp;
            _view.MouseLeave += OnMouseLeave;
            _view.LostMouseCapture += OnLostMouseCapture;
            Activated += (_, _) => FocusView();
            PreviewMouseDown += (_, _) =>
            {
                Activate();
                FocusView();
            };
        }

        public MonitorInfo Monitor { get; }

        public FrozenFrame Frame { get; }

        public PickerController GetController() => _controller;

        public bool IsDragging => _dragging;

        public PixelPoint DragAnchor => _dragAnchor;

        public PixelPoint DragCurrent => _dragCurrent;

        public void FocusView()
        {
            _view.Focus();
            Keyboard.Focus(_view);
        }

        public void InvalidatePicker() => _view.InvalidateVisual();

        private PixelPoint ToGlobal(MouseEventArgs e)
        {
            Point dip = e.GetPosition(_view);
            double scaleX = Monitor.ScaleX > 0 ? Monitor.ScaleX : 1.0;
            double scaleY = Monitor.ScaleY > 0 ? Monitor.ScaleY : 1.0;
            int x = Monitor.Bounds.X + (int)Math.Round(dip.X * scaleX);
            int y = Monitor.Bounds.Y + (int)Math.Round(dip.Y * scaleY);
            return new PixelPoint(
                Math.Clamp(x, Monitor.Bounds.Left, Monitor.Bounds.Right),
                Math.Clamp(y, Monitor.Bounds.Top, Monitor.Bounds.Bottom));
        }

        private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Activate();
            FocusView();
            _dragging = true;
            _dragMoved = false;
            _dragAnchor = ToGlobal(e);
            _dragCurrent = _dragAnchor;
            _controller.Selection = null;
            _view.CaptureMouse();
            _controller.InvalidateAll();
            e.Handled = true;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            PixelPoint global = ToGlobal(e);
            if (_dragging)
            {
                _dragCurrent = global;
                if (Math.Abs(global.X - _dragAnchor.X) > 3 || Math.Abs(global.Y - _dragAnchor.Y) > 3)
                {
                    _dragMoved = true;
                }

                if (_dragMoved)
                {
                    PixelRect rect = PixelRect.FromPoints(_dragAnchor, _dragCurrent).Intersect(Monitor.Bounds);
                    _controller.Selection = rect.IsEmpty ? null : rect;
                }

                _controller.InvalidateAll();
                return;
            }

            if (_controller.Selection is not null)
            {
                if (_controller.HoverRect is not null)
                {
                    _controller.HoverRect = null;
                    _controller.InvalidateAll();
                }

                return;
            }

            WindowTarget? target = WindowProbe.FindWindowAt(global, (uint)Environment.ProcessId);
            PixelRect hover = (target?.Bounds ?? Monitor.Bounds).Intersect(Monitor.Bounds);
            if (hover.IsEmpty || hover.Width < 1 || hover.Height < 1)
            {
                hover = Monitor.Bounds;
            }

            if (_controller.HoverRect != hover)
            {
                _controller.HoverRect = hover;
                _controller.InvalidateAll();
            }
        }

        private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_dragging)
            {
                return;
            }

            _dragging = false;
            if (_view.IsMouseCaptured)
            {
                _view.ReleaseMouseCapture();
            }

            if (_dragMoved)
            {
                PixelRect rect = PixelRect.FromPoints(_dragAnchor, _dragCurrent).Intersect(Monitor.Bounds);
                if (!rect.IsEmpty && rect.Width > 0 && rect.Height > 0)
                {
                    _controller.Selection = rect;
                }
            }
            else if (_controller.HoverRect is PixelRect hover)
            {
                // 悬停单击选择窗口（与覆盖层选区交互一致）。
                _controller.Selection = hover;
            }

            _controller.InvalidateAll();
            e.Handled = true;
        }

        private void OnMouseLeave(object sender, MouseEventArgs e)
        {
            if (!_dragging && _controller.Selection is null && _controller.HoverRect is not null)
            {
                _controller.HoverRect = null;
                _controller.InvalidateAll();
            }
        }

        private void OnLostMouseCapture(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                _dragging = false;
                _controller.InvalidateAll();
            }
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.ImeProcessed || e.Key == Key.System)
            {
                return;
            }

            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                _controller.Cancel();
                return;
            }

            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                if (_controller.Selection is PixelRect selection && selection.Width > 0 && selection.Height > 0)
                {
                    _controller.Complete(selection);
                }

                return;
            }

            if (_controller.Selection is PixelRect current && e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
            {
                e.Handled = true;
                int step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 10 : 1;
                int dx = e.Key == Key.Left ? -step : e.Key == Key.Right ? step : 0;
                int dy = e.Key == Key.Up ? -step : e.Key == Key.Down ? step : 0;
                PixelRect moved = SelectionInteraction.Move(current, dx, dy, Monitor.Bounds);
                _controller.Selection = moved;
                _controller.InvalidateAll();
            }
        }
    }

    private sealed class PickerView : FrameworkElement
    {
        private static readonly Brush DimBrush = Freeze(new SolidColorBrush(Color.FromArgb(0x8C, 0x00, 0x00, 0x00)));
        private static readonly Brush AccentBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x25, 0x63, 0xEB)));
        private static readonly Brush HoverBrush = Freeze(new SolidColorBrush(Color.FromArgb(0xFF, 0xF5, 0x9E, 0x0B)));
        private static readonly Brush BadgeBackground = Freeze(new SolidColorBrush(Color.FromArgb(0xD9, 0x11, 0x18, 0x27)));
        private static readonly Brush HintBackground = Freeze(new SolidColorBrush(Color.FromArgb(0xE6, 0x11, 0x18, 0x27)));
        private static readonly Typeface UiTypeface = new(new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private static readonly Typeface IconTypeface = new(new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("zh-CN");

        private readonly PickerWindow _window;
        private readonly MonitorInfo _monitor;
        private readonly FrozenFrame _frame;

        public PickerView(PickerWindow window, MonitorInfo monitor, FrozenFrame frame)
        {
            _window = window;
            _monitor = monitor;
            _frame = frame;
            Cursor = Cursors.Cross;
            ClipToBounds = true;
        }

        protected override void OnRender(DrawingContext dc)
        {
            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, width, height));
            double scaleX = _monitor.ScaleX > 0 ? _monitor.ScaleX : 1.0;
            double scaleY = _monitor.ScaleY > 0 ? _monitor.ScaleY : 1.0;
            var physicalToDip = new Matrix(1.0 / scaleX, 0, 0, 1.0 / scaleY, -_monitor.Bounds.X / scaleX, -_monitor.Bounds.Y / scaleY);
            dc.PushTransform(new MatrixTransform(physicalToDip));
            dc.DrawImage(_frame.Original, new Rect(_monitor.Bounds.X, _monitor.Bounds.Y, _monitor.Bounds.Width, _monitor.Bounds.Height));

            PickerController controller = _window.GetController();
            PixelRect? active = controller.Selection;
            if (_window.IsDragging && controller.Selection is null)
            {
                PixelRect drag = PixelRect.FromPoints(_window.DragAnchor, _window.DragCurrent).Intersect(_monitor.Bounds);
                if (!drag.IsEmpty)
                {
                    active = drag;
                }
            }

            if (active is PixelRect selection && !selection.IsEmpty)
            {
                DrawDimOutside(dc, selection, _monitor.Bounds);
                double borderPx = Math.Max(1.5, 2.0 * Math.Max(scaleX, scaleY));
                dc.DrawRectangle(null, CreatePen(AccentBrush, borderPx), new Rect(selection.X, selection.Y, selection.Width, selection.Height));
            }
            else if (controller.HoverRect is PixelRect hover && !hover.IsEmpty)
            {
                // 悬停窗口：仅高亮边框，不遮罩，提示单击即可选中。
                double borderPx = Math.Max(1.5, 2.0 * Math.Max(scaleX, scaleY));
                dc.DrawRectangle(null, CreatePen(HoverBrush, borderPx), new Rect(hover.X, hover.Y, hover.Width, hover.Height));
            }

            dc.Pop();
            DrawOverlayChrome(dc, width, height, scaleX, scaleY, controller);
        }

        private static void DrawDimOutside(DrawingContext dc, PixelRect selection, PixelRect monitor)
        {
            PixelRect sel = selection.Intersect(monitor);
            if (sel.Left > monitor.Left)
            {
                dc.DrawRectangle(DimBrush, null, new Rect(monitor.Left, monitor.Top, sel.Left - monitor.Left, monitor.Height));
            }

            if (sel.Right < monitor.Right)
            {
                dc.DrawRectangle(DimBrush, null, new Rect(sel.Right, monitor.Top, monitor.Right - sel.Right, monitor.Height));
            }

            if (sel.Top > monitor.Top)
            {
                dc.DrawRectangle(DimBrush, null, new Rect(sel.Left, monitor.Top, sel.Width, sel.Top - monitor.Top));
            }

            if (sel.Bottom < monitor.Bottom)
            {
                dc.DrawRectangle(DimBrush, null, new Rect(sel.Left, sel.Bottom, sel.Width, monitor.Bottom - sel.Bottom));
            }
        }

        private void DrawOverlayChrome(DrawingContext dc, double width, double height, double scaleX, double scaleY, PickerController controller)
        {
            double uiScale = Math.Max(scaleX, scaleY);
            if (controller.Selection is PixelRect selection && !selection.IsEmpty)
            {
                var badge = new FormattedText(
                    $"{selection.Width} × {selection.Height}   ({selection.X}, {selection.Y})",
                    Culture,
                    FlowDirection.LeftToRight,
                    IconTypeface,
                    13 * uiScale,
                    Brushes.White,
                    pixelsPerDip: 1.0);
                double bw = badge.WidthIncludingTrailingWhitespace + 16 * uiScale;
                double bh = 24 * uiScale;
                PixelRect selDip = new(
                    (int)Math.Round((selection.X - _monitor.Bounds.X) / scaleX),
                    (int)Math.Round((selection.Y - _monitor.Bounds.Y) / scaleY),
                    (int)Math.Round(selection.Width / scaleX),
                    (int)Math.Round(selection.Height / scaleY));
                double bx = Math.Clamp(selDip.X, 6, Math.Max(6, width - bw - 6));
                double by = selDip.Y - bh - 6;
                if (by < 6)
                {
                    by = Math.Clamp(selDip.Y + selDip.Height + 6, 6, Math.Max(6, height - bh - 6));
                }

                dc.DrawRoundedRectangle(BadgeBackground, null, new Rect(bx, by, bw, bh), 6 * uiScale, 6 * uiScale);
                dc.DrawText(badge, new Point(bx + 8 * uiScale, by + (bh - badge.Height) / 2.0));
            }

            var hint = new FormattedText(
                Loc.T("框选固定区域：拖拽或点击窗口选择 · 方向键微调（Shift ×10）· Enter 确认 · Esc 取消"),
                Culture,
                FlowDirection.LeftToRight,
                UiTypeface,
                13 * uiScale,
                Brushes.White,
                pixelsPerDip: 1.0);
            double hw = hint.WidthIncludingTrailingWhitespace + 28 * uiScale;
            double hh = 34 * uiScale;
            double hx = (width - hw) / 2.0;
            double hy = 18 * uiScale;
            dc.DrawRoundedRectangle(HintBackground, null, new Rect(hx, hy, hw, hh), 10 * uiScale, 10 * uiScale);
            dc.DrawText(hint, new Point(hx + 14 * uiScale, hy + (hh - hint.Height) / 2.0));
        }

        private static Pen CreatePen(Brush brush, double thickness)
        {
            var pen = new Pen(brush, thickness);
            pen.Freeze();
            return pen;
        }

        private static T Freeze<T>(T freezable) where T : Freezable
        {
            freezable.Freeze();
            return freezable;
        }
    }
}
