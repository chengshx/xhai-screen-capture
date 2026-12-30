using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Core.Branding;

/// <summary>
/// 应用对外展示名称与版本号的唯一来源（代码侧集中管理）。
/// 项目代号 / 文件名 / 注册表值仍为 xhai-screen-capture / XhaiScreenCapture（保持兼容），
/// 安装脚本 installer/xhai-screen-capture.iss 中的 MyAppName 与此保持一致。
/// </summary>
public static class AppBrand
{
    /// <summary>用户可见的应用名：中文模式为「便捷截屏小工具」，English 模式为 "Xhai Screen Capture"。</summary>
    public static string Name => Loc.T("便捷截屏小工具");

    /// <summary>仓库/安装目录/进程/注册表值沿用的项目代号。</summary>
    public const string ProjectName = "xhai-screen-capture";

    public const string Version = "0.23.0";

    /// <summary>作者署名（v0.9：侧栏底部版本胶囊与关于页 hero 展示）。</summary>
    public const string Author = "chengshx";

    public const string ExeName = "XhaiScreenCapture.exe";

    public const string RunValueName = "XhaiScreenCapture";

    /// <summary>界面字体默认值（本机未安装时运行时回退到安全默认字体）。</summary>
    public const string DefaultUiFont = "等线";

    public static string AboutTitle => $"{Name} v{Version}";

    public static string WindowTitle(string section) => $"{Loc.T(section)} - {Name}";

    public static string TrayTooltip(string hotkey) => Loc.P(
        $"{Name} — {hotkey} 截图，双击打开设置，右键菜单",
        $"{Name} — {hotkey} to capture, double-click to open Settings, right-click for menu");

    public static string TrayTooltipUnavailable => Loc.P(
        $"{Name} — 全局热键不可用，请双击托盘或右键“设置…”更换热键",
        $"{Name} — global hotkey unavailable, double-click tray or right-click Settings… to change it");
}
