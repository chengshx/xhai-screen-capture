using XhaiScreenCapture.Core.Ui;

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

    public static IReadOnlyList<FeatureGroup> Groups => Array.AsReadOnly(new[]
    {
        new FeatureGroup(CaptureKey, Loc.T("截图方式"), new[]
        {
            Loc.T("Alt+A 全屏冻结；拖拽框选 / 悬停单击选窗口"),
            Loc.T("G 多边形截图：逐点添加、Backspace 撤销、双击/Enter 闭合、顶点可拖"),
            Loc.T("8 手柄缩放 + 方向键 1px / Shift+方向键 10px 微移"),
            Loc.T("选择工具下拖动选区空白处整体移动选区（可夹紧屏幕；空格+拖动任意工具可用）"),
            Loc.T("延时截图 0/3/5/10 秒：倒计时胶囊不抢焦点，Esc/右键取消"),
            Loc.T("截图历史：最近 50 条 PNG 缩略图面板，支持复制/贴图/打开位置/另存为/上传到图床/删除/清空"),
            Loc.T("自动动作：保存时同时复制到剪贴板、复制时自动保存到保存目录（防递归/不覆盖）"),
            Loc.T("全屏截图热键 Ctrl+Alt+A：光标所在显示器整屏直接复制到剪贴板"),
            Loc.T("固定区域截图：设置页框选区域后按 Ctrl+Alt+F 直接复制（支持延时/指针/隐藏贴图/水印/历史/自动保存）"),
            Loc.T("快捷动作热键：Ctrl+Alt+S 截图并保存 / Ctrl+Alt+P 截图并贴图 / Ctrl+Alt+O 截图并 OCR（整屏立即捕获，不打开覆盖层）"),
            Loc.T("边缘与窗口吸附（按住 Alt 临时禁用）"),
            Loc.T("放大镜与 C 取色"),
        }),
        new FeatureGroup(AnnotateKey, Loc.T("标注工具"), new[]
        {
            Loc.T("矩形、椭圆、箭头、直线、画笔、高亮、序号、文字（支持中文输入法；多行 Shift+Enter、三档字号、白/黑圆角底色）"),
            Loc.T("马赛克（涂抹）、区域马赛克"),
            Loc.T("自动打码（M）：本地 OCR + 正则识别手机号 / 身份证号 / 邮箱 / 银行卡号并生成区域马赛克"),
            Loc.T("选择工具：点选标注、拖动/方向键/Shift+方向键移动、Delete 删除、改色/改线宽、双击或 Enter 重编辑文字"),
            Loc.T("马赛克增强：像素化/高斯模糊样式 + 小(6)/中(10)/大(16) 强度，每条标注记录创建时样式"),
            Loc.T("5 色 3 档线宽"),
            Loc.T("自定义颜色选择器：5 色后新增「自定义」，HSV / HEX / RGB 任选、最近 5 色、当前自定义色持久化"),
            Loc.T("撤销 / 重做（绘制、移动、删除、改色、改线宽、改文字统一撤销栈）"),
        }),
        new FeatureGroup(OutputKey, Loc.T("输出与效率"), new[]
        {
            Loc.T("Enter / 完成 / 双击复制到剪贴板"),
            Loc.T("Ctrl+S 保存 PNG（默认；保存格式可选 PNG / JPG / WebP，图片质量低 65 / 中 80 / 高 92，文件名模板可配置）"),
            Loc.T("GIF 录屏：Ctrl+Alt+G 框选录制区域（5/10/15 fps、最长 10/30/60 秒、100%/75%/50% 缩放），相同帧合并，300 帧/约 300MB 上限；导出 GIF 并复制 GIF 文件+首帧，写入历史"),
            Loc.T("文件名模板占位符：{w}/{h} 输出尺寸、{window}/{app} 关联窗口标题/进程名（非法字符替换 _、截断 64）"),
            Loc.T("长截图（滚动拼接）"),
            Loc.T("贴图置顶（拖动、缩放、透明度、另存；旋转/翻转、鼠标穿透托盘恢复、提取文字、退出保存与启动恢复）"),
            Loc.T("OCR 提取文字（Windows 内置 OCR，中英文；语言可选自动/简体中文/英文，结果可编辑、逐行复制）"),
            Loc.T("识别二维码 / 条形码（Q，ZXing.Net 本地解码，结果面板复制/打开链接/复制全部）"),
            Loc.T("文字水印：开关 + 自定义文字 + 五位置（含平铺）+ 三档透明度，所有输出统一叠加"),
            Loc.T("保存目录可配置"),
            Loc.T("自定义动作：保存后 / 复制后 / 保存与复制后异步执行命令模板（{file}/{type}/{w}/{h}，30 秒超时，stdout 非空写入剪贴板并气泡显示摘要，失败/超时气泡错误；命令不写日志、不递归）"),
            Loc.T("图床上传：HTTP multipart/form-data 上传 PNG（可配 URL / 请求头 / 文件字段名 / 响应链接字段；保存后 / 复制后自动或历史面板手动上传，链接写入剪贴板；URL/请求头不写日志）"),
        }),
        new FeatureGroup(AppKey, Loc.T("应用与外观"), new[]
        {
            Loc.T("自定义全局热键（主 / 全屏 / 固定区域 / 截图并保存 / 截图并贴图 / 截图并 OCR / GIF 录屏 七热键两两防冲突与原子回滚）"),
            Loc.T("开机自启（静默常驻托盘）"),
            Loc.T("托盘双击打开设置"),
            Loc.T("界面字体（默认等线）"),
            Loc.T("工具栏文字标签开关"),
            Loc.T("截图时包含鼠标指针开关"),
            Loc.T("截图时隐藏贴图开关"),
            Loc.T("文字标注字号 / 底色与文字水印设置"),
            Loc.T("OCR 语言与启动恢复上次贴图设置"),
            Loc.T("界面主题（浅色 / 深色 / 跟随系统；保存后立即生效、重启保持，跟随系统自动响应 Windows 深浅色变化）"),
            Loc.T("便携版（exe 同目录存在 portable.txt 时，设置/日志/历史/贴图/临时动作数据保存到 XhaiScreenCapture-data，不写 AppData）"),
            Loc.T("自定义动作与图床上传设置（默认关闭；触发时机、请求头与链接字段可配置）"),
            Loc.T("界面语言（简体中文 / English，保存后立即生效、重启保持；中文模式 UIA 与文案保持不变）"),
            Loc.T("设置即时预览：界面语言 / 主题 / 字体切换立即生效，取消或关闭彻底还原；热键占用不阻塞保存（保存时自动留空禁用并提示）"),
            Loc.T("在线自动更新：GitHub Releases latest.json 清单检查（启动后约 30 秒自动检查、之后每 24 小时；托盘/设置可手动检查，自定义更新源、跳过版本、强制更新），下载大小与 SHA-256 校验，静默升级并自动重启（便携版提示手动下载新版 zip）"),
        }),
    });

    /// <summary>所有分组标题与条目以换行拼接的纯文本，便于测试/检索覆盖全部能力。</summary>
    public static string AllText =>
        string.Join("\n", Groups.SelectMany(group => new[] { group.Title }.Concat(group.Items)));
}
