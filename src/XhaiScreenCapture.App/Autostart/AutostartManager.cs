using System.IO;
using Microsoft.Win32;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.Core.Autostart;

namespace XhaiScreenCapture.App.Autostart;

/// <summary>
/// 开机自启：读写 HKCU\Software\Microsoft\Windows\CurrentVersion\Run 下的 XhaiScreenCapture 值。
/// 注册表真实值是开关状态的唯一依据（手动删除 Run 值后设置页显示为关）；关闭时只删除本应用的值。
/// </summary>
internal static class AutostartManager
{
    public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string ValueName = AutostartCommand.RunValueName;

    public static bool IsEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            return key?.GetValue(ValueName) is string command && !string.IsNullOrWhiteSpace(command);
        }
        catch (Exception ex)
        {
            AppLog.Error("读取开机自启注册表失败", ex);
            return false;
        }
    }

    public static string? GetCommand()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            return key?.GetValue(ValueName) as string;
        }
        catch (Exception ex)
        {
            AppLog.Error("读取开机自启命令失败", ex);
            return null;
        }
    }

    /// <summary>
    /// 当前进程是否为依赖共享运行时的框架依赖发布（开发构建的 bin 目录、dotnet run）。
    /// self-contained 单文件发布（安装包内 exe）目录中没有 runtimeconfig.json 且框架依赖文件为空，无需 DOTNET_ROOT。
    /// </summary>
    public static bool IsFrameworkDependentHost()
    {
        string? frameworkDepsFile = AppContext.GetData("FX_DEPS_FILE") as string;
        if (!string.IsNullOrEmpty(frameworkDepsFile))
        {
            return true;
        }

        string runtimeConfig = Path.Combine(AppContext.BaseDirectory, "XhaiScreenCapture.runtimeconfig.json");
        return File.Exists(runtimeConfig);
    }

    /// <summary>
    /// 生成当前环境下的 Run 命令：
    /// - self-contained（安装包版本）→ 直接写 "安装目录\XhaiScreenCapture.exe" --autostart，不带 cmd 包装；
    /// - 框架依赖且没有系统级 Program Files\dotnet、但用户目录存在 .NET SDK/运行时 → cmd /d /s /c 临时设置 DOTNET_ROOT 后启动
    ///   （保留 v0.2 对用户级 .NET 运行时的兼容）；
    /// - 框架依赖且系统级 .NET 可用 → 直接写 exe 路径。
    /// </summary>
    public static string BuildCurrentCommand()
    {
        string exePath = Environment.ProcessPath ?? throw new InvalidOperationException("无法确定当前可执行文件路径。");
        if (!IsFrameworkDependentHost())
        {
            AppLog.Info($"autostart command-kind=self-contained exe=\"{exePath}\"");
            return AutostartCommand.Build(exePath, null);
        }

        string? wrapperRoot = null;
        string programFilesDotnet = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "dotnet",
            "dotnet.exe");
        if (!File.Exists(programFilesDotnet))
        {
            string userDotnet = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".dotnet");
            if (File.Exists(Path.Combine(userDotnet, "dotnet.exe")))
            {
                wrapperRoot = userDotnet;
            }
        }

        AppLog.Info($"autostart command-kind=framework-dependent wrapperRoot={(wrapperRoot is null ? "<none>" : wrapperRoot)}");
        return AutostartCommand.Build(exePath, wrapperRoot);
    }

    public static void SetEnabled(bool enabled, string? commandOverride = null)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("无法打开用户启动项注册表键。");

        if (enabled)
        {
            string command = commandOverride ?? BuildCurrentCommand();
            key.SetValue(ValueName, command, RegistryValueKind.String);
            AppLog.Info($"autostart enabled command=\"{command}\"");
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            AppLog.Info("autostart disabled");
        }
    }
}
