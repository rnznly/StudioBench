using System.Drawing;
using StudioBench.UI;
using Xunit;

namespace StudioBench.Tests;

public sealed class ThemeAndTypographyTests
{
    [Fact]
    public void PaletteTokens_EnforceWcagAaTextContrastAndSc1411ControlBorders_InLightAndDark()
    {
        var light = CodeAnastasyaPalette.CreateLight();
        var dark = CodeAnastasyaPalette.CreateDark();

        foreach (var palette in new[] { light, dark })
        {
            Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.Ink, palette.Background) >= 12.0);
            Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.TextMuted, palette.Background) >= 4.5);
            Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.TextMuted, palette.Gray50) >= 4.5);
            Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.TextMuted, palette.Gray100) >= 4.5);
            Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.Gray500, palette.Background) >= 4.5);
            Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.Gray500, palette.Gray50) >= 4.5);
            Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.Gray500OnGray100, palette.Gray100) >= 4.5);

            Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.ControlBorder, palette.Background) >= 3.0);
            Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.ControlBorder, palette.Gray50) >= 3.0);
        }

        // Light Gray 400 (#a3a3a3) fails WCAG AA text floor and stays strictly decorative.
        Assert.True(CodeAnastasyaPalette.GetContrastRatio(light.Gray400, light.Background) < 4.5);
    }

    [Fact]
    public void UiPrefsStore_RoundTripsThemeMode_AndRecoversSafelyFromCorruptJson()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"studiobench-prefs-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var prefsPath = Path.Combine(tempDir, "ui-prefs.json");
            var store = new UiPrefsStore(prefsPath);

            Assert.Equal(ThemeMode.System, store.LoadThemeMode());

            Assert.True(store.TrySaveThemeMode(ThemeMode.Dark));
            Assert.Equal(ThemeMode.Dark, store.LoadThemeMode());

            File.WriteAllText(prefsPath, "{ invalid json !!!");
            Assert.Equal(ThemeMode.System, store.LoadThemeMode());

            File.WriteAllText(prefsPath, """{"themeMode": "Light"}""");
            Assert.Equal(ThemeMode.Light, store.LoadThemeMode());
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void ThemeManager_AppliesHighContrastOverride_CyclesModes_AndTracksReducedMotion()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"studiobench-theme-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var prefsStore = new UiPrefsStore(Path.Combine(tempDir, "ui-prefs.json"));
            var isHighContrast = false;
            var isOsLight = false;
            var reducedMotion = true;

            using var manager = new ThemeManager(
                prefsStore,
                logger: null,
                isHighContrastOverride: () => isHighContrast,
                isOsLightThemeOverride: () => isOsLight,
                isReducedMotionOverride: () => reducedMotion,
                hookSystemEvents: false);

            Assert.Equal(ThemeMode.System, manager.CurrentMode);
            Assert.True(manager.CurrentPalette.IsDark);
            Assert.True(manager.ReducedMotion);
            Assert.Equal("SYSTEM", manager.PaletteButtonLabel);

            Assert.Equal(ThemeMode.Light, manager.CycleMode());
            Assert.False(manager.CurrentPalette.IsDark);
            Assert.Equal("LIGHT", manager.PaletteButtonLabel);

            Assert.Equal(ThemeMode.Dark, manager.CycleMode());
            Assert.True(manager.CurrentPalette.IsDark);

            isHighContrast = true;
            manager.RefreshSystemPreference();
            Assert.True(manager.CurrentPalette.IsHighContrast);
            Assert.Equal("HIGH CONTRAST", manager.PaletteButtonLabel);
            Assert.Equal(SystemColors.Window, manager.CurrentPalette.Background);
            Assert.Equal(SystemColors.Highlight, manager.CurrentPalette.Highlight);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void TypographyRegistry_LoadsAll7BundledFonts_AndFallsBackSafelyWhenDirectoryMissing()
    {
        var outputFontsDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts");
        Assert.True(Directory.Exists(outputFontsDir));
        foreach (var file in TypographyRegistry.ExpectedFontFiles)
        {
            var path = Path.Combine(outputFontsDir, file);
            Assert.True(File.Exists(path), $"Expected bundled font in build output: {path}");
        }

        using (var loaded = new TypographyRegistry(outputFontsDir))
        {
            Assert.Equal(7, loaded.LoadedFontFiles.Count);
            Assert.True(loaded.HasBundledPixelFont);
            Assert.False(loaded.UsesUppercasePixelFallback);
            Assert.Equal(GraphicsUnit.Point, loaded.BodyUI.Unit);
            Assert.Equal(GraphicsUnit.Point, loaded.PageTitle.Unit);
            Assert.Equal("dashboard", loaded.FormatDisplayText("Dashboard"));
        }

        var missingDir = Path.Combine(Path.GetTempPath(), $"studiobench-missing-fonts-{Guid.NewGuid():N}");
        using var fallback = new TypographyRegistry(missingDir);
        Assert.Empty(fallback.LoadedFontFiles);
        Assert.False(fallback.HasBundledPixelFont);
        Assert.True(fallback.UsesUppercasePixelFallback);
        Assert.Equal("DASHBOARD", fallback.FormatDisplayText("Dashboard"));
        Assert.NotNull(fallback.BodyUI);
        Assert.NotNull(fallback.InputMono);
    }
}
