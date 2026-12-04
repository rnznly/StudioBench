using System.Drawing;
using System.Drawing.Drawing2D;

namespace StudioBench.UI;

/// <summary>
/// Paints a soft radial-faded monochrome halftone dot motif (<c>9px</c> cell, <c>2px</c> diameter)
/// per <c>CodeAnastasyaMinimal.md</c> §5.3 ("seasoning, not wallpaper").
/// </summary>
public static class HalftonePainter
{
    public static void PaintTopRightAccent(
        Graphics graphics,
        Rectangle area,
        CodeAnastasyaPalette palette,
        int width = 180,
        int height = 108)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(palette);

        if (palette.IsHighContrast || area.Width <= 20 || area.Height <= 20)
        {
            return;
        }

        const int spacing = 9;
        const float radius = 1.0f;

        var startX = Math.Max(area.Left, area.Right - width);
        var startY = area.Top;
        var originX = (float)area.Right;
        var originY = (float)area.Top;
        var maxDistance = MathF.Sqrt((width * width) + (height * height));
        if (maxDistance <= 0f)
        {
            return;
        }

        // Restrained max alpha behind chrome so typography stays effortlessly dominant.
        var maxAlpha = palette.IsDark ? 0.42f : 0.32f;
        var previousMode = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        for (var y = startY + 4; y < Math.Min(area.Bottom, startY + height); y += spacing)
        {
            for (var x = startX + 4; x < area.Right - 4; x += spacing)
            {
                var dx = originX - x;
                var dy = y - originY;
                var distance = MathF.Sqrt((dx * dx) + (dy * dy));
                var falloff = 1f - Math.Clamp(distance / maxDistance, 0f, 1f);
                var alpha = maxAlpha * falloff * falloff;
                if (alpha < 0.03f)
                {
                    continue;
                }

                using var dotBrush = new SolidBrush(CodeAnastasyaPalette.WithAlpha(palette.Ink, alpha));
                graphics.FillEllipse(dotBrush, x - radius, y - radius, radius * 2f, radius * 2f);
            }
        }

        graphics.SmoothingMode = previousMode;
    }
}
