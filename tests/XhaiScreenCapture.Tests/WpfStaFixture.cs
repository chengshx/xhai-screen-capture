using System.Windows.Threading;

namespace XhaiScreenCapture.Tests;

/// <summary>
/// 共享 STA Dispatcher 线程夹具：所有 WPF 控件/窗口相关测试（ToolbarControl 布局、标题栏关闭按钮）
/// 必须在同一 STA 线程上创建与访问 DependencyObject，避免 AppTheme 静态模板/样式跨 Dispatcher 线程报错。
/// </summary>
public sealed class WpfStaFixture : IDisposable
{
    private readonly Thread _thread;
    private readonly Dispatcher _dispatcher;

    public WpfStaFixture()
    {
        using var ready = new ManualResetEventSlim(false);
        Dispatcher? dispatcher = null;
        _thread = new Thread(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "WpfStaTestDispatcher",
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        ready.Wait();
        _dispatcher = dispatcher!;
    }

    public T Run<T>(Func<T> action) => _dispatcher.Invoke(action);

    public void Run(Action action) => _dispatcher.Invoke(action);

    public void Dispose()
    {
        if (_dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished)
        {
            return;
        }

        _dispatcher.InvokeShutdown();
        _thread.Join(TimeSpan.FromSeconds(5));
    }
}

[CollectionDefinition("WpfSta")]
public sealed class WpfStaCollection : ICollectionFixture<WpfStaFixture>
{
}
