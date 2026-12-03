using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Services;

/// <summary>
/// Exposes the frozen Stage 1 contract metadata, code catalogs, and service interfaces.
/// </summary>
public sealed class ContractCatalogService : IContractCatalogService
{
    private static readonly IReadOnlyList<string> FrozenServiceInterfaces =
    [
        nameof(IAppBootstrapService),
        nameof(IContractCatalogService),
        nameof(IDatabaseInitializer),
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
            ContractVersion = "1.0.2-stage1",
            EventEnvelopeSchemaVersion = "1.0",
            ErrorCodes = StudioBench.Contracts.ErrorCodes.All,
            ValidationRuleCodes = StudioBench.Contracts.ValidationRuleCodes.All,
            EventTypes = DomainEventTypes.All,
            ServiceInterfaces = FrozenServiceInterfaces
        };

        return ServiceResult<ContractCatalog>.Ok(catalog);
    }
}
