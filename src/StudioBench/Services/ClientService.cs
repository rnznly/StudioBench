using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Models;
using StudioBench.Services.Validation;

namespace StudioBench.Services;

/// <summary>
/// Stage 1 Client directory management and soft-archive service.
/// </summary>
public sealed class ClientService : IClientService
{
    private readonly ClientRepository _repository;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;

    public ClientService(
        ClientRepository repository,
        IEventBus eventBus,
        IDateProvider dateProvider,
        IAppLogger? logger = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
        _logger = logger;
    }

    public ServiceResult<IReadOnlyList<Client>> ListClients(string? search = null, bool includeArchived = false)
    {
        try
        {
            var clients = _repository.ListClients(search, includeArchived);
            return ServiceResult<IReadOnlyList<Client>>.Ok(clients);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked listing clients.", ex);
            return ServiceResult<IReadOnlyList<Client>>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error listing clients.", ex);
            return ServiceResult<IReadOnlyList<Client>>.Fail(
                ErrorCodes.StorageIo,
                "Unable to list clients.");
        }
    }

    public ServiceResult<Client> GetClientById(int clientId)
    {
        try
        {
            var client = _repository.GetById(clientId);
            if (client is null)
            {
                return ServiceResult<Client>.Fail(
                    ErrorCodes.NotFound,
                    $"Client {clientId} was not found.");
            }

            return ServiceResult<Client>.Ok(client);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked loading client {clientId}.", ex);
            return ServiceResult<Client>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error loading client {clientId}.", ex);
            return ServiceResult<Client>.Fail(
                ErrorCodes.StorageIo,
                "Unable to load client record.");
        }
    }

    public ServiceResult<ClientFinancialSummary> GetClientSummary(int clientId)
    {
        try
        {
            var summary = _repository.GetSummary(clientId);
            if (summary is null)
            {
                return ServiceResult<ClientFinancialSummary>.Fail(
                    ErrorCodes.NotFound,
                    $"Client {clientId} was not found.");
            }

            return ServiceResult<ClientFinancialSummary>.Ok(summary);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked loading summary for client {clientId}.", ex);
            return ServiceResult<ClientFinancialSummary>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error loading summary for client {clientId}.", ex);
            return ServiceResult<ClientFinancialSummary>.Fail(
                ErrorCodes.StorageIo,
                "Unable to load client financial summary.");
        }
    }

    public ServiceResult<Client> CreateClient(CreateClientRequest request)
    {
        if (request is null)
        {
            return ServiceResult<Client>.Fail(
                ErrorCodes.ValidationFailed,
                "Client payload is required.");
        }

        var sanitized = InputSanitizer.Sanitize(request);
        var errors = P2BValidators.ValidateClientRequest(sanitized);
        if (errors.Count > 0)
        {
            return ServiceResult<Client>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                errors);
        }

        try
        {
            var created = _repository.CreateClient(sanitized);
            _eventBus.Publish(BuildClientRecordEvent(DomainEventTypes.ClientRecordCreated, created));
            return ServiceResult<Client>.Ok(created);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked creating client.", ex);
            return ServiceResult<Client>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error creating client.", ex);
            return ServiceResult<Client>.Fail(
                ErrorCodes.StorageIo,
                "Unable to save client record.");
        }
    }

    public ServiceResult<Client> UpdateClient(int clientId, CreateClientRequest request)
    {
        if (request is null)
        {
            return ServiceResult<Client>.Fail(
                ErrorCodes.ValidationFailed,
                "Client payload is required.");
        }

        var sanitized = InputSanitizer.Sanitize(request);
        var errors = P2BValidators.ValidateClientRequest(sanitized);
        if (errors.Count > 0)
        {
            return ServiceResult<Client>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                errors);
        }

        try
        {
            var updated = _repository.UpdateClient(clientId, sanitized);
            if (updated is null)
            {
                return ServiceResult<Client>.Fail(
                    ErrorCodes.NotFound,
                    $"Client {clientId} was not found.");
            }

            _eventBus.Publish(BuildClientRecordEvent(DomainEventTypes.ClientRecordUpdated, updated));
            return ServiceResult<Client>.Ok(updated);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked updating client {clientId}.", ex);
            return ServiceResult<Client>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error updating client {clientId}.", ex);
            return ServiceResult<Client>.Fail(
                ErrorCodes.StorageIo,
                "Unable to update client record.");
        }
    }

    public ServiceResult<Client> ArchiveClient(int clientId) =>
        SetArchiveState(clientId, isArchived: true, DomainEventTypes.ClientRecordArchived);

    public ServiceResult<Client> UnarchiveClient(int clientId) =>
        SetArchiveState(clientId, isArchived: false, DomainEventTypes.ClientRecordUnarchived);

    private ServiceResult<Client> SetArchiveState(int clientId, bool isArchived, string eventType)
    {
        try
        {
            var updated = _repository.SetArchiveState(clientId, isArchived);
            if (updated is null)
            {
                return ServiceResult<Client>.Fail(
                    ErrorCodes.NotFound,
                    $"Client {clientId} was not found.");
            }

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = eventType,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.ClientService,
                Payload = new Dictionary<string, object?>
                {
                    ["clientId"] = updated.Id,
                    ["fullName"] = updated.FullName,
                    ["isArchived"] = updated.IsArchived
                }
            });

            return ServiceResult<Client>.Ok(updated);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked updating archive state for client {clientId}.", ex);
            return ServiceResult<Client>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error updating archive state for client {clientId}.", ex);
            return ServiceResult<Client>.Fail(
                ErrorCodes.StorageIo,
                "Unable to update client archive state.");
        }
    }

    private DomainEventEnvelope BuildClientRecordEvent(string eventType, Client client) =>
        new()
        {
            EventId = Guid.NewGuid(),
            EventType = eventType,
            OccurredAt = _dateProvider.UtcNow,
            Source = DomainEventSources.ClientService,
            Payload = new Dictionary<string, object?>
            {
                ["clientId"] = client.Id,
                ["fullName"] = client.FullName,
                ["companyName"] = client.CompanyName
            }
        };
}
