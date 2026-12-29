using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Rendering;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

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
        Func<int, BitmapSource>? pixelatedBitmapProvider = null,
        IReadOnlyList<PixelPoint>? polygonVertices = null,
        Func<MosaicStyle, int, BitmapSource>? mosaicBitmapProvider = null)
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

        Geometry? polygonClip = null;
        if (polygonVertices is not null)
        {
            if (!PolygonGeometry.IsValidPolygon(polygonVertices))
            {
                throw new ArgumentException("多边形无效（至少 3 个非退化顶点）。", nameof(polygonVertices));
            }

            var stream = new StreamGeometry();
            using (StreamGeometryContext ctx = stream.Open())
            {
                ctx.BeginFigure(new Point(polygonVertices[0].X, polygonVertices[0].Y), isFilled: true, isClosed: true);
                for (int i = 1; i < polygonVertices.Count; i++)
                {
                    ctx.LineTo(new Point(polygonVertices[i].X, polygonVertices[i].Y), isStroked: true, isSmoothJoin: false);
                }
            }

            stream.Freeze();
            polygonClip = stream;
        }

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);

        using (DrawingContext dc = visual.RenderOpen())
        {
            // 统一在“全局物理坐标”中绘制：先平移使选区左上角落在输出 (0,0)，
            // 再裁剪到选区（多边形选区额外裁剪到多边形形状）。原图与标注一起平移/裁剪，
            // 因此输出像素尺寸严格等于选区外接矩形物理像素，多边形外区域保持透明（alpha=0）。
            dc.PushTransform(new TranslateTransform(-selection.X, -selection.Y));
            dc.PushClip(new RectangleGeometry(new Rect(selection.X, selection.Y, selection.Width, selection.Height)));
            if (polygonClip is not null)
            {
                dc.PushClip(polygonClip);
            }

            dc.DrawImage(sourceBitmap, new Rect(sourceBounds.X, sourceBounds.Y, sourceBounds.Width, sourceBounds.Height));
            foreach (Annotation annotation in annotations)
            {
                AnnotationRenderer.DrawOne(dc, annotation, renderScale, pixelatedBitmapProvider, sourceBounds, mosaicBitmapProvider);
            }

            if (polygonClip is not null)
            {
                dc.Pop();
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
