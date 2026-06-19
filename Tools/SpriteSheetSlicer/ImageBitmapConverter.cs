using SkiaSharp;

namespace SpriteSheetSlicer;

public static class ImageBitmapConverter
{
    public static Bitmap ToBitmap(SKBitmap bitmap)
    {
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
        using MemoryStream stream = new(data.ToArray());
        using Bitmap temporary = new(stream);
        return new Bitmap(temporary);
    }

    public static void SavePng(SKBitmap bitmap, string path)
    {
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
        using FileStream stream = File.Open(path, FileMode.Create, FileAccess.Write, FileShare.None);
        data.SaveTo(stream);
    }

    public static SKBitmap CloneBitmap(SKBitmap source)
    {
        SKImageInfo info = new(source.Width, source.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        SKBitmap clone = new(info);
        using SKCanvas canvas = new(clone);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(source, 0, 0);
        canvas.Flush();
        return clone;
    }

    public static SKBitmap CropBitmap(SKBitmap source, Rectangle rectangle)
    {
        SKImageInfo info = new(rectangle.Width, rectangle.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        SKBitmap crop = new(info);
        using SKCanvas canvas = new(crop);
        canvas.Clear(SKColors.Transparent);

        SKRect sourceRect = new(rectangle.Left, rectangle.Top, rectangle.Right, rectangle.Bottom);
        SKRect destinationRect = new(0, 0, rectangle.Width, rectangle.Height);
        using SKPaint paint = new()
        {
            IsAntialias = false
        };
        canvas.DrawBitmap(source, sourceRect, destinationRect, paint);
        canvas.Flush();

        return crop;
    }
}
