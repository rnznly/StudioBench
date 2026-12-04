using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Services;

/// <summary>
/// Exposes the Stage 2 contract metadata, code catalogs, and service interfaces.
/// </summary>
public sealed class ContractCatalogService : IContractCatalogService
{
    private static readonly IReadOnlyList<string> FrozenServiceInterfaces =
    [
        nameof(IAppBootstrapService),
        nameof(IContractCatalogService),
        nameof(IDatabaseInitializer),
        nameof(IDatabaseHealthService),
        nameof(IEventBus),
        nameof(IAppLogger),
        nameof(IDateProvider),
        nameof(IStudioService),
        nameof(IClientService),
        nameof(IProjectService),
        nameof(IInvoiceService),
        nameof(IPdfExportService),
        nameof(IDashboardService)
    ];

    public ServiceResult<ContractCatalog> GetCatalog()
    {
        var catalog = new ContractCatalog
        {
            ContractVersion = "1.0.3-stage2",
            EventEnvelopeSchemaVersion = "2.0",
            ErrorCodes = StudioBench.Contracts.ErrorCodes.All,
            ValidationRuleCodes = StudioBench.Contracts.ValidationRuleCodes.All,
            EventTypes = DomainEventTypes.All,
            ServiceInterfaces = FrozenServiceInterfaces
        };

        return ServiceResult<ContractCatalog>.Ok(catalog);
    }
}
