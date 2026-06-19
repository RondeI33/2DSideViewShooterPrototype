using SkiaSharp;

namespace SpriteSheetSlicer;

public static class CleanupProcessor
{
    public static SKBitmap Apply(SKBitmap source, CleanupSettings settings)
    {
        SKBitmap result = ImageBitmapConverter.CloneBitmap(source);
        ApplyInPlace(result, settings);
        return result;
    }

    public static void ApplyInPlace(SKBitmap image, CleanupSettings settings)
    {
        if (!settings.Enabled)
        {
            return;
        }

        ApplyColorToAlpha(image, settings);

        if (settings.Despeckle && settings.DespecklePasses > 0)
        {
            ApplyAlphaCleanup(image, Math.Clamp(settings.DespecklePasses, 1, 3));
        }
    }

    private static void ApplyColorToAlpha(SKBitmap image, CleanupSettings settings)
    {
        int transparentThreshold = Math.Clamp(settings.Tolerance, 0, 255);
        int opacityThreshold = Math.Clamp(transparentThreshold + Math.Clamp(settings.EdgeSoftness, 0, 255), 0, 255);
        bool hardCut = opacityThreshold <= transparentThreshold;
        byte backgroundR = settings.BackgroundR;
        byte backgroundG = settings.BackgroundG;
        byte backgroundB = settings.BackgroundB;

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                SKColor pixel = image.GetPixel(x, y);
                if (pixel.Alpha == 0)
                {
                    continue;
                }

                int distance = Math.Max(
                    Math.Max(Math.Abs(pixel.Red - backgroundR), Math.Abs(pixel.Green - backgroundG)),
                    Math.Abs(pixel.Blue - backgroundB));

                double opacityFactor;
                if (distance <= transparentThreshold)
                {
                    opacityFactor = 0.0;
                }
                else if (hardCut || distance >= opacityThreshold)
                {
                    opacityFactor = 1.0;
                }
                else
                {
                    double t = (distance - transparentThreshold) / (double)(opacityThreshold - transparentThreshold);
                    opacityFactor = SmoothStep(t);
                }

                if (opacityFactor <= 0.0)
                {
                    image.SetPixel(x, y, new SKColor(pixel.Red, pixel.Green, pixel.Blue, 0));
                    continue;
                }

                if (opacityFactor < 1.0)
                {
                    byte red = RemoveBackgroundContribution(pixel.Red, backgroundR, opacityFactor);
                    byte green = RemoveBackgroundContribution(pixel.Green, backgroundG, opacityFactor);
                    byte blue = RemoveBackgroundContribution(pixel.Blue, backgroundB, opacityFactor);
                    byte alpha = ClampToByte(pixel.Alpha * opacityFactor);
                    image.SetPixel(x, y, new SKColor(red, green, blue, alpha));
                }
            }
        }
    }

    private static double SmoothStep(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }

    private static byte RemoveBackgroundContribution(byte observed, byte background, double alpha)
    {
        double value = (observed - ((1.0 - alpha) * background)) / alpha;
        return ClampToByte(value);
    }

    private static byte ClampToByte(double value)
    {
        return (byte)Math.Clamp((int)Math.Round(value), 0, 255);
    }

    private static void ApplyAlphaCleanup(SKBitmap image, int passes)
    {
        int width = image.Width;
        int height = image.Height;
        if (width < 3 || height < 3)
        {
            return;
        }

        for (int pass = 0; pass < passes; pass++)
        {
            byte[] alpha = new byte[width * height];
            for (int y = 0; y < height; y++)
            {
                int offset = y * width;
                for (int x = 0; x < width; x++)
                {
                    alpha[offset + x] = image.GetPixel(x, y).Alpha;
                }
            }

            byte[] cleaned = (byte[])alpha.Clone();
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    int index = y * width + x;
                    byte current = alpha[index];
                    int solidNeighbors = 0;
                    int visibleNeighbors = 0;
                    int solidAlphaSum = 0;

                    for (int ny = y - 1; ny <= y + 1; ny++)
                    {
                        for (int nx = x - 1; nx <= x + 1; nx++)
                        {
                            if (nx == x && ny == y)
                            {
                                continue;
                            }

                            byte neighborAlpha = alpha[ny * width + nx];
                            if (neighborAlpha > 0)
                            {
                                visibleNeighbors++;
                            }

                            if (neighborAlpha >= 48)
                            {
                                solidNeighbors++;
                                solidAlphaSum += neighborAlpha;
                            }
                        }
                    }

                    if (current > 0 && current < 112 && solidNeighbors <= 1)
                    {
                        cleaned[index] = 0;
                    }
                    else if (current > 0 && visibleNeighbors <= 1)
                    {
                        cleaned[index] = 0;
                    }
                    else if (current < 24 && solidNeighbors >= 7)
                    {
                        cleaned[index] = (byte)Math.Clamp(solidAlphaSum / solidNeighbors, 0, 255);
                    }
                }
            }

            for (int y = 0; y < height; y++)
            {
                int offset = y * width;
                for (int x = 0; x < width; x++)
                {
                    SKColor pixel = image.GetPixel(x, y);
                    image.SetPixel(x, y, new SKColor(pixel.Red, pixel.Green, pixel.Blue, cleaned[offset + x]));
                }
            }
        }
    }
}
