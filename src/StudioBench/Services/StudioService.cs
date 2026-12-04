using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Models;
using StudioBench.Services.Validation;

namespace StudioBench.Services;

/// <summary>
/// Stage 1 Studio profile management and safe online SQLite backup service.
/// </summary>
public sealed class StudioService : IStudioService
{
    private readonly StudioProfileRepository _repository;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;

    public StudioService(
        StudioProfileRepository repository,
        SqliteConnectionFactory connectionFactory,
        IEventBus eventBus,
        IDateProvider dateProvider,
        IAppLogger? logger = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
        _logger = logger;
    }

    public ServiceResult<StudioProfile> GetProfile()
    {
        try
        {
            var profile = _repository.GetProfile();
            if (profile is null)
            {
                return ServiceResult<StudioProfile>.Fail(
                    ErrorCodes.NotFound,
                    "Studio profile record does not exist.");
            }

            return ServiceResult<StudioProfile>.Ok(profile);
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error loading studio profile.", ex);
            return ServiceResult<StudioProfile>.Fail(
                ErrorCodes.StorageIo,
                "Unable to load studio profile.");
        }
    }

    public ServiceResult<StudioProfile> UpdateProfile(UpdateStudioProfileRequest request)
    {
        if (request is null)
        {
            return ServiceResult<StudioProfile>.Fail(
                ErrorCodes.ValidationFailed,
                "Studio profile payload is required.");
        }

        var sanitized = InputSanitizer.Sanitize(request);
        var fieldErrors = P2BValidators.ValidateProfileUpdate(sanitized);
        if (fieldErrors.Count > 0)
        {
            return ServiceResult<StudioProfile>.Fail(
                ErrorCodes.ValidationFailed,
                "Validation failed.",
                fieldErrors);
        }

        try
        {
            var outcome = _repository.UpdateProfile(sanitized);
            if (outcome.CurrencyLockedConflict)
            {
                return ServiceResult<StudioProfile>.Fail(
                    ErrorCodes.InvalidStateTransition,
                    "Workspace currency symbol cannot be changed once projects or invoices exist.");
            }

            if (!outcome.Success || outcome.Profile is null)
            {
                return ServiceResult<StudioProfile>.Fail(
                    ErrorCodes.NotFound,
                    "Studio profile record does not exist.");
            }

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.StudioProfileUpdated,
                SchemaVersion = "1.0",
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.StudioService,
                Payload = new Dictionary<string, object?>
                {
                    ["studioName"] = outcome.Profile.StudioName,
                    ["ownerName"] = outcome.Profile.OwnerName,
                    ["currencySymbol"] = outcome.Profile.CurrencySymbol,
                    ["logoPath"] = outcome.Profile.LogoPath
                }
            });

            return ServiceResult<StudioProfile>.Ok(outcome.Profile);
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error updating studio profile.", ex);
            return ServiceResult<StudioProfile>.Fail(
                ErrorCodes.StorageIo,
                "Unable to save studio profile.");
        }
    }

    public ServiceResult<ExportResult> ExportBackup(string destinationPath)
    {
        var fieldErrors = P2BValidators.ValidateBackupPath(
            destinationPath,
            _connectionFactory,
            out var fullDestinationPath);

        if (fieldErrors.Count > 0)
        {
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.ValidationFailed,
                "Backup destination path validation failed.",
                fieldErrors);
        }

        string? tempPath = null;
        var moved = false;

        try
        {
            var directory = Path.GetDirectoryName(fullDestinationPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            tempPath = Path.Combine(
                directory ?? Directory.GetCurrentDirectory(),
                $".studiobench-backup-{Guid.NewGuid():N}.tmp");

            var destConnectionString = new SqliteConnectionStringBuilder
            {
                DataSource = tempPath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Pooling = false,
                DefaultTimeout = SqliteConnectionFactory.DefaultCommandTimeoutSeconds
            }.ConnectionString;

            using (var source = _connectionFactory.OpenConnection())
            using (var dest = new SqliteConnection(destConnectionString))
            {
                dest.Open();
                source.BackupDatabase(dest);
            }

            var bytesWritten = new FileInfo(tempPath).Length;
            File.Move(tempPath, fullDestinationPath, overwrite: true);
            moved = true;

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.StudioBackupCreated,
                SchemaVersion = "1.0",
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.StudioService,
                Payload = new Dictionary<string, object?>
                {
                    ["destinationPath"] = fullDestinationPath,
                    ["bytesWritten"] = bytesWritten,
                    ["tableCount"] = ReferenceSchemaValidator.ExpectedTableCount
                }
            });

            return ServiceResult<ExportResult>.Ok(new ExportResult
            {
                OutputPath = fullDestinationPath,
                BytesWritten = bytesWritten,
                RowCount = null
            });
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error during backup export.", ex);
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.StorageIo,
                "Unable to export SQLite database backup.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DirectoryNotFoundException or NotSupportedException)
        {
            _logger?.LogError("Filesystem error during backup export.", ex);
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.StorageIo,
                "Unable to write SQLite database backup file.");
        }
        finally
        {
            if (!moved && tempPath is not null && File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Ignore best-effort temp cleanup errors.
                }
            }
        }
    }
}
