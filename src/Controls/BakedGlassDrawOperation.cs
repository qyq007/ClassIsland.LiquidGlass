using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace ClassIsland.LiquidGlass.Controls;

/// <summary>
/// 贴一张已经烘焙好的玻璃位图。折射、边光、色散、投影都已经在烘焙时算完，
/// 这里只做一次纹理放大，窗口因为时钟刷新而重绘时几乎不再消耗 CPU。
/// </summary>
internal sealed class BakedGlassDrawOperation : ICustomDrawOperation
{
    private readonly SKImage _image;

    public BakedGlassDrawOperation(Rect bounds, SKImage image)
    {
        Bounds = bounds;
        _image = image;
    }

    public Rect Bounds { get; }

    public bool HitTest(Point p) => false;

    /// <summary>
    /// 同一张烘焙位图、同一个位置就认为等价。宿主重绘（时钟跳秒、被别的窗口盖住又揭开）时
    /// Avalonia 可以据此跳过这一层的重新栅格化，只做一次场景比较。
    /// </summary>
    public bool Equals(ICustomDrawOperation? other) =>
        other is BakedGlassDrawOperation op && ReferenceEquals(op._image, _image) && op.Bounds == Bounds;

    public void Dispose()
    {
    }

    public void Render(ImmediateDrawingContext context)
    {
        if (context.TryGetFeature(typeof(ISkiaSharpApiLeaseFeature)) is not ISkiaSharpApiLeaseFeature feature)
        {
            return;
        }

        using var lease = feature.Lease();
        var canvas = lease.SkCanvas;
        if (canvas == null)
        {
            return;
        }

        using var paint = new SKPaint
        {
            IsAntialias = true,
            FilterQuality = SKFilterQuality.Medium
        };
        canvas.DrawImage(_image, new SKRect(0, 0, (float)Bounds.Width, (float)Bounds.Height), paint);
    }
}
