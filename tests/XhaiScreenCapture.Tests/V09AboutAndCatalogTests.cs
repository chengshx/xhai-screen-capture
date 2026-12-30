using XhaiScreenCapture.Core.Branding;

namespace XhaiScreenCapture.Tests;

public class V09AboutAndCatalogTests
{
    [Fact]
    public void Brand_CurrentVersion_ExposesAuthorAndVersion()
    {
        Assert.Equal("0.23.0", AppBrand.Version);
        Assert.Equal("chengshx", AppBrand.Author);
        Assert.Equal("便捷截屏小工具 v0.23.0", AppBrand.AboutTitle);
        Assert.Equal("便捷截屏小工具", AppBrand.Name);
    }

    [Fact]
    public void FeatureCatalog_HasFourNonEmptyGroups_WithUniqueKeysAndItems()
    {
        Assert.Equal(4, FeatureCatalog.Groups.Count);
        Assert.Equal(
            new[] { "截图方式", "标注工具", "输出与效率", "应用与外观" },
            FeatureCatalog.Groups.Select(group => group.Title).ToArray());
        Assert.Equal(4, FeatureCatalog.Groups.Select(group => group.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(
            new[] { FeatureCatalog.CaptureKey, FeatureCatalog.AnnotateKey, FeatureCatalog.OutputKey, FeatureCatalog.AppKey },
            FeatureCatalog.Groups.Select(group => group.Key).ToArray());

        foreach (FeatureGroup group in FeatureCatalog.Groups)
        {
            Assert.False(string.IsNullOrWhiteSpace(group.Title));
            Assert.NotEmpty(group.Items);
            Assert.All(group.Items, item => Assert.False(string.IsNullOrWhiteSpace(item)));
            Assert.Equal(group.Items.Count, group.Items.Distinct(StringComparer.Ordinal).Count());
            Assert.Contains(group.Title, FeatureCatalog.AllText, StringComparison.Ordinal);
            foreach (string item in group.Items)
            {
                Assert.Contains(item, FeatureCatalog.AllText, StringComparison.Ordinal);
            }
        }
    }

    [Theory]
    [InlineData("Alt+A")]
    [InlineData("全屏冻结")]
    [InlineData("拖拽框选")]
    [InlineData("悬停单击选窗口")]
    [InlineData("G 多边形截图")]
    [InlineData("逐点添加")]
    [InlineData("Backspace 撤销")]
    [InlineData("Enter 闭合")]
    [InlineData("顶点可拖")]
    [InlineData("8 手柄缩放")]
    [InlineData("方向键 1px")]
    [InlineData("Shift+方向键 10px")]
    [InlineData("边缘与窗口吸附")]
    [InlineData("按住 Alt 临时禁用")]
    [InlineData("放大镜")]
    [InlineData("C 取色")]
    [InlineData("矩形")]
    [InlineData("椭圆")]
    [InlineData("箭头")]
    [InlineData("直线")]
    [InlineData("画笔")]
    [InlineData("高亮")]
    [InlineData("序号")]
    [InlineData("中文输入法")]
    [InlineData("马赛克")]
    [InlineData("区域马赛克")]
    [InlineData("5 色 3 档线宽")]
    [InlineData("撤销")]
    [InlineData("重做")]
    [InlineData("Enter")]
    [InlineData("完成")]
    [InlineData("双击复制到剪贴板")]
    [InlineData("Ctrl+S")]
    [InlineData("保存 PNG")]
    [InlineData("文件名模板可配置")]
    [InlineData("长截图（滚动拼接）")]
    [InlineData("贴图置顶")]
    [InlineData("拖动、缩放、透明度、另存")]
    [InlineData("OCR 提取文字")]
    [InlineData("Windows 内置 OCR")]
    [InlineData("中英文")]
    [InlineData("保存目录可配置")]
    [InlineData("自定义全局热键")]
    [InlineData("开机自启")]
    [InlineData("静默常驻托盘")]
    [InlineData("托盘双击打开设置")]
    [InlineData("界面字体（默认等线）")]
    [InlineData("工具栏文字标签开关")]
    [InlineData("界面主题")]
    [InlineData("界面语言")]
    [InlineData("GIF 录屏")]
    [InlineData("在线自动更新")]
    [InlineData("GitHub Releases")]
    [InlineData("latest.json")]
    [InlineData("SHA-256")]
    [InlineData("静默升级")]
    [InlineData("自定义动作")]
    [InlineData("图床上传")]
    [InlineData("上传到图床")]
    [InlineData("multipart/form-data")]
    [InlineData("30 秒超时")]
    public void FeatureCatalog_CoversRequiredCapability(string keyword)
    {
        Assert.Contains(keyword, FeatureCatalog.AllText, StringComparison.Ordinal);
    }
}
