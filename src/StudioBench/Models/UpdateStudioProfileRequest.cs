namespace StudioBench.Models;

/// <summary>
/// Input payload for updating singleton studio branding and invoice defaults.
/// </summary>
public sealed class UpdateStudioProfileRequest
{
    public string StudioName { get; set; } = string.Empty;

    public string OwnerName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? LogoPath { get; set; }

    public string? PaymentInstructions { get; set; }

    public string CurrencySymbol { get; set; } = "₱";
}
