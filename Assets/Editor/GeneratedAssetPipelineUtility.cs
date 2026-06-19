#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class GeneratedAssetPipelineUtility
{
    private const string SourceRoot = "Assets/GeneratedPreview/Source";
    private const string ProcessedRoot = "Assets/GeneratedPreview/Processed";
    private const int StrictTolerance = 78;
    private const int SoftTolerance = 128;
    private const int FeatherPixels = 2;
    private static readonly Color32 DefaultColorKey = new Color32(235, 18, 224, 255);

    private struct SheetConfig
    {
        public readonly string RelativePath;
        public readonly int Columns;
        public readonly int Rows;
        public readonly int FrameCount;
        public readonly bool GridSlice;
        public readonly int PixelsPerUnit;
        public readonly Vector2 Pivot;

        public SheetConfig(string relativePath, int columns, int rows, int frameCount, bool gridSlice, int pixelsPerUnit, Vector2 pivot)
        {
            RelativePath = relativePath;
            Columns = columns;
            Rows = rows;
            FrameCount = frameCount;
            GridSlice = gridSlice;
            PixelsPerUnit = pixelsPerUnit;
            Pivot = pivot;
        }
    }

    private static readonly SheetConfig[] Sheets =
    {
        new SheetConfig("Boss/Boss_AbstractMeatMachine_Sheet.png", 6, 4, 24, true, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("Enemies/Enemy_FlyingBlob_Sheet.png", 6, 4, 24, true, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("Enemies/Enemy_GroundGoober_Sheet.png", 6, 4, 24, true, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("Environment/Environment_TilesProps_Sheet.png", 0, 0, 0, false, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("Gore/Gore_BloodMeatSplats_Sheet.png", 6, 4, 24, true, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("Player/Player_AimShoot_Sheet.png", 6, 4, 24, true, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("Player/Player_CoreLocomotion_IdleWave_RunJumpCrouch_Sheet.png", 6, 4, 24, true, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("Player/Player_SpecialStates_GroundPound_BallDeath_Sheet.png", 6, 4, 24, true, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("Projectiles/Projectiles_PlayerEnemyBoss_CleanVFX_Sheet.png", 6, 4, 24, true, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("UI/UI_HUDMenuComponents_Sheet.png", 0, 0, 0, false, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("UpgradeIcons/UpgradeIcons_All_AlternateSheet.png", 8, 4, 32, true, 100, new Vector2(0.5f, 0.5f)),
        new SheetConfig("UpgradeIcons/UpgradeIcons_All_PreferredStrict9Theme_Sheet.png", 9, 4, 36, true, 100, new Vector2(0.5f, 0.5f)),
    };

    [MenuItem("Tools/Generated Assets/Rebuild Processed Sprite Sheets")]
    public static void RebuildProcessedSpriteSheets()
    {
        foreach (SheetConfig sheet in Sheets)
        {
            RebuildProcessedSheet(sheet);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Generated asset pipeline rebuilt processed sprite sheets and import settings.");
    }

    [MenuItem("Tools/Generated Assets/Reapply Processed Sprite Import Settings")]
    public static void ReapplyImportSettings()
    {
        foreach (SheetConfig sheet in Sheets)
        {
            string processedPath = CombineAssetPath(ProcessedRoot, sheet.RelativePath);
            ApplyImportSettings(processedPath, sheet);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Generated asset pipeline reapplied processed sprite import settings.");
    }

    private static void RebuildProcessedSheet(SheetConfig sheet)
    {
        string sourcePath = CombineAssetPath(SourceRoot, sheet.RelativePath);
        string processedPath = CombineAssetPath(ProcessedRoot, sheet.RelativePath);
        string sourceAbsolutePath = AssetPathToAbsolutePath(sourcePath);
        string processedAbsolutePath = AssetPathToAbsolutePath(processedPath);

        if (!File.Exists(sourceAbsolutePath))
        {
            Debug.LogWarning($"Generated asset source missing: {sourcePath}");
            return;
        }

        byte[] sourceBytes = File.ReadAllBytes(sourceAbsolutePath);
        Texture2D sourceTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(sourceTexture, sourceBytes, false))
        {
            UnityEngine.Object.DestroyImmediate(sourceTexture);
            Debug.LogWarning($"Generated asset source could not be decoded: {sourcePath}");
            return;
        }

        Color32[] pixels = sourceTexture.GetPixels32();
        Color32[] cleanedPixels = HasUsefulAlpha(pixels)
            ? CleanTransparentPixelColors(pixels)
            : RemoveConnectedChromaKey(pixels, sourceTexture.width, sourceTexture.height, EstimateBorderColor(pixels, sourceTexture.width, sourceTexture.height));

        Texture2D cleanedTexture = new Texture2D(sourceTexture.width, sourceTexture.height, TextureFormat.RGBA32, false);
        cleanedTexture.SetPixels32(cleanedPixels);
        cleanedTexture.Apply(false, false);

        Directory.CreateDirectory(Path.GetDirectoryName(processedAbsolutePath));
        File.WriteAllBytes(processedAbsolutePath, ImageConversion.EncodeToPNG(cleanedTexture));

        UnityEngine.Object.DestroyImmediate(sourceTexture);
        UnityEngine.Object.DestroyImmediate(cleanedTexture);

        AssetDatabase.ImportAsset(processedPath, ImportAssetOptions.ForceUpdate);
        ApplyImportSettings(processedPath, sheet);
    }

    private static Color32[] CleanTransparentPixelColors(Color32[] pixels)
    {
        Color32[] output = new Color32[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 c = pixels[i];
            if (c.a == 0)
            {
                c.r = 0;
                c.g = 0;
                c.b = 0;
            }
            output[i] = c;
        }
        return output;
    }

    private static Color32[] RemoveConnectedChromaKey(Color32[] pixels, int width, int height, Color32 key)
    {
        bool[] background = FloodConnectedKeyPixels(pixels, width, height, key, StrictTolerance, false);
        bool[] feather = ExpandMask(background, width, height, FeatherPixels);
        Color32[] output = new Color32[pixels.Length];

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 c = pixels[i];
            if (background[i])
            {
                output[i] = new Color32(0, 0, 0, 0);
                continue;
            }

            if (feather[i] && IsKeyCandidate(c, key, SoftTolerance, true))
            {
                float distance = ColorDistance(c, key);
                float alpha = Mathf.InverseLerp(StrictTolerance, SoftTolerance, distance);
                byte newAlpha = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, c.a);
                if (newAlpha <= 12)
                {
                    output[i] = new Color32(0, 0, 0, 0);
                    continue;
                }

                c = Unmatte(c, key, newAlpha / 255f);
                c.a = newAlpha;
            }

            output[i] = c;
        }

        return output;
    }

    private static bool[] FloodConnectedKeyPixels(Color32[] pixels, int width, int height, Color32 key, int tolerance, bool loose)
    {
        bool[] visited = new bool[pixels.Length];
        bool[] background = new bool[pixels.Length];
        Queue<int> queue = new Queue<int>();

        for (int x = 0; x < width; x++)
        {
            TrySeed(x, 0);
            TrySeed(x, height - 1);
        }

        for (int y = 0; y < height; y++)
        {
            TrySeed(0, y);
            TrySeed(width - 1, y);
        }

        while (queue.Count > 0)
        {
            int index = queue.Dequeue();
            int x = index % width;
            int y = index / width;
            TryVisit(x - 1, y);
            TryVisit(x + 1, y);
            TryVisit(x, y - 1);
            TryVisit(x, y + 1);
        }

        return background;

        void TrySeed(int x, int y)
        {
            int index = y * width + x;
            if (visited[index] || !IsKeyCandidate(pixels[index], key, tolerance, loose))
            {
                return;
            }

            visited[index] = true;
            background[index] = true;
            queue.Enqueue(index);
        }

        void TryVisit(int x, int y)
        {
            if (x < 0 || x >= width || y < 0 || y >= height)
            {
                return;
            }

            int index = y * width + x;
            if (visited[index] || !IsKeyCandidate(pixels[index], key, tolerance, loose))
            {
                return;
            }

            visited[index] = true;
            background[index] = true;
            queue.Enqueue(index);
        }
    }

    private static bool[] ExpandMask(bool[] mask, int width, int height, int pixels)
    {
        bool[] expanded = (bool[])mask.Clone();
        for (int pass = 0; pass < pixels; pass++)
        {
            bool[] next = (bool[])expanded.Clone();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    if (expanded[index])
                    {
                        continue;
                    }

                    if (HasExpandedNeighbor(expanded, width, height, x, y))
                    {
                        next[index] = true;
                    }
                }
            }
            expanded = next;
        }
        return expanded;
    }

    private static bool HasExpandedNeighbor(bool[] mask, int width, int height, int x, int y)
    {
        for (int yy = y - 1; yy <= y + 1; yy++)
        {
            if (yy < 0 || yy >= height)
            {
                continue;
            }

            for (int xx = x - 1; xx <= x + 1; xx++)
            {
                if (xx < 0 || xx >= width || (xx == x && yy == y))
                {
                    continue;
                }

                if (mask[yy * width + xx])
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsKeyCandidate(Color32 c, Color32 key, int tolerance, bool loose)
    {
        if (c.a == 0)
        {
            return true;
        }

        if (ColorDistance(c, key) <= tolerance)
        {
            return true;
        }

        int minMagenta = Math.Min(c.r, c.b);
        int magentaBias = minMagenta - c.g;
        bool purpleLike = c.r >= 145 && c.b >= 145 && c.g <= 145 && magentaBias >= 48 && Math.Abs(c.r - c.b) <= 95;
        if (!purpleLike)
        {
            return false;
        }

        if (loose)
        {
            return ColorDistance(c, key) <= tolerance + 70 || magentaBias >= 72;
        }

        return c.g <= 95 && magentaBias >= 72;
    }

    private static Color32 Unmatte(Color32 c, Color32 key, float alpha)
    {
        if (alpha <= 0.001f)
        {
            return new Color32(0, 0, 0, 0);
        }

        float inverseAlpha = 1f - alpha;
        c.r = (byte)Mathf.Clamp(Mathf.RoundToInt((c.r - key.r * inverseAlpha) / alpha), 0, 255);
        c.g = (byte)Mathf.Clamp(Mathf.RoundToInt((c.g - key.g * inverseAlpha) / alpha), 0, 255);
        c.b = (byte)Mathf.Clamp(Mathf.RoundToInt((c.b - key.b * inverseAlpha) / alpha), 0, 255);
        return c;
    }

    private static Color32 EstimateBorderColor(Color32[] pixels, int width, int height)
    {
        List<Color32> samples = new List<Color32>();
        int strideX = Math.Max(1, width / 32);
        int strideY = Math.Max(1, height / 32);

        for (int x = 0; x < width; x += strideX)
        {
            samples.Add(pixels[x]);
            samples.Add(pixels[(height - 1) * width + x]);
        }

        for (int y = 0; y < height; y += strideY)
        {
            samples.Add(pixels[y * width]);
            samples.Add(pixels[y * width + width - 1]);
        }

        if (samples.Count == 0)
        {
            return DefaultColorKey;
        }

        samples.Sort((a, b) => Luminance(a).CompareTo(Luminance(b)));
        Color32 median = samples[samples.Count / 2];
        if (!IsKeyCandidate(median, DefaultColorKey, SoftTolerance, true))
        {
            return DefaultColorKey;
        }

        return median;
    }

    private static float Luminance(Color32 c)
    {
        return c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
    }

    private static float ColorDistance(Color32 a, Color32 b)
    {
        int dr = a.r - b.r;
        int dg = a.g - b.g;
        int db = a.b - b.b;
        return Mathf.Sqrt(dr * dr + dg * dg + db * db);
    }

    private static bool HasUsefulAlpha(Color32[] pixels)
    {
        int transparentCount = 0;
        int semiTransparentCount = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].a == 0)
            {
                transparentCount++;
            }
            else if (pixels[i].a < 255)
            {
                semiTransparentCount++;
            }
        }

        return transparentCount > pixels.Length / 100 || semiTransparentCount > pixels.Length / 200;
    }

    private static void ApplyImportSettings(string assetPath, SheetConfig sheet)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"Generated asset processed texture missing importer: {assetPath}");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = sheet.GridSlice ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = sheet.PixelsPerUnit;
        importer.spritePivot = sheet.Pivot;
        importer.maxTextureSize = 4096;

        if (sheet.GridSlice)
        {
            ApplyGridSprites(importer, assetPath, sheet);
        }
        else
        {
#pragma warning disable 0618
            importer.spritesheet = Array.Empty<SpriteMetaData>();
#pragma warning restore 0618
        }

        importer.SaveAndReimport();
    }

    private static void ApplyGridSprites(TextureImporter importer, string assetPath, SheetConfig sheet)
    {
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        float cellWidth = width / (float)sheet.Columns;
        float cellHeight = height / (float)sheet.Rows;
        int frameLimit = sheet.FrameCount > 0 ? sheet.FrameCount : sheet.Columns * sheet.Rows;
        string baseName = Path.GetFileNameWithoutExtension(assetPath);
        List<SpriteMetaData> sprites = new List<SpriteMetaData>(frameLimit);

        for (int frame = 0; frame < frameLimit; frame++)
        {
            int row = frame / sheet.Columns;
            int column = frame % sheet.Columns;
            if (row >= sheet.Rows)
            {
                break;
            }

            SpriteMetaData meta = new SpriteMetaData
            {
                name = $"{baseName}_F{frame + 1:00}_R{row + 1}_C{column + 1}",
                rect = new Rect(column * cellWidth, height - ((row + 1) * cellHeight), cellWidth, cellHeight),
                alignment = (int)SpriteAlignment.Custom,
                pivot = sheet.Pivot,
                border = Vector4.zero
            };
            sprites.Add(meta);
        }

#pragma warning disable 0618
        importer.spritesheet = sprites.ToArray();
#pragma warning restore 0618
    }

    private static string CombineAssetPath(string root, string relative)
    {
        return root.TrimEnd('/') + "/" + relative.Replace('\\', '/').TrimStart('/');
    }

    private static string AssetPathToAbsolutePath(string assetPath)
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        return Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
    }
}
#endif
