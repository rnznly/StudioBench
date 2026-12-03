using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Exposes frozen Stage 1 contract metadata, error codes, validation rules, events, and service interfaces.
/// </summary>
public interface IContractCatalogService
{
    ServiceResult<ContractCatalog> GetCatalog();
}
