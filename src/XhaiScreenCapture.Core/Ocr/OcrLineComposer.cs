using System.Text;

namespace XhaiScreenCapture.Core.Ocr;

/// <summary>OCR 行内的一个词/片段及其在原图坐标系下的包围盒。</summary>
public readonly record struct OcrSegment(string Text, OcrRect Rect);

/// <summary>
/// 按词包围盒重建一行文字，修正 OCR 引擎常见的空格问题：
/// - 中文/日文/韩文字符之间不插空格；中文标点紧贴相邻文字；
/// - 英文单词之间仅当水平间隙超过字高的一定比例（默认 14%）才插空格，因此 “Th”+“e” 这类被引擎拆开的单词会重新拼成 “The”；
/// - 中英文之间按实际间隙决定是否保留空格（如 “世界 Hello” 保留，“世界Hello” 不插入）。
/// </summary>
public static class OcrLineComposer
{
    public const double WordSpaceRatio = 0.14;

    private const string NoSpaceBefore = "，。、；：？！）】》」』”’…—,.!?;:)]}%";
    private const string NoSpaceAfter = "（【《「『“‘([{";

    public static string Compose(IReadOnlyList<OcrSegment>? segments)
    {
        if (segments is null || segments.Count == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        OcrSegment? previous = null;
        foreach (OcrSegment raw in segments)
        {
            string text = (raw.Text ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                continue;
            }

            OcrSegment current = raw with { Text = text };
            if (previous is OcrSegment prev && ShouldInsertSpace(prev, current))
            {
                builder.Append(' ');
            }

            builder.Append(text);
            previous = current;
        }

        return builder.ToString();
    }

    /// <summary>
    /// v0.16：与 Compose 使用完全相同的空格规则组装行文本，同时返回每个词在行文本中的字符区间
    /// （供自动打码把命中子串映射回覆盖的词框；空文本词会被跳过，不占区间）。
    /// </summary>
    public static IReadOnlyList<OcrMappedWord> ComposeWithSpans(IReadOnlyList<OcrSegment>? segments, out string text)
    {
        if (segments is null || segments.Count == 0)
        {
            text = string.Empty;
            return Array.Empty<OcrMappedWord>();
        }

        var builder = new StringBuilder();
        var words = new List<OcrMappedWord>();
        OcrSegment? previous = null;
        foreach (OcrSegment raw in segments)
        {
            string value = (raw.Text ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                continue;
            }

            OcrSegment current = raw with { Text = value };
            if (previous is OcrSegment prev && ShouldInsertSpace(prev, current))
            {
                builder.Append(' ');
            }

            int start = builder.Length;
            builder.Append(value);
            words.Add(new OcrMappedWord(value, start, value.Length, current.Rect));
            previous = current;
        }

        text = builder.ToString();
        return words;
    }

    public static bool ShouldInsertSpace(OcrSegment previous, OcrSegment current)
    {
        if (string.IsNullOrEmpty(previous.Text) || string.IsNullOrEmpty(current.Text))
        {
            return false;
        }

        char last = previous.Text[^1];
        char first = current.Text[0];
        if (NoSpaceBefore.IndexOf(first) >= 0 || NoSpaceAfter.IndexOf(last) >= 0)
        {
            return false;
        }

        // 全角标点紧贴前后的中文/英文（“、”“：”“，”等之后不插空格）。
        if (IsCjkPunctuation(last) || IsCjkPunctuation(first))
        {
            return false;
        }

        bool previousCjk = IsCjk(last);
        bool currentCjk = IsCjk(first);
        if (previousCjk && currentCjk)
        {
            return false;
        }

        double height = Math.Max(previous.Rect.Height, current.Rect.Height);
        if (height <= 0.5)
        {
            return false;
        }

        double gap = current.Rect.X - (previous.Rect.X + previous.Rect.Width);
        return gap > WordSpaceRatio * height;
    }

    public static bool IsCjk(char c) =>
        (c >= 0x4E00 && c <= 0x9FFF) ||
        (c >= 0x3400 && c <= 0x4DBF) ||
        (c >= 0xF900 && c <= 0xFAFF) ||
        (c >= 0x3040 && c <= 0x30FF) ||
        (c >= 0xAC00 && c <= 0xD7AF) ||
        (c >= 0x3005 && c <= 0x3007);

    public static bool IsCjkPunctuation(char c) => "，。、；：？！“”‘’（）【】《》〈〉「」『』…—～·".IndexOf(c) >= 0;
}
