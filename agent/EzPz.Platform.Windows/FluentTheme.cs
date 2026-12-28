using System.Numerics;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace EzPz.Platform.Windows;

/// <summary>
/// The user's Windows theme as the rose needs it. Text and stroke colours are WinUI's resources of the same name;
/// colours are ARGB, and the acrylic's are RGB from 0 to 1.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed record FluentTheme(
    uint TextPrimary, uint TextDisabled, uint Divider, uint ControlFill, uint HoverFill, uint HoverFillEmpty, uint Accent,
    Vector3 Tint, float TintOpacity, float LuminosityOpacity, Vector3 Fallback,
    Vector3 Stroke, float StrokeOpacity, float ShadowOpacity, bool Transparency)
{
    private const string CurrentVersion = @"Software\Microsoft\Windows\CurrentVersion";

    // Offsets into AccentPalette, which holds the accent's shades as RGBA from Light3 down to Dark3.
    private const int AccentLight2 = 4, AccentDark1 = 16;

    public static FluentTheme Read()
    {
        using var personalize = Registry.CurrentUser.OpenSubKey($@"{CurrentVersion}\Themes\Personalize");
        bool light = personalize?.GetValue("AppsUseLightTheme") is not 0;
        bool transparency = personalize?.GetValue("EnableTransparency") is not 0;
        using var explorer = Registry.CurrentUser.OpenSubKey($@"{CurrentVersion}\Explorer\Accent");
        var palette = explorer?.GetValue("AccentPalette") as byte[];

        // The hover fills are stronger than WinUI's, since the highlight is read at a glance and not looked for.
        return light
            ? new(0xE4000000, 0x5C000000, 0x0F000000, 0x80FFFFFF, 0x14000000, 0x09000000, Shade(palette, AccentDark1, 0xFF0067C0),
                Grey(0xFC), 0, 0.85f, Grey(0xF9), Vector3.Zero, 0.10f, 0.16f, transparency)
            : new(0xFFFFFFFF, 0x5DFFFFFF, 0x15FFFFFF, 0x0FFFFFFF, 0x1FFFFFFF, 0x0FFFFFFF, Shade(palette, AccentLight2, 0xFF4CC2FF),
                Grey(0x2C), 0.15f, 0.96f, Grey(0x2C), Vector3.One, 0.12f, 0.36f, transparency);
    }

    private static Vector3 Grey(int level) => new(level / 255f);

    private static uint Shade(byte[]? palette, int at, uint fallback) =>
        palette is { Length: >= 32 }
            ? 0xFF000000 | (uint)palette[at] << 16 | (uint)palette[at + 1] << 8 | palette[at + 2]
            : fallback;
}
