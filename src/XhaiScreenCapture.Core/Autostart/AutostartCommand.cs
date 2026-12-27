namespace XhaiScreenCapture.Core.Autostart;

/// <summary>
/// 构造 HKCU\Software\Microsoft\Windows\CurrentVersion\Run 中 XhaiScreenCapture 值的命令行。
/// 若 .NET 运行时是用户级安装（%USERPROFILE%\.dotnet，无系统级 Program Files\dotnet），
/// 登录时干净环境没有 DOTNET_ROOT，直接启动 exe 会找不到运行时；此时通过 cmd /d /s /c 先设置
/// DOTNET_ROOT 再 start 应用（附带 --autostart，静默常驻托盘），cmd 自身立即退出不留窗口。
/// 若系统级 .NET 可用，则直接写 "exe" --autostart。
/// </summary>
public static class AutostartCommand
{
    public const string RunValueName = "XhaiScreenCapture";
    public const string AutostartArgument = "--autostart";

    private const string CmdPrefix = "cmd.exe /d /s /c ";

    public static string Build(string executablePath, string? userDotnetRoot, bool includeAutostartArgument = true)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            throw new ArgumentException("可执行文件路径不能为空。", nameof(executablePath));
        }

        string exe = executablePath.Trim();
        if (exe.Contains('"') || exe.Contains('\r') || exe.Contains('\n'))
        {
            throw new ArgumentException("可执行文件路径包含非法字符。", nameof(executablePath));
        }

        string arguments = includeAutostartArgument ? " " + AutostartArgument : string.Empty;

        if (string.IsNullOrWhiteSpace(userDotnetRoot))
        {
            return $"\"{exe}\"{arguments}";
        }

        string root = userDotnetRoot.Trim();
        if (root.Length == 0 || root.Contains('"') || root.Contains('\r') || root.Contains('\n'))
        {
            throw new ArgumentException("DOTNET_ROOT 路径无效。", nameof(userDotnetRoot));
        }

        // 外层引号由 cmd /s 去掉，内层 set "VAR=..." 与 start "" "exe" 各自成对。
        return $"{CmdPrefix}\"set \"DOTNET_ROOT={root}\" && start \"\" \"{exe}\"{arguments}\"";
    }

    /// <summary>解析可选参数（--autostart）是否存在。</summary>
    public static bool HasAutostartArgument(IEnumerable<string> args) =>
        args.Any(a => string.Equals(a, AutostartArgument, StringComparison.OrdinalIgnoreCase));
}
