using System.Text;
using XhaiScreenCapture.Core.Ui;
using System.Text.RegularExpressions;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Ocr;

/// <summary>v0.16 自动打码识别的敏感信息类别（全部本地正则，不联网）。</summary>
public enum SensitiveKind
{
    Phone,
    IdCard,
    Email,
    BankCard,
}

/// <summary>一条命中的敏感信息：LineIndex 为行下标，Start/Length 为行文本（包含 OCR 词间空格）中的字符区间。</summary>
public sealed record SensitiveMatch(SensitiveKind Kind, int LineIndex, int Start, int Length, string Text);

/// <summary>界面提示与日志使用的中文类别名/固定统计顺序（手机号、身份证号、邮箱、银行卡号）。</summary>
public static class SensitiveKinds
{
    public static readonly IReadOnlyList<SensitiveKind> DisplayOrder = Array.AsReadOnly(new[]
    {
        SensitiveKind.Phone,
        SensitiveKind.IdCard,
        SensitiveKind.Email,
        SensitiveKind.BankCard,
    });

    public static string ToDisplayName(SensitiveKind kind) => kind switch
    {
        SensitiveKind.Phone => Loc.T("手机号"),
        SensitiveKind.IdCard => Loc.T("身份证号"),
        SensitiveKind.Email => Loc.T("邮箱"),
        SensitiveKind.BankCard => Loc.T("银行卡号"),
        _ => Loc.T("敏感信息"),
    };
}

/// <summary>
/// 本地敏感信息检测（v0.16）：对 OCR 行文本识别手机号、18 位身份证号、电子邮箱、银行卡号。
/// 规则：
/// - 手机号：1[3-9] 开头共 11 位数字，允许空格/短横线分组（如 138 0013 8000、138-0013-8000）；
/// - 身份证号：18 位（前 17 位数字 + 末位数字或 X/x），第 7–14 位须为有效出生日期（1900–2099）；
///   允许数字组之间出现空格/短横线（OCR 常见分组）；纯 18 位无 X 但日期非法者归为银行卡号；
/// - 电子邮箱：local@domain.tld，允许 @、. 两侧出现 OCR 空格；
/// - 银行卡号：16–19 位数字，允许空格/短横线分组（如 6222 0212 3456 7890）；
/// - 边界：数字串必须与前后字母数字隔离，长度不符（10/12 位数字、17/20 位数字等）不匹配，也不会从更长数字串中截取子串；
/// - 重叠时优先级：邮箱 > 身份证号（仅合法日期结构）> 手机号 > 银行卡号；检测结果按出现位置排序。
/// </summary>
public static class SensitiveDataDetector
{
    public const string PhoneKindsDisplay = "手机号 / 身份证号 / 邮箱 / 银行卡号";

