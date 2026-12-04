namespace StudioBench.UI;

/// <summary>
/// Contract implemented by monochrome views hosted in <c>MainShellForm</c>.
/// </summary>
public interface IThemeableView
{
    bool HasUnsavedChanges { get; }

    void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography);

    bool TrySaveChanges();

    void DiscardChanges();
}
