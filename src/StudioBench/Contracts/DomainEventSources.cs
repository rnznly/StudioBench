namespace StudioBench.Contracts;

/// <summary>
/// Canonical Stage 1 domain event producers matching <c>DomainEventEnvelope.Source</c>.
/// </summary>
public static class DomainEventSources
{
    public const string DatabaseInitializer = "DatabaseInitializer";
    public const string StudioService = "StudioService";
    public const string ClientService = "ClientService";
    public const string ProjectService = "ProjectService";
    public const string InvoiceService = "InvoiceService";
    public const string PdfExportService = "PdfExportService";

    public static readonly IReadOnlyList<string> All =
    [
        DatabaseInitializer,
        StudioService,
        ClientService,
        ProjectService,
        InvoiceService,
        PdfExportService
    ];
}
