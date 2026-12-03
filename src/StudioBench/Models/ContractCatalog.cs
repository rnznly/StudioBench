namespace StudioBench.Models;

/// <summary>
/// Read-only snapshot of frozen Stage 1 contract versions, codes, events, and service interfaces.
/// </summary>
public sealed class ContractCatalog
{
    public string ContractVersion { get; set; } = "1.0.2-stage1";

    public string EventEnvelopeSchemaVersion { get; set; } = "1.0";

    public IReadOnlyList<string> ErrorCodes { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> ValidationRuleCodes { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> EventTypes { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> ServiceInterfaces { get; set; } = Array.Empty<string>();
}
