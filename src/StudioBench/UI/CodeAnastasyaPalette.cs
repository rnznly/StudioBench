using System.Drawing;

namespace StudioBench.UI;

/// <summary>
/// Semantic monochrome palette tokens conforming to <c>CodeAnastasyaMinimal.md</c> and WCAG 2.1 AA / SC 1.4.11.
/// </summary>
public sealed record CodeAnastasyaPalette
{
    public required Color Background { get; init; }

    public required Color Ink { get; init; }

    public required Color Gray50 { get; init; }

    public required Color Gray100 { get; init; }

    public required Color Gray200 { get; init; }

    public required Color Gray300 { get; init; }

    /// <summary>
    /// Decorative-only rule/ornament color in Light theme (never used for readable text in Light theme).
    /// </summary>
    public required Color Gray400 { get; init; }

    /// <summary>
    /// WCAG 2.1 AA readable muted text floor (<c>#6e6e6e</c> Light, <c>#8a8a92</c> Dark, <c>GrayText</c> High Contrast).
    /// </summary>
    public required Color TextMuted { get; init; }

    public required Color Gray500 { get; init; }

    public required Color Gray500OnGray100 { get; init; }

    /// <summary>
    /// WCAG 2.1 SC 1.4.11 resting interactive control border (<c>#8c8c8c</c> Light, <c>#64646e</c> Dark).
    /// </summary>
    public required Color ControlBorder { get; init; }

    public required Color Highlight { get; init; }

    public required Color HighlightText { get; init; }

    public required bool IsDark { get; init; }

    public required bool IsHighContrast { get; init; }

    public Color PrimaryActionBack => IsHighContrast ? Highlight : Ink;

    public Color PrimaryActionFore => IsHighContrast ? HighlightText : Background;

    public Color SelectedRowBack => IsHighContrast ? Highlight : Gray100;

    public Color SelectedRowFore => IsHighContrast ? HighlightText : Ink;

    public Color HoverRowBack => IsHighContrast ? WindowOrGray(Gray50) : Gray50;

    private static Color WindowOrGray(Color color) => color;

    public static Color WithAlpha(Color baseColor, float alpha)
    {
        var clamped = Math.Clamp(alpha, 0f, 1f);
        return Color.FromArgb((int)Math.Round(clamped * 255f), baseColor.R, baseColor.G, baseColor.B);
    }

    public static CodeAnastasyaPalette CreateLight() => new()
    {
        Background = Color.FromArgb(255, 255, 255),
        Ink = Color.FromArgb(10, 10, 10),
        Gray50 = Color.FromArgb(250, 250, 250),
        Gray100 = Color.FromArgb(245, 245, 245),
        Gray200 = Color.FromArgb(233, 233, 233),
        Gray300 = Color.FromArgb(212, 212, 212),
        Gray400 = Color.FromArgb(163, 163, 163),
        TextMuted = Color.FromArgb(110, 110, 110),
        Gray500 = Color.FromArgb(115, 115, 115),
        Gray500OnGray100 = Color.FromArgb(102, 102, 102),
        ControlBorder = Color.FromArgb(140, 140, 140),
        Highlight = Color.FromArgb(10, 10, 10),
        HighlightText = Color.FromArgb(255, 255, 255),
        IsDark = false,
        IsHighContrast = false
    };

    public static CodeAnastasyaPalette CreateDark() => new()
    {
        Background = Color.FromArgb(12, 12, 15),
        Ink = Color.FromArgb(244, 244, 245),
        Gray50 = Color.FromArgb(24, 24, 27),
        Gray100 = Color.FromArgb(30, 30, 34),
        Gray200 = Color.FromArgb(42, 42, 48),
        Gray300 = Color.FromArgb(58, 58, 66),
        Gray400 = Color.FromArgb(138, 138, 146),
        TextMuted = Color.FromArgb(138, 138, 146),
        Gray500 = Color.FromArgb(160, 160, 168),
        Gray500OnGray100 = Color.FromArgb(160, 160, 168),
        ControlBorder = Color.FromArgb(100, 100, 110),
        Highlight = Color.FromArgb(244, 244, 245),
        HighlightText = Color.FromArgb(12, 12, 15),
        IsDark = true,
        IsHighContrast = false
    };

    public static CodeAnastasyaPalette CreateHighContrast() => new()
    {
        Background = SystemColors.Window,
        Ink = SystemColors.WindowText,
        Gray50 = SystemColors.Window,
        Gray100 = SystemColors.Window,
        Gray200 = SystemColors.WindowText,
        Gray300 = SystemColors.WindowText,
        Gray400 = SystemColors.GrayText,
        TextMuted = SystemColors.GrayText,
        Gray500 = SystemColors.GrayText,
        Gray500OnGray100 = SystemColors.GrayText,
        ControlBorder = SystemColors.WindowText,
        Highlight = SystemColors.Highlight,
        HighlightText = SystemColors.HighlightText,
        IsDark = SystemColors.Window.GetBrightness() < 0.5f,
        IsHighContrast = true
    };

    public static double GetContrastRatio(Color first, Color second)
    {
        var lumA = GetRelativeLuminance(first);
        var lumB = GetRelativeLuminance(second);
        var lighter = Math.Max(lumA, lumB);
        var darker = Math.Min(lumA, lumB);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double GetRelativeLuminance(Color c)
    {
        static double Channel(byte v)
        {
            var srgb = v / 255.0;
            return srgb <= 0.03928
                ? srgb / 12.92
                : Math.Pow((srgb + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(c.R)) + (0.7152 * Channel(c.G)) + (0.0722 * Channel(c.B));
    }
}
