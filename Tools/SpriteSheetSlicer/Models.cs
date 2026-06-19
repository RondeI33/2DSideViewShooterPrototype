using System.Text.Json.Serialization;
using System.Drawing;

namespace SpriteSheetSlicer;

public sealed class SliceRect
{
    [JsonPropertyName("x")]
    public int X { get; set; }

    [JsonPropertyName("y")]
    public int Y { get; set; }

    [JsonPropertyName("width")]
    public int Width { get; set; }

    [JsonPropertyName("height")]
    public int Height { get; set; }

    public SliceRect Clone()
    {
        return new SliceRect
        {
            X = X,
            Y = Y,
            Width = Width,
            Height = Height
        };
    }

    public Rectangle ToDrawingRectangle()
    {
        return new Rectangle(X, Y, Width, Height);
    }

    public Rectangle ClampedTo(int imageWidth, int imageHeight)
    {
        int x = Math.Clamp(X, 0, Math.Max(0, imageWidth - 1));
        int y = Math.Clamp(Y, 0, Math.Max(0, imageHeight - 1));
        int width = Math.Clamp(Width, 1, Math.Max(1, imageWidth - x));
        int height = Math.Clamp(Height, 1, Math.Max(1, imageHeight - y));
        return new Rectangle(x, y, width, height);
    }
}

public sealed class CleanupSettings
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("backgroundR")]
    public byte BackgroundR { get; set; } = 128;

    [JsonPropertyName("backgroundG")]
    public byte BackgroundG { get; set; } = 64;

    [JsonPropertyName("backgroundB")]
    public byte BackgroundB { get; set; } = 192;

    [JsonPropertyName("tolerance")]
    public int Tolerance { get; set; } = 24;

    [JsonPropertyName("edgeSoftness")]
    public int EdgeSoftness { get; set; } = 72;

    [JsonPropertyName("despeckle")]
    public bool Despeckle { get; set; } = true;

    [JsonPropertyName("despecklePasses")]
    public int DespecklePasses { get; set; } = 1;

    [JsonPropertyName("previewCleanup")]
    public bool PreviewCleanup { get; set; }

    public CleanupSettings Clone()
    {
        return new CleanupSettings
        {
            Enabled = Enabled,
            BackgroundR = BackgroundR,
            BackgroundG = BackgroundG,
            BackgroundB = BackgroundB,
            Tolerance = Tolerance,
            EdgeSoftness = EdgeSoftness,
            Despeckle = Despeckle,
            DespecklePasses = DespecklePasses,
            PreviewCleanup = PreviewCleanup
        };
    }
}

public sealed class ProjectData
{
    [JsonPropertyName("imagePath")]
    public string? ImagePath { get; set; }

    [JsonPropertyName("rectangles")]
    public List<SliceRect> Rectangles { get; set; } = new();

    [JsonPropertyName("cleanup")]
    public CleanupSettings Cleanup { get; set; } = new();
}
