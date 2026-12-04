using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Stage 1 + Stage 2 Client management, financial summary, and soft-archive service contract.
/// </summary>
public interface IClientService
{
    ServiceResult<IReadOnlyList<Client>> ListClients(string? search = null, bool includeArchived = false);

    ServiceResult<Client> CreateClient(CreateClientRequest request);

    ServiceResult<Client> GetClientById(int clientId);

    ServiceResult<Client> UpdateClient(int clientId, CreateClientRequest request);

    ServiceResult<ClientFinancialSummary> GetClientSummary(int clientId);

    ServiceResult<Client> ArchiveClient(int clientId);

    ServiceResult<Client> UnarchiveClient(int clientId);
}
