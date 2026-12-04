using System.Drawing;
using System.Drawing.Text;
using StudioBench.Contracts;

namespace StudioBench.UI;

/// <summary>
/// Loads bundled <c>Assets/Fonts/*.ttf</c> files once into a <see cref="PrivateFontCollection"/>
/// and constructs point-sized WinForms fonts with deterministic offline fallbacks.
/// </summary>
public sealed class TypographyRegistry : IDisposable
{
    public static readonly IReadOnlyList<string> ExpectedFontFiles =
    [
        "Geist-Regular.ttf",
        "Geist-Medium.ttf",
        "Geist-SemiBold.ttf",
        "GeistMono-Regular.ttf",
        "GeistMono-Medium.ttf",
        "GeistPixel-Square.ttf",
        "SourceSerif4-Regular.ttf"
    ];

    private readonly PrivateFontCollection _privateFonts = new();
    private readonly Dictionary<string, FontFamily> _loadedFamilies = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _loadedFiles = [];
    private readonly List<Font> _createdFonts = [];
    private bool _disposed;

    public TypographyRegistry(string? fontsDirectory = null, IAppLogger? logger = null)
    {
        var directory = string.IsNullOrWhiteSpace(fontsDirectory)
            ? Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts")
            : fontsDirectory;

        FontsDirectory = Path.GetFullPath(directory);

        if (Directory.Exists(FontsDirectory))
        {
            foreach (var fileName in ExpectedFontFiles)
            {
                var fullPath = Path.Combine(FontsDirectory, fileName);
                if (!File.Exists(fullPath))
                {
                    logger?.LogWarning($"Bundled font file not found: {fileName}; fallback typography will be used.");
                    continue;
                }

                try
                {
                    _privateFonts.AddFontFile(fullPath);
                    _loadedFiles.Add(fileName);
                }
                catch (Exception ex) when (ex is FileNotFoundException or ArgumentException or System.Runtime.InteropServices.ExternalException or IOException)
                {
                    logger?.LogWarning($"Failed to load bundled font file {fileName}; fallback typography will be used.");
                }
            }

            foreach (var family in _privateFonts.Families)
            {
                _loadedFamilies[family.Name] = family;
            }
        }
        else
        {
            logger?.LogWarning("Bundled Assets/Fonts directory was not found; fallback typography will be used.");
        }

        HasBundledPixelFont = _loadedFamilies.ContainsKey("Geist Pixel Square");

        PageTitle = Track(CreateRoleFont(
            HasBundledPixelFont ? ["Geist Pixel Square", "Geist Mono"] : ["Geist Mono", "Cascadia Mono", "Consolas"],
            28f,
            FontStyle.Regular));

        KpiHero = Track(CreateRoleFont(
            HasBundledPixelFont ? ["Geist Pixel Square", "Geist Mono"] : ["Geist Mono", "Cascadia Mono", "Consolas"],
            21f,
            FontStyle.Regular));

        SectionHeader = Track(CreateRoleFont(
            HasBundledPixelFont ? ["Geist Pixel Square", "Geist Mono"] : ["Geist Mono", "Cascadia Mono", "Consolas"],
            9.75f,
            FontStyle.Regular));

        Heading1 = Track(CreateRoleFont(["Geist SemiBold", "Geist", "Segoe UI"], 17.5f, FontStyle.Bold, preferSystemBold: true));
        Heading2 = Track(CreateRoleFont(["Geist SemiBold", "Geist", "Segoe UI"], 14f, FontStyle.Bold, preferSystemBold: true));
        Heading3 = Track(CreateRoleFont(["Geist SemiBold", "Geist", "Segoe UI"], 11.75f, FontStyle.Bold, preferSystemBold: true));
        BodyUI = Track(CreateRoleFont(["Geist", "Segoe UI"], 11.25f, FontStyle.Regular));
        BodyMedium = Track(CreateRoleFont(["Geist Medium", "Geist", "Segoe UI"], 10.5f, FontStyle.Regular));
        BodySemiBold = Track(CreateRoleFont(["Geist SemiBold", "Geist", "Segoe UI"], 11.25f, FontStyle.Regular));
        BodyLongForm = Track(CreateRoleFont(["Source Serif 4", "Georgia"], 12.75f, FontStyle.Regular));
        SmallUI = Track(CreateRoleFont(["Geist", "Segoe UI"], 9.75f, FontStyle.Regular));
        InputMono = Track(CreateRoleFont(["Geist Mono", "Cascadia Mono", "Consolas"], 9.75f, FontStyle.Regular));
        ButtonText = Track(CreateRoleFont(["Geist Medium", "Geist", "Segoe UI"], 9.5f, FontStyle.Regular));
        ButtonMono = Track(CreateRoleFont(["Geist Mono Medium", "Geist Mono", "Cascadia Mono", "Consolas"], 9.25f, FontStyle.Regular));
        MicroLabel = Track(CreateRoleFont(["Geist Mono Medium", "Geist Mono", "Cascadia Mono", "Consolas"], 7.75f, FontStyle.Regular));
        MicroLabelBold = Track(CreateRoleFont(["Geist Mono Medium", "Geist Mono", "Cascadia Mono", "Consolas"], 7.75f, FontStyle.Bold));
    }

