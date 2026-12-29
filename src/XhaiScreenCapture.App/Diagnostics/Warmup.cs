using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using XhaiScreenCapture.App.Capture;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Overlay;
using XhaiScreenCapture.App.Rendering;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Diagnostics;

/// <summary>
/// 启动后在屏幕外执行一次隐藏预热：走一遍截屏、控件模板、标注绘制与导出合成路径，
/// 让首次按热键时不再承担 JIT / 字体 / 模板初始化开销，保证“热键→冻结画面”延迟稳定在目标内。
/// </summary>
internal static class Warmup
{
    public static void Schedule(Dispatcher dispatcher)
    {
        dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => Run(dispatcher)));
    }

    private static void Run(Dispatcher dispatcher)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            // 1) 预热 GDI BitBlt + DIB + BitmapSource 创建路径（用真实屏幕一帧，不显示）。
            try
            {
                var monitors = MonitorEnumerator.Enumerate();
                ScreenCapturer.CaptureAll(monitors);
            }
            catch (Exception ex)
            {
                AppLog.Error("warmup capture failed", ex);
            }

            // 2) 预热 WPF 窗口、工具栏控件模板、自绘标注与导出合成。
            const int width = 360;
            const int height = 120;
            var bounds = new PixelRect(0, 0, width, height);
            var pixels = new byte[width * height * 4];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = 0x60;
                pixels[i + 1] = 0x50;
                pixels[i + 2] = 0x40;
                pixels[i + 3] = 0xFF;
            }

            BitmapSource bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, pixels, width * 4);
            bitmap.Freeze();
            var frame = new FrozenFrame(bounds, pixels, bitmap);

            Annotation[] annotations =
            {
                new RectangleAnnotation(new PixelPoint(20, 20), new PixelPoint(80, 60)) { Color = RgbColor.Red, Width = StrokeWidthTier.Medium },
                new EllipseAnnotation(new PixelPoint(90, 20), new PixelPoint(150, 60)) { Color = RgbColor.Yellow, Width = StrokeWidthTier.Thin },
                new ArrowAnnotation(new PixelPoint(20, 80), new PixelPoint(90, 100)) { Color = RgbColor.Green, Width = StrokeWidthTier.Thick },
                new FreehandAnnotation(new[] { new PixelPoint(100, 80), new PixelPoint(130, 100), new PixelPoint(160, 85) }) { Color = RgbColor.Blue, Width = StrokeWidthTier.Medium },
                new MosaicAnnotation(new[] { new PixelPoint(180, 40), new PixelPoint(240, 40) }, AnnotationMetrics.MosaicBlockPx),
                new TextAnnotation(new PixelPoint(180, 75), "预热 Warmup") { Color = RgbColor.White, Width = StrokeWidthTier.Medium },
            };

            var view = new WarmupView(frame, annotations);
            var toolbar = new ToolbarControl();
            toolbar.UpdateState(ToolKind.Rectangle, RgbColor.Red, StrokeWidthTier.Medium, canUndo: true, canRedo: false);
            toolbar.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            toolbar.Width = toolbar.DesiredSize.Width;
            toolbar.Height = toolbar.DesiredSize.Height;

            var chrome = new Canvas();
            Canvas.SetLeft(toolbar, 8);
            Canvas.SetTop(toolbar, 62);
            chrome.Children.Add(toolbar);

            var root = new Grid { Background = Brushes.Black };
            root.Children.Add(view);
            root.Children.Add(chrome);

            var window = new Window
            {
                Title = "xhai-warmup",
                WindowStyle = WindowStyle.None,
                AllowsTransparency = false,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                ShowActivated = false,
                Topmost = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -32000,
                Top = -32000,
                Width = width,
                Height = height,
                Background = Brushes.Black,
                Content = root,
            };

            window.SourceInitialized += (_, _) =>
            {
                IntPtr hwnd = new WindowInteropHelper(window).Handle;
                long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
                NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle | NativeMethods.WS_EX_TOOLWINDOW));
                NativeMethods.SetWindowPos(
                    hwnd,
                    IntPtr.Zero,
                    -32000,
                    -32000,
                    width,
                    height,
                    NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
            };

            bool finalized = false;
            void FinalizeWarmup()
            {
                if (finalized)
                {
                    return;
                }

                finalized = true;
                try
                {
                    // 预热导出合成（覆盖层复制/保存时走同一路径）。
                    ExportComposer.Compose(
                        frame.Original,
                        frame.Bounds,
                        new PixelRect(16, 12, 300, 90),
                        annotations,
                        renderScale: 1.0,
                        frame.GetPixelated,
                        mosaicBitmapProvider: frame.GetMosaic);
                }
                catch (Exception ex)
                {
                    AppLog.Error("warmup compose failed", ex);
                }

                try
                {
                    window.Close();
                }
                catch (Exception ex)
                {
                    AppLog.Error("warmup close failed", ex);
                }

                AppLog.Info($"warmup done ms={stopwatch.Elapsed.TotalMilliseconds:0.0}");
            }

            window.ContentRendered += (_, _) => FinalizeWarmup();
            // 若窗口因离屏而没有触发 ContentRendered，1.5 秒后兜底收尾。
            var fallbackTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(1500) };
            fallbackTimer.Tick += (_, _) =>
            {
                fallbackTimer.Stop();
                FinalizeWarmup();
            };
            fallbackTimer.Start();
            window.Show();
        }
        catch (Exception ex)
        {
            AppLog.Error("warmup failed", ex);
        }
    }

    private sealed class WarmupView : FrameworkElement
    {
        private readonly FrozenFrame _frame;
        private readonly IReadOnlyList<Annotation> _annotations;
        private static readonly Typeface LabelTypeface = new(new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        private static readonly Brush LabelBrush = Brushes.White;
        private static readonly Brush DimBrush = new SolidColorBrush(Color.FromArgb(0x80, 0, 0, 0));

        public WarmupView(FrozenFrame frame, IReadOnlyList<Annotation> annotations)
        {
            _frame = frame;
            _annotations = annotations;
            ClipToBounds = true;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
            DimBrush.Freeze();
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
            PixelRect mon = _frame.Bounds;
            var transform = new Matrix(
                width / mon.Width, 0,
                0, height / mon.Height,
                0, 0);
            dc.PushTransform(new MatrixTransform(transform));
            dc.DrawImage(_frame.Original, new Rect(mon.X, mon.Y, mon.Width, mon.Height));
            dc.DrawRectangle(DimBrush, null, new Rect(mon.X, mon.Y + 55, mon.Width, mon.Height - 55));
            dc.PushClip(new RectangleGeometry(new Rect(mon.X + 10, mon.Y + 10, mon.Width - 20, mon.Height - 20)));
            AnnotationRenderer.Draw(dc, _annotations, 1.0, _frame.GetPixelated, mon, _frame.GetMosaic);
            dc.Pop();
            dc.Pop();

            var text = new FormattedText("360 × 120   (0, 0)", System.Globalization.CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight, LabelTypeface, 12.5, LabelBrush, 1.0);
            dc.DrawText(text, new Point(8, 6));
        }
    }
}
