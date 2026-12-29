namespace XhaiScreenCapture.Core.Ui;

/// <summary>
/// v0.21 双语本地化词表（集中管理，避免界面代码散落英文硬编码）。
/// 键为简体中文原文/格式模板（{0}… 占位符）；Zh 词表由键集合生成（值=键，保证中文模式与 v0.20 完全一致），
/// En 词表提供对应英文；单元测试校验两表键集合一致、无空值。
/// </summary>
public static partial class UiStrings
{
    public static IReadOnlyDictionary<string, string> En { get; } = BuildEn();

    public static IReadOnlyDictionary<string, string> Zh { get; } = BuildZh();

    private static IReadOnlyDictionary<string, string> BuildZh()
    {
        var table = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string key in En.Keys)
        {
            table[key] = key;
        }

        return table;
    }

    private static IReadOnlyDictionary<string, string> BuildEn()
    {
        var table = new Dictionary<string, string>(StringComparer.Ordinal)
        {
        };
        foreach ((string key, string value) in ExtraEnPairs())
        {
            table[key] = value;
        }

        return table;
    }
}
