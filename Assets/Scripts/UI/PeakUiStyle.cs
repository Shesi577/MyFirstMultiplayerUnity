using UnityEngine;

/// <summary>
/// The shared PEAK look: palette plus the runtime sprites every custom screen builds.
/// The reference game draws cream ink on deep navy panels, frames them with a hand drawn
/// dashed border, and uses orange ribbons with notched tails for titles and main buttons.
/// Every sprite is generated in code, so the project needs no imported art.
/// </summary>
public static class PeakUiStyle
{
    // ------------------------------------------------------------------ palette
    public static readonly Color Accent = new Color32(226, 98, 42, 255);
    public static readonly Color AccentShade = new Color32(178, 66, 24, 255);
    public static readonly Color Danger = new Color32(192, 57, 43, 255);
    public static readonly Color DangerShade = new Color32(140, 38, 30, 255);
    public static readonly Color Ink = new Color32(247, 238, 220, 255);
    public static readonly Color InkMuted = new Color32(206, 196, 178, 255);
    public static readonly Color InkOnAccent = new Color32(252, 243, 226, 255);
    public static readonly Color PanelFill = new Color32(23, 27, 58, 250);
    public static readonly Color PanelInk = new Color32(242, 227, 198, 255);

    /// <summary>Filled rounded rectangle; slicing keeps the corners sharp when it is stretched.</summary>
    public static Sprite CreateRoundedSprite(int size, int radius, Color fill, Color stroke, int strokeWidth, bool sliced)
    {
        Texture2D texture = NewTexture(size, size);
        Color32[] pixels = new Color32[size * size];
        float half = size * 0.5f;
        float innerHalf = Mathf.Max(half - radius, 0f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - half;
                float py = y + 0.5f - half;
                float dx = Mathf.Max(Mathf.Abs(px) - innerHalf, 0f);
                float dy = Mathf.Max(Mathf.Abs(py) - innerHalf, 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                float alpha = Mathf.Clamp01(0.5f - distance);

                if (alpha <= 0f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                Color color = strokeWidth > 0 && distance > -strokeWidth ? stroke : fill;
                color.a *= alpha;
                pixels[y * size + x] = color;
            }
        }

        return Build(texture, pixels, sliced, radius + 2f);
    }

    /// <summary>Rounded panel with a dashed outline, like the hand drawn frames of PEAK.</summary>
    public static Sprite CreateDashedSprite(int size, int radius, Color fill, Color stroke, int strokeWidth, int dashes, bool sliced)
    {
        Texture2D texture = NewTexture(size, size);
        Color32[] pixels = new Color32[size * size];
        float half = size * 0.5f;
        float innerHalf = Mathf.Max(half - radius, 0f);
        float cell = size / (float)Mathf.Max(1, dashes);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - half;
                float py = y + 0.5f - half;
                float dx = Mathf.Max(Mathf.Abs(px) - innerHalf, 0f);
                float dy = Mathf.Max(Mathf.Abs(py) - innerHalf, 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                float alpha = Mathf.Clamp01(0.5f - distance);

                if (alpha <= 0f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                Color color = fill;

                if (strokeWidth > 0 && distance > -strokeWidth)
                {
                    // Dash the outline: walk along the nearest edge and cut every other stretch.
                    float along = Mathf.Abs(px) > Mathf.Abs(py) ? py : px;
                    float phase = Mathf.Repeat((along + half) / cell, 1f);
                    if (phase < 0.58f) color = stroke;
                }

                color.a *= alpha;
                pixels[y * size + x] = color;
            }
        }

        return Build(texture, pixels, sliced, radius + 2f);
    }

    /// <summary>Banner with a notch cut into both ends, darker along the bottom for depth.</summary>
    public static Sprite CreateRibbonSprite(int width, int height, int notch, Color fill, Color shade)
    {
        Texture2D texture = NewTexture(width, height);
        Color32[] pixels = new Color32[width * height];
        float halfWidth = width * 0.5f;
        float halfHeight = height * 0.5f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int covered = 0;
                float sumY = 0f;

                // Four samples per pixel keep the angled tails smooth enough at screen size.
                for (int sy = 0; sy < 2; sy++)
                {
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float px = x + 0.25f + 0.5f * sx - halfWidth;
                        float py = y + 0.25f + 0.5f * sy - halfHeight;
                        float limit = halfWidth - notch * Mathf.Clamp01(1f - Mathf.Abs(py) / halfHeight);

                        if (Mathf.Abs(px) <= limit)
                        {
                            covered++;
                            sumY += py;
                        }
                    }
                }

                if (covered == 0)
                {
                    pixels[y * width + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float averageY = sumY / covered;
                Color color = averageY < -halfHeight * 0.34f ? shade : fill;
                color.a *= covered * 0.25f;
                pixels[y * width + x] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(notch + 2f, 0f, notch + 2f, 0f));
    }

    private static Texture2D NewTexture(int width, int height)
    {
        return new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
    }

    private static Sprite Build(Texture2D texture, Color32[] pixels, bool sliced, float border)
    {
        texture.SetPixels32(pixels);
        texture.Apply();

        Vector4 nineSlice = sliced ? new Vector4(border, border, border, border) : Vector4.zero;
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, nineSlice);
    }
}
