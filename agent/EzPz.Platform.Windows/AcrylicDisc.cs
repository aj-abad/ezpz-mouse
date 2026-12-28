using System.Numerics;
using System.Runtime.Versioning;

namespace EzPz.Platform.Windows;

/// <summary>
/// Paints a disc of acrylic with its border and shadow. Windows' own acrylic fills a window's rectangle and can't be
/// cut to a smooth circle, so this applies the same recipe (blur, luminosity, tint, noise) to a picture of the screen.
/// </summary>
[SupportedOSPlatform("windows")]
internal static unsafe class AcrylicDisc
{
    /// <summary>
    /// The width and height of the picture of the screen, whatever the monitor's scale. The blur hides the lost
    /// detail, and the small size keeps the work short enough to do as the rose opens.
    /// </summary>
    public const int BackdropSize = 110;

    // Three box blurs of this radius come near a Gaussian of 30 DIPs, acrylic's own, at four DIPs to a pixel.
    private const int BlurRadius = 7;
    private const float NoiseOpacity = 0.02f;
    private const float ShadowDip = 28, ShadowOffsetDip = 6;

    /// <summary>Turns BGRX pixels of the screen into the acrylic's colours.</summary>
    public static Vector3[] Backdrop(uint* screen, FluentTheme theme)
    {
        var pixels = new Vector3[BackdropSize * BackdropSize];
        for (int i = 0; i < pixels.Length; i++)
        {
            uint p = screen[i];
            pixels[i] = new Vector3(p >> 16 & 0xFF, p >> 8 & 0xFF, p & 0xFF) / 255;
        }
        var scratch = new Vector3[pixels.Length];
        for (int pass = 0; pass < 3; pass++)
        {
            // Each call swaps rows and columns, so two calls blur both ways and leave the picture upright.
            BlurRows(pixels, scratch);
            BlurRows(scratch, pixels);
        }
        float target = Luminosity(theme.Tint);
        for (int i = 0; i < pixels.Length; i++)
        {
            var color = Vector3.Lerp(pixels[i], WithLuminosity(pixels[i], target), theme.LuminosityOpacity);
            pixels[i] = Vector3.Lerp(color, theme.Tint, theme.TintOpacity);
        }
        return pixels;
    }

    /// <summary>Fills a square of premultiplied BGRA pixels with the disc in its middle.</summary>
    /// <param name="backdrop">From <see cref="Backdrop"/>, or null for the theme's solid colour.</param>
    public static void Paint(uint* pixels, int size, float radius, float scale, FluentTheme theme, Vector3[]? backdrop)
    {
        float center = size / 2f, border = MathF.Max(1, scale);
        float shadow = ShadowDip * scale, offset = ShadowOffsetDip * scale;
        float step = (float)BackdropSize / size;
        uint noise = 0x9E3779B9;
        for (int row = 0; row < size; row++)
        {
            float y = row + 0.5f - center;
            for (int column = 0; column < size; column++)
            {
                float x = column + 0.5f - center;
                float distance = MathF.Sqrt(x * x + y * y);
                float cover = Math.Clamp(radius - distance + 0.5f, 0, 1);

                float dark = 0;
                if (cover < 1)
                {
                    float below = MathF.Sqrt(x * x + (y - offset) * (y - offset));
                    float fade = 1 - Math.Clamp((below - radius + shadow / 2) / (shadow * 1.5f), 0, 1);
                    dark = theme.ShadowOpacity * fade * fade;
                }

                var color = Vector3.Zero;
                if (cover > 0)
                {
                    color = theme.Fallback;
                    if (backdrop is not null)
                    {
                        noise ^= noise << 13;
                        noise ^= noise >> 17;
                        noise ^= noise << 5;
                        color = Sample(backdrop, (column + 0.5f) * step - 0.5f, (row + 0.5f) * step - 0.5f)
                            + new Vector3(((noise & 0xFF) / 255f - 0.5f) * NoiseOpacity);
                    }
                    float edge = Math.Clamp(distance - radius + border + 0.5f, 0, 1);
                    color = Vector3.Clamp(Vector3.Lerp(color, theme.Stroke, edge * theme.StrokeOpacity), Vector3.Zero, Vector3.One);
                }

                var level = color * (cover * 255) + new Vector3(0.5f);
                uint alpha = (uint)((cover + dark * (1 - cover)) * 255 + 0.5f);
                pixels[row * size + column] = alpha << 24 | (uint)level.X << 16 | (uint)level.Y << 8 | (uint)level.Z;
            }
        }
    }

    private static void BlurRows(Vector3[] from, Vector3[] to)
    {
        const int last = BackdropSize - 1;
        for (int row = 0; row < BackdropSize; row++)
        {
            int start = row * BackdropSize;
            var sum = Vector3.Zero;
            for (int i = -BlurRadius; i <= BlurRadius; i++)
                sum += from[start + Math.Clamp(i, 0, last)];
            for (int column = 0; column < BackdropSize; column++)
            {
                to[column * BackdropSize + row] = sum / (2 * BlurRadius + 1);
                sum += from[start + Math.Min(column + BlurRadius + 1, last)] - from[start + Math.Max(column - BlurRadius, 0)];
            }
        }
    }

    private static Vector3 Sample(Vector3[] pixels, float x, float y)
    {
        const int last = BackdropSize - 1;
        x = Math.Clamp(x, 0, last);
        y = Math.Clamp(y, 0, last);
        int left = (int)x, top = (int)y, right = Math.Min(left + 1, last), bottom = Math.Min(top + 1, last);
        return Vector3.Lerp(
            Vector3.Lerp(pixels[top * BackdropSize + left], pixels[top * BackdropSize + right], x - left),
            Vector3.Lerp(pixels[bottom * BackdropSize + left], pixels[bottom * BackdropSize + right], x - left),
            y - top);
    }

    private static float Luminosity(Vector3 color) => Vector3.Dot(color, new Vector3(0.3f, 0.59f, 0.11f));

    /// <summary>The luminosity blend mode: the colour's hue and saturation at another luminosity, brought back into range.</summary>
    private static Vector3 WithLuminosity(Vector3 color, float target)
    {
        color += new Vector3(target - Luminosity(color));
        float low = MathF.Min(color.X, MathF.Min(color.Y, color.Z)), high = MathF.Max(color.X, MathF.Max(color.Y, color.Z));
        var grey = new Vector3(target);
        if (low < 0)
            color = grey + (color - grey) * (target / (target - low));
        if (high > 1)
            color = grey + (color - grey) * ((1 - target) / (high - target));
        return color;
    }
}
