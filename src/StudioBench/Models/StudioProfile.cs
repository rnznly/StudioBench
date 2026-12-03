namespace StudioBench.Models;

/// <summary>
/// Singleton studio profile and invoice footer branding record (<c>Id = 1</c>).
/// </summary>
public sealed class StudioProfile
{
    public int Id { get; init; } = 1;

    public string StudioName { get; set; } = string.Empty;

    public string OwnerName { get; set; } = string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(OwnerName);

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? LogoPath { get; set; }

    public string? PaymentInstructions { get; set; }

    public string CurrencySymbol { get; set; } = "₱";
}
