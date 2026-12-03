using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Stage 1 Client management and soft-archive service contract.
/// </summary>
public interface IClientService
{
    ServiceResult<IReadOnlyList<Client>> ListClients(string? search = null, bool includeArchived = false);

    ServiceResult<Client> CreateClient(CreateClientRequest request);

    ServiceResult<Client> UpdateClient(int clientId, CreateClientRequest request);

    ServiceResult<Client> ArchiveClient(int clientId);

    ServiceResult<Client> UnarchiveClient(int clientId);
}
