namespace XhaiScreenCapture.Core.Branding;

/// <summary>关于页「功能一览」的一个分组：Key 供 UI 选择图标，Title 为小标题，Items 为逐条功能说明（v0.9）。</summary>
public sealed record FeatureGroup(string Key, string Title, IReadOnlyList<string> Items);

/// <summary>
/// 关于页「功能一览」的唯一数据源（v0.9）：按截图、标注、输出、应用四个分组完整列出当前真实能力，
/// 供设置窗口关于页与单元测试共用；文案中的默认值与快捷键需与实现保持一致。
/// </summary>
public static class FeatureCatalog
{
    public const string CaptureKey = "capture";
    public const string AnnotateKey = "annotate";
    public const string OutputKey = "output";
    public const string AppKey = "appearance";

    public static IReadOnlyList<FeatureGroup> Groups { get; } = Array.AsReadOnly(new[]
    {
        new FeatureGroup(CaptureKey, "截图方式", new[]
        {
            "Alt+A 全屏冻结；拖拽框选 / 悬停单击选窗口",
            "G 多边形截图：逐点添加、Backspace 撤销、双击/Enter 闭合、顶点可拖",
            "8 手柄缩放 + 方向键 1px / Shift+方向键 10px 微移",
            "边缘与窗口吸附（按住 Alt 临时禁用）",
            "放大镜与 C 取色",
        }),
        new FeatureGroup(AnnotateKey, "标注工具", new[]
        {
            "矩形、椭圆、箭头、直线、画笔、高亮、序号、文字（支持中文输入法）",
            "马赛克（涂抹）、区域马赛克",
            "5 色 3 档线宽",
            "撤销 / 重做",
        }),
        new FeatureGroup(OutputKey, "输出与效率", new[]
        {
            "Enter / 完成 / 双击复制到剪贴板",
            "Ctrl+S 保存 PNG（文件名模板可配置）",
            "长截图（滚动拼接）",
            "贴图置顶（拖动、缩放、透明度、另存）",
            "OCR 提取文字（Windows 内置 OCR，中英文）",
            "保存目录可配置",
        }),
        new FeatureGroup(AppKey, "应用与外观", new[]
        {
            "自定义全局热键",
            "开机自启（静默常驻托盘）",
            "托盘双击打开设置",
            "界面字体（默认等线）",
            "工具栏文字标签开关",
            "界面主题（风格 A 浅色）",
        }),
    });

    /// <summary>所有分组标题与条目以换行拼接的纯文本，便于测试/检索覆盖全部能力。</summary>
    public static string AllText =>
        string.Join("\n", Groups.SelectMany(group => new[] { group.Title }.Concat(group.Items)));
}
