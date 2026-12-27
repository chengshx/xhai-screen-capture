using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Rendering;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Output;

/// <summary>
/// 最终输出合成：从冻结原图裁剪选区（物理像素 1:1，不缩放），叠加标注。
/// 输出位图 DPI 固定为 96，像素尺寸严格等于选区物理像素宽高。
/// </summary>
public static class ExportComposer
{
    public static BitmapSource Compose(
        BitmapSource sourceBitmap,
        PixelRect sourceBounds,
        PixelRect selection,
        IReadOnlyList<Annotation> annotations,
        double renderScale,
        Func<int, BitmapSource>? pixelatedBitmapProvider = null)
    {
        ArgumentNullException.ThrowIfNull(sourceBitmap);
        ArgumentNullException.ThrowIfNull(annotations);

        if (selection.Width <= 0 || selection.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(selection), "选区尺寸必须大于 0。");
        }

        if (selection.Left < sourceBounds.Left || selection.Top < sourceBounds.Top ||
            selection.Right > sourceBounds.Right || selection.Bottom > sourceBounds.Bottom)
        {
            throw new ArgumentOutOfRangeException(nameof(selection), "选区超出了冻结原图所在显示器范围。");
        }

        if (renderScale <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(renderScale), "缩放比例必须大于 0。");
        }

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);

        using (DrawingContext dc = visual.RenderOpen())
        {
            // 统一在“全局物理坐标”中绘制：先平移使选区左上角落在输出 (0,0)，
            // 再裁剪到选区（平移后即输出位图范围）。原图与标注一起平移/裁剪，
            // 因此输出像素尺寸严格等于选区物理像素，超出选区的标注被裁掉。
            dc.PushTransform(new TranslateTransform(-selection.X, -selection.Y));
            dc.PushClip(new RectangleGeometry(new Rect(selection.X, selection.Y, selection.Width, selection.Height)));
            dc.DrawImage(sourceBitmap, new Rect(sourceBounds.X, sourceBounds.Y, sourceBounds.Width, sourceBounds.Height));
            foreach (Annotation annotation in annotations)
            {
                AnnotationRenderer.DrawOne(dc, annotation, renderScale, pixelatedBitmapProvider, sourceBounds);
            }

            dc.Pop();
            dc.Pop();
        }

        var target = new RenderTargetBitmap(selection.Width, selection.Height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        target.Freeze();
        return target;
    }
}
