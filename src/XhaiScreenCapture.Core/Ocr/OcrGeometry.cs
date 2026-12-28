namespace XhaiScreenCapture.Core.Ocr;

/// <summary>OCR 缩放信息：原图按比例缩到不超过 OcrEngine.MaxImageDimension 后的目标尺寸与有效缩放比。</summary>
public readonly record struct OcrScaleInfo(int SourceWidth, int SourceHeight, int TargetWidth, int TargetHeight, double ScaleX, double ScaleY)
{
    public bool WasScaled => TargetWidth != SourceWidth || TargetHeight != SourceHeight;
}

/// <summary>OCR 结果矩形（原图物理像素坐标系，左上角 + 宽高，double 以保留缩放反算后的精度）。</summary>
public readonly record struct OcrRect(double X, double Y, double Width, double Height);

/// <summary>OCR 图像缩放与坐标映射纯逻辑：超过引擎上限时等比缩小识别，再把文字/词包围盒映射回原图坐标。</summary>
public static class OcrScale
{
    public static OcrScaleInfo Compute(int width, int height, int maxDimension)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "图像宽高必须大于 0。");
        }

        if (maxDimension <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxDimension), "最大边长必须大于 0。");
        }

        int maxSide = Math.Max(width, height);
        if (maxSide <= maxDimension)
        {
            return new OcrScaleInfo(width, height, width, height, 1.0, 1.0);
        }

        double ratio = maxDimension / (double)maxSide;
        int targetWidth = Math.Clamp((int)Math.Floor(width * ratio), 1, maxDimension);
        int targetHeight = Math.Clamp((int)Math.Floor(height * ratio), 1, maxDimension);
        return new OcrScaleInfo(
            width,
            height,
            targetWidth,
            targetHeight,
            targetWidth / (double)width,
            targetHeight / (double)height);
    }

    /// <summary>把缩放后识别出的包围盒映射回原图坐标，并夹紧在原图范围内。</summary>
    public static OcrRect MapRectToOriginal(OcrRect scaledRect, OcrScaleInfo info)
    {
        if (info.SourceWidth <= 0 || info.SourceHeight <= 0 || info.ScaleX <= 0 || info.ScaleY <= 0)
        {
            throw new ArgumentException("无效的 OCR 缩放信息。", nameof(info));
        }

        if (double.IsNaN(scaledRect.X) || double.IsNaN(scaledRect.Y) || double.IsNaN(scaledRect.Width) || double.IsNaN(scaledRect.Height))
        {
            return new OcrRect(0, 0, 0, 0);
        }

        if (scaledRect.Width <= 0 || scaledRect.Height <= 0)
        {
            return new OcrRect(0, 0, 0, 0);
        }

        double x = Math.Clamp(scaledRect.X / info.ScaleX, 0, info.SourceWidth);
        double y = Math.Clamp(scaledRect.Y / info.ScaleY, 0, info.SourceHeight);
        double w = Math.Clamp(scaledRect.Width / info.ScaleX, 0, info.SourceWidth - x);
        double h = Math.Clamp(scaledRect.Height / info.ScaleY, 0, info.SourceHeight - y);
        return new OcrRect(x, y, w, h);
    }
}

/// <summary>OCR 文本规范化：去行首尾空白、去掉行尾多余空格、丢弃空行，按行拼接。</summary>
public static class OcrText
{
    public static string NormalizeLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return string.Empty;
        }

        return line.Replace("\r", string.Empty).Replace("\n", " ").Trim();
    }

    public static string JoinLines(IEnumerable<string>? lines)
    {
        if (lines is null)
        {
            return string.Empty;
        }

        var normalized = new List<string>();
        foreach (string line in lines)
        {
            string value = NormalizeLine(line);
            if (value.Length > 0)
            {
                normalized.Add(value);
            }
        }

        return string.Join("\n", normalized);
    }
}
