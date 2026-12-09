namespace StudioBench.Models;

/// <summary>
/// Read-only snapshot of Stage 4 contract versions, codes, events, and service interfaces.
/// </summary>
public sealed class ContractCatalog
{
    public string ContractVersion { get; set; } = "1.0.3-stage4";

    public string EventEnvelopeSchemaVersion { get; set; } = "4.0";

    public IReadOnlyList<string> ErrorCodes { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> ValidationRuleCodes { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> EventTypes { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> ServiceInterfaces { get; set; } = Array.Empty<string>();
}