    private static readonly Regex EmailRegex = new(
        @"(?<![A-Za-z0-9._%+\-])[A-Za-z0-9._%+\-]+[ \t]*@[ \t]*[A-Za-z0-9\-]+(?:[ \t]*\.[ \t]*[A-Za-z0-9\-]+)*[ \t]*\.[ \t]*[A-Za-z]{2,}(?![A-Za-z0-9\-])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>检测单行文本中的敏感信息（按出现位置排序）。</summary>
    public static IReadOnlyList<SensitiveMatch> DetectLine(string? lineText, int lineIndex = 0)
    {
        if (string.IsNullOrEmpty(lineText))
        {
            return Array.Empty<SensitiveMatch>();
        }

        var found = new List<SensitiveMatch>();
        var emailSpans = new List<(int Start, int Length)>();

        foreach (Match email in EmailRegex.Matches(lineText))
        {
            if (!email.Success || email.Length == 0)
            {
                continue;
            }

            // 去掉尾部可能的空白/标点（正则已保证以字母结尾，通常无需处理）。
            string text = email.Value.TrimEnd('.');
            if (text.Length == 0)
            {
                continue;
            }

            found.Add(new SensitiveMatch(SensitiveKind.Email, lineIndex, email.Index, email.Length, text));
            emailSpans.Add((email.Index, email.Length));
        }

        int i = 0;
        while (i < lineText.Length)
        {
            if (!IsAsciiDigit(lineText[i]))
            {
                i++;
                continue;
            }

            if (!IsLeftBoundary(lineText, i))
            {
                i++;
                continue;
            }

            int start = i;
            var digits = new StringBuilder();
            int j = i;
            bool endsWithX = false;
            while (j < lineText.Length)
            {
                char c = lineText[j];
                if (IsAsciiDigit(c))
                {
                    digits.Append(c);
                    j++;
                    continue;
                }

                if ((c == ' ' || c == '-' || c == '\t') && j + 1 < lineText.Length && IsAsciiDigit(lineText[j + 1]))
                {
                    // 仅允许单个分隔符；连续两个分隔符（如宽空格）不合并，避免跨列误匹配。
                    if (j > start && (lineText[j - 1] == ' ' || lineText[j - 1] == '-' || lineText[j - 1] == '\t'))
                    {
                        break;
                    }

                    j++;
                    continue;
                }

                break;
            }

            if (j < lineText.Length && (lineText[j] == 'X' || lineText[j] == 'x') && IsRightBoundary(lineText, j + 1))
            {
                endsWithX = true;
                j++;
            }

            // 右边界：紧跟字母/数字/连续分隔后的数字说明这是更长标识符的一部分，整段跳过。
            if (j < lineText.Length && IsAsciiAlnum(lineText[j]))
            {
                i = j + 1;
                continue;
            }

            if (OverlapsAny(emailSpans, start, j - start))
            {
                i = j;
                continue;
            }

            string normalized = digits.ToString() + (endsWithX ? "X" : string.Empty);
            SensitiveKind? kind = Classify(normalized, endsWithX);
            if (kind is SensitiveKind value)
            {
                found.Add(new SensitiveMatch(value, lineIndex, start, j - start, lineText.Substring(start, j - start).Trim()));
            }

            i = j;
        }

        found.Sort(static (a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.Length.CompareTo(b.Length));
        return found;
    }

    private static SensitiveKind? Classify(string normalized, bool endsWithX)
    {
        if (endsWithX)
        {
            return normalized.Length == 18 && IsChineseIdCard(normalized) ? SensitiveKind.IdCard : null;
        }

        int length = normalized.Length;
        if (length == 11 && normalized[0] == '1' && normalized[1] >= '3' && normalized[1] <= '9')
        {
            return SensitiveKind.Phone;
        }

        if (length == 18 && IsChineseIdCard(normalized))
        {
            return SensitiveKind.IdCard;
        }

        if (length is >= 16 and <= 19)
        {
            return SensitiveKind.BankCard;
        }

        return null;
    }

    /// <summary>18 位中国大陆身份证号结构校验：6 位地区码（首位 1–8）+ 8 位有效出生日期 + 3 位顺序码 + 校验位（数字/X）。</summary>
    public static bool IsChineseIdCard(string? value)
    {
        if (value is null || value.Length != 18)
        {
            return false;
        }

        for (int k = 0; k < 17; k++)
        {
            if (!IsAsciiDigit(value[k]))
            {
                return false;
            }
        }

        char last = value[17];
        if (!IsAsciiDigit(last) && last != 'X' && last != 'x')
        {
            return false;
        }

        if (value[0] < '1' || value[0] > '8')
        {
            return false;
        }

        int year = (value[6] - '0') * 1000 + (value[7] - '0') * 100 + (value[8] - '0') * 10 + (value[9] - '0');
        int month = (value[10] - '0') * 10 + (value[11] - '0');
        int day = (value[12] - '0') * 10 + (value[13] - '0');
        if (year < 1900 || year > 2099 || month < 1 || month > 12)
        {
            return false;
        }

        return day >= 1 && day <= DaysInMonth(year, month);
    }

    private static int DaysInMonth(int year, int month) => month switch
    {
        1 or 3 or 5 or 7 or 8 or 10 or 12 => 31,
        4 or 6 or 9 or 11 => 30,
        2 => (year % 4 == 0 && year % 100 != 0) || year % 400 == 0 ? 29 : 28,
        _ => 0,
    };

    private static bool IsLeftBoundary(string text, int index)
    {
        if (index <= 0)
        {
            return true;
        }

        char prev = text[index - 1];
        return !IsAsciiAlnum(prev);
    }

    private static bool IsRightBoundary(string text, int index) => index >= text.Length || !IsAsciiAlnum(text[index]);

    private static bool OverlapsAny(List<(int Start, int Length)> spans, int start, int length)
    {
        int end = start + length;
        foreach ((int s, int l) in spans)
        {
            if (start < s + l && s < end)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAsciiDigit(char c) => c is >= '0' and <= '9';

    private static bool IsAsciiAlnum(char c) => c is >= '0' and <= '9' or >= 'a' and <= 'z' or >= 'A' and <= 'Z';
}

/// <summary>OCR 行内映射后的词：Text 为行列文本中的子串，Start/Length 为其在行文本中的字符区间，Rect 为选区原图坐标。</summary>
public sealed record OcrMappedWord(string Text, int Start, int Length, OcrRect Rect);

/// <summary>带词字符区间的 OCR 行（由 OcrLineComposer 同一空格规则生成，保证与行文本一致）。</summary>
public sealed record OcrMappedLine(string Text, IReadOnlyList<OcrMappedWord> Words, OcrRect LineRect);

/// <summary>自动打码命中的区域：Bounds 为全局物理像素（已映射并外扩，且夹紧在选区内）。</summary>
public sealed record AutoRedactRegion(SensitiveKind Kind, PixelRect Bounds, string Text);

public sealed record AutoRedactPlan(IReadOnlyList<AutoRedactRegion> Regions)
{
    public int Count => Regions.Count;

    public IReadOnlyDictionary<SensitiveKind, int> CountByKind()
    {
        var counts = new Dictionary<SensitiveKind, int>();
        foreach (SensitiveKind kind in SensitiveKinds.DisplayOrder)
        {
            int n = Regions.Count(region => region.Kind == kind);
            if (n > 0)
            {
                counts[kind] = n;
            }
        }

        return counts;
    }

    /// <summary>固定格式摘要，如「已自动打码 3 处：手机号 ×1、邮箱 ×2」。</summary>
    public string FormatSummary()
    {
        if (Regions.Count == 0)
        {
            return string.Empty;
        }

        IReadOnlyDictionary<SensitiveKind, int> counts = CountByKind();
        string detail = string.Join(Loc.P("、", ", "), SensitiveKinds.DisplayOrder
            .Where(counts.ContainsKey)
            .Select(kind => $"{SensitiveKinds.ToDisplayName(kind)} ×{counts[kind]}"));
        return Loc.F($"已自动打码 {Regions.Count} 处：{detail}");
    }

    public static AutoRedactPlan Empty { get; } = new(Array.Empty<AutoRedactRegion>());
}

/// <summary>
/// 自动打码规划纯逻辑（v0.16）：
/// 1) 对每行映射文本运行 SensitiveDataDetector；
/// 2) 把命中字符区间与词的字符区间求交，取覆盖词框并集（词框无效/缺失时回退行框）；
/// 3) 映射回全局物理像素（selectionOrigin + 相对选区坐标），按 expandPx（默认 3 物理像素）外扩并夹紧在选区边界内。
/// </summary>
public static class AutoRedactPlanner
{
    public const int DefaultExpandPx = 3;

    public static AutoRedactPlan Plan(IReadOnlyList<OcrMappedLine> lines, PixelRect selectionBounds, int expandPx = DefaultExpandPx)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (expandPx < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(expandPx), "外扩像素不能为负。");
        }

        if (selectionBounds.Width <= 0 || selectionBounds.Height <= 0)
        {
            return AutoRedactPlan.Empty;
        }

        var regions = new List<AutoRedactRegion>();
        for (int lineIndex = 0; lineIndex < lines.Count; lineIndex++)
        {
            OcrMappedLine line = lines[lineIndex];
            if (line is null || string.IsNullOrEmpty(line.Text))
            {
                continue;
            }

            IReadOnlyList<SensitiveMatch> matches = SensitiveDataDetector.DetectLine(line.Text, lineIndex);
            foreach (SensitiveMatch match in matches)
            {
                PixelRect? relative = ResolveRelativeBounds(line, match.Start, match.Length);
                if (relative is not PixelRect rel || rel.Width <= 0 || rel.Height <= 0)
                {
                    continue;
                }

                PixelRect global = ToGlobalExpanded(rel, selectionBounds, expandPx);
                if (global.Width > 0 && global.Height > 0)
                {
                    regions.Add(new AutoRedactRegion(match.Kind, global, match.Text));
                }
            }
        }

        return regions.Count == 0 ? AutoRedactPlan.Empty : new AutoRedactPlan(regions.AsReadOnly());
    }

    /// <summary>求命中子串覆盖的 OCR 词框并集（相对选区坐标）；无有效词框时回退行框；都无效返回 null。</summary>
    public static PixelRect? ResolveRelativeBounds(OcrMappedLine line, int matchStart, int matchLength)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (matchLength <= 0)
        {
            return null;
        }

        int matchEnd = matchStart + matchLength;
        double minX = double.PositiveInfinity, minY = double.PositiveInfinity;
        double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
        bool hasWord = false;
        if (line.Words is not null)
        {
            foreach (OcrMappedWord word in line.Words)
            {
                if (word is null || word.Length <= 0)
                {
                    continue;
                }

                int wordStart = word.Start;
                int wordEnd = word.Start + word.Length;
                if (wordStart >= matchEnd || wordEnd <= matchStart)
                {
                    continue;
                }

                if (!IsValidRect(word.Rect))
                {
                    continue;
                }

                minX = Math.Min(minX, word.Rect.X);
                minY = Math.Min(minY, word.Rect.Y);
                maxX = Math.Max(maxX, word.Rect.X + word.Rect.Width);
                maxY = Math.Max(maxY, word.Rect.Y + word.Rect.Height);
                hasWord = true;
            }
        }

        if (hasWord)
        {
            return ToPixelRect(minX, minY, maxX, maxY);
        }

        // 词框不可用（或命中区间未覆盖到任何词）：按行框兜底。
        if (IsValidRect(line.LineRect))
        {
            return ToPixelRect(line.LineRect.X, line.LineRect.Y, line.LineRect.X + line.LineRect.Width, line.LineRect.Y + line.LineRect.Height);
        }

        return null;
    }

    /// <summary>把相对选区的矩形映射为全局物理像素并外扩 expandPx，再夹紧在选区范围内。</summary>
    public static PixelRect ToGlobalExpanded(PixelRect relative, PixelRect selectionBounds, int expandPx)
    {
        int left = selectionBounds.X + relative.X - expandPx;
        int top = selectionBounds.Y + relative.Y - expandPx;
        int right = selectionBounds.X + relative.X + relative.Width + expandPx;
        int bottom = selectionBounds.Y + relative.Y + relative.Height + expandPx;
        left = Math.Clamp(left, selectionBounds.Left, selectionBounds.Right);
        top = Math.Clamp(top, selectionBounds.Top, selectionBounds.Bottom);
        right = Math.Clamp(right, selectionBounds.Left, selectionBounds.Right);
        bottom = Math.Clamp(bottom, selectionBounds.Top, selectionBounds.Bottom);
        return PixelRect.FromLtrb(left, top, right, bottom);
    }

    public static bool IsValidRect(OcrRect rect) =>
        !double.IsNaN(rect.X) && !double.IsNaN(rect.Y) && !double.IsNaN(rect.Width) && !double.IsNaN(rect.Height)
        && !double.IsInfinity(rect.X) && !double.IsInfinity(rect.Y) && !double.IsInfinity(rect.Width) && !double.IsInfinity(rect.Height)
        && rect.Width > 0.5 && rect.Height > 0.5;

    private static PixelRect ToPixelRect(double minX, double minY, double maxX, double maxY)
    {
        int left = (int)Math.Floor(minX);
        int top = (int)Math.Floor(minY);
        int right = (int)Math.Ceiling(maxX);
        int bottom = (int)Math.Ceiling(maxY);
        return PixelRect.FromLtrb(left, top, right, bottom);
    }
}