    public string FontsDirectory { get; }

    public IReadOnlyList<string> LoadedFontFiles => _loadedFiles;

    public IReadOnlyCollection<string> LoadedFamilyNames => _loadedFamilies.Keys;

    public bool HasBundledPixelFont { get; }

    public bool UsesUppercasePixelFallback => !HasBundledPixelFont;

    public Font PageTitle { get; }

    public Font KpiHero { get; }

    public Font SectionHeader { get; }

    public Font Heading1 { get; }

    public Font Heading2 { get; }

    public Font Heading3 { get; }

    public Font BodyUI { get; }

    public Font BodyMedium { get; }

    public Font BodySemiBold { get; }

    public Font BodyLongForm { get; }

    public Font SmallUI { get; }

    public Font InputMono { get; }

    public Font ButtonText { get; }

    public Font ButtonMono { get; }

    public Font MicroLabel { get; }

    public Font MicroLabelBold { get; }

    public string FormatDisplayText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return UsesUppercasePixelFallback ? text.ToUpperInvariant() : text.ToLowerInvariant();
    }

    private Font CreateRoleFont(string[] candidates, float sizeInPoints, FontStyle style, bool preferSystemBold = false)
    {
        foreach (var candidate in candidates)
        {
            if (_loadedFamilies.TryGetValue(candidate, out var privateFamily))
            {
                var resolvedStyle = candidate.Contains("SemiBold", StringComparison.OrdinalIgnoreCase) ||
                                    candidate.Contains("Medium", StringComparison.OrdinalIgnoreCase)
                    ? FontStyle.Regular
                    : style;
                if (privateFamily.IsStyleAvailable(resolvedStyle))
                {
                    return new Font(privateFamily, sizeInPoints, resolvedStyle, GraphicsUnit.Point);
                }

                return new Font(privateFamily, sizeInPoints, FontStyle.Regular, GraphicsUnit.Point);
            }
        }

        foreach (var candidate in candidates)
        {
            try
            {
                using var systemProbe = new FontFamily(candidate);
                var systemStyle = preferSystemBold ? FontStyle.Bold : style;
                return new Font(
                    systemProbe,
                    sizeInPoints,
                    systemProbe.IsStyleAvailable(systemStyle) ? systemStyle : FontStyle.Regular,
                    GraphicsUnit.Point);
            }
            catch (ArgumentException)
            {
                // System family not installed; proceed to next fallback.
            }
        }

        return new Font(SystemFonts.DefaultFont.FontFamily, sizeInPoints, FontStyle.Regular, GraphicsUnit.Point);
    }

    private Font Track(Font font)
    {
        _createdFonts.Add(font);
        return font;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var font in _createdFonts)
        {
            font.Dispose();
        }
        _createdFonts.Clear();
        _privateFonts.Dispose();
    }
}
