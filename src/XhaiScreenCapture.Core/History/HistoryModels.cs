namespace XhaiScreenCapture.Core.History;

/// <summary>v0.15 历史记录来源类型。</summary>
public enum HistorySource
{
    Screenshot,
    LongCapture,
    Pin,
    Fullscreen,
    Gif,
}

/// <summary>一条截图历史元数据（最新在前列表中的元素；PNG 文件存放在 Store 目录）。</summary>
public sealed record HistoryEntry(
    string Id,
    string FileName,
    DateTimeOffset Timestamp,
    int Width,
    int Height,
    HistorySource Source,
    string? GifFileName = null);

/// <summary>新增历史记录结果：Added=false 时由 Disabled 或 Error 说明原因。</summary>
public sealed record HistoryAddResult(HistoryEntry? Entry, bool Added, bool Disabled, string? Error);

/// <summary>读取历史列表结果：索引损坏时可直接从目录内 PNG 重建；Warnings 记录被忽略/修复的条目。</summary>
public sealed record HistoryLoadResult(
    IReadOnlyList<HistoryEntry> Entries,
    bool IndexCorrupt,
    bool Rebuilt,
    IReadOnlyList<string> Warnings);

/// <summary>历史来源字符串编解码（索引 JSON 与 UI 共用）。</summary>
public static class HistorySources
{
    public static string ToSettingsValue(HistorySource source) => source switch
    {
        HistorySource.Screenshot => "screenshot",
        HistorySource.LongCapture => "long",
        HistorySource.Pin => "pin",
        HistorySource.Fullscreen => "fullscreen",
        HistorySource.Gif => "gif",
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, "未知历史来源。"),
    };

    public static bool TryParse(string? value, out HistorySource source)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "screenshot":
            case "shot":
                source = HistorySource.Screenshot;
                return true;
            case "long":
            case "longcapture":
                source = HistorySource.LongCapture;
                return true;
            case "pin":
                source = HistorySource.Pin;
                return true;
            case "fullscreen":
            case "full":
                source = HistorySource.Fullscreen;
                return true;
            case "gif":
                source = HistorySource.Gif;
                return true;
            default:
                source = HistorySource.Screenshot;
                return false;
        }
    }
}
