using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Models;
using StudioBench.Services.Validation;

namespace StudioBench.Services;

/// <summary>
/// Stage 1 + Stage 2 Studio profile management, online SQLite backup, and integrity-checked restore service.
/// </summary>
public sealed class StudioService : IStudioService
{
    private readonly StudioProfileRepository _repository;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;
    private readonly string _schemaSqlPath;

    public StudioService(
        StudioProfileRepository repository,
        SqliteConnectionFactory connectionFactory,
        IEventBus eventBus,
        IDateProvider dateProvider,
        IAppLogger? logger = null,
        string? schemaSqlPath = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
        _logger = logger;
        _schemaSqlPath = string.IsNullOrWhiteSpace(schemaSqlPath)
            ? Path.Combine(AppContext.BaseDirectory, "Data", "schema.sql")
            : schemaSqlPath;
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
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked loading studio profile.", ex);
            return ServiceResult<StudioProfile>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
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
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.StudioService,
                Payload = new Dictionary<string, object?>
                {
                    ["studioName"] = outcome.Profile.StudioName,
                    ["ownerName"] = outcome.Profile.OwnerName,
                    ["currencySymbol"] = outcome.Profile.CurrencySymbol,
                    ["logoPath"] = outcome.Profile.LogoPath,
                    ["isConfigured"] = outcome.Profile.IsConfigured
                }
            });

            return ServiceResult<StudioProfile>.Ok(outcome.Profile);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked updating studio profile.", ex);
            return ServiceResult<StudioProfile>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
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
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked during backup export.", ex);
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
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
                TryDeleteBestEffort(tempPath);
            }
        }
    }

    public ServiceResult<SystemHealth> RestoreDatabaseBackup(string sourceBackupPath) =>
        RestoreDatabaseBackup(sourceBackupPath, verifyReplacement: null);

    internal ServiceResult<SystemHealth> RestoreDatabaseBackup(
        string sourceBackupPath,
        Func<string, string?>? verifyReplacement)
    {
        var fieldErrors = P2BValidators.ValidateRestorePath(
            sourceBackupPath,
            _connectionFactory,
            out var fullSourcePath);

        if (fieldErrors.Count > 0)
        {
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.ValidationFailed,
                "Restore backup path validation failed.",
                fieldErrors);
        }

        if (!File.Exists(fullSourcePath))
        {
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.InvalidBackupFile,
                "Selected backup file does not exist or cannot be accessed.");
        }

        if (!File.Exists(_schemaSqlPath))
        {
            _logger?.LogError("Required Data/schema.sql asset was not found for restore verification.");
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.StorageIo,
                "Required database schema definition file is missing.");
        }

        var referenceSchemaSql = File.ReadAllText(_schemaSqlPath, Encoding.UTF8);
        var expectedChecksum = DatabaseInitializer.ComputeSchemaChecksum(referenceSchemaSql);

        var livePath = Path.GetFullPath(_connectionFactory.DatabasePath);
        var liveDir = Path.GetDirectoryName(livePath) ?? Directory.GetCurrentDirectory();
        Directory.CreateDirectory(liveDir);

        var stagedPath = Path.Combine(liveDir, $".studiobench-stage-{Guid.NewGuid():N}.tmp");
        var rollbackPath = Path.Combine(liveDir, $".studiobench-rollback-{Guid.NewGuid():N}.tmp");
        var markerPath = RestoreRecoveryGuard.GetMarkerPath(livePath);

        IDisposable? workspaceLock = null;
        try
        {
            CopyFileFlushed(fullSourcePath, stagedPath);

            var preCheckError = ValidateDatabaseCandidate(stagedPath, referenceSchemaSql, expectedChecksum);
            if (preCheckError is not null)
            {
                return ServiceResult<SystemHealth>.Fail(
                    ErrorCodes.InvalidBackupFile,
                    preCheckError);
            }

            workspaceLock = _connectionFactory.AcquireWorkspaceLock();

            SqliteConnection.ClearAllPools();
            CheckpointIfExists(livePath);
            SqliteConnection.ClearAllPools();

            var liveExists = File.Exists(livePath);
            var originalInfo = liveExists ? new FileInfo(livePath) : null;
            var marker = new RestoreRecoveryGuard.RestoreRecoveryMarker
            {
                StagedPath = stagedPath,
                RollbackBackupPath = liveExists ? rollbackPath : null,
                OriginalLivePath = livePath,
                OriginalLength = originalInfo?.Length,
                OriginalLastWriteUtc = originalInfo?.LastWriteTimeUtc,
                Completed = false
            };
            WriteMarkerFlushed(markerPath, marker);

            if (liveExists)
            {
                File.Replace(stagedPath, livePath, rollbackPath, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(stagedPath, livePath, overwrite: true);
            }

            TryDeleteBestEffort($"{livePath}-wal");
            TryDeleteBestEffort($"{livePath}-shm");

            var postSwapError = verifyReplacement is null
                ? ValidateDatabaseCandidate(livePath, referenceSchemaSql, expectedChecksum)
                : verifyReplacement(livePath);
            if (postSwapError is not null)
            {
                _logger?.LogError($"Post-swap restore verification failed: {postSwapError}");
                if (liveExists && File.Exists(rollbackPath))
                {
                    RestoreFromRollback(rollbackPath, livePath);
                }
                else if (!liveExists)
                {
                    SqliteConnection.ClearAllPools();
                    TryDeleteBestEffort(livePath);
                    TryDeleteBestEffort($"{livePath}-wal");
                    TryDeleteBestEffort($"{livePath}-shm");
                }

                TryDeleteBestEffort(markerPath);
                TryDeleteBestEffort(rollbackPath);
                TryDeleteBestEffort(stagedPath);
                return ServiceResult<SystemHealth>.Fail(
                    ErrorCodes.StorageIo,
                    "Restored database failed post-swap integrity verification and was rolled back.");
            }

            marker.Completed = true;
            WriteMarkerFlushed(markerPath, marker);

            var health = ReadLiveHealth(livePath);

            TryDeleteBestEffort(rollbackPath);
            TryDeleteBestEffort(stagedPath);
            TryDeleteBestEffort(markerPath);

            workspaceLock.Dispose();
            workspaceLock = null;

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.StudioDatabaseRestored,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.StudioService,
                Payload = new Dictionary<string, object?>
                {
                    ["sourceBackupPath"] = fullSourcePath,
                    ["restoredTableCount"] = health.TableCount,
                    ["schemaVersion"] = health.SchemaVersion
                }
            });

            return ServiceResult<SystemHealth>.Ok(health);
        }
        catch (TimeoutException ex)
        {
            _logger?.LogError("Timed out acquiring workspace lock during database restore.", ex);
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked during database restore.", ex);
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error inspecting restore candidate.", ex);
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.InvalidBackupFile,
                "Backup file is corrupt or not a valid StudioBench SQLite database.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DirectoryNotFoundException or NotSupportedException)
        {
            _logger?.LogError("Filesystem error during database restore.", ex);
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.StorageIo,
                "Unable to replace the local workspace database cleanly.");
        }
        finally
        {
            workspaceLock?.Dispose();
            TryDeleteBestEffort(stagedPath);
        }
    }

    private static string? ValidateDatabaseCandidate(
        string dbPath,
        string referenceSchemaSql,
        string expectedChecksum)
    {
        var connString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
            DefaultTimeout = SqliteConnectionFactory.DefaultCommandTimeoutSeconds
        }.ConnectionString;

        using var conn = new SqliteConnection(connString);
        conn.Open();
        SqliteConnectionFactory.ApplyConnectionPragmas(conn);

        using (var verCmd = conn.CreateCommand())
        {
            verCmd.CommandText = "PRAGMA user_version;";
            var userVersion = Convert.ToInt32(verCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            if (userVersion != ReferenceSchemaValidator.ExpectedSchemaVersion)
            {
                return $"Backup schema version ({userVersion}) is incompatible with StudioBench v1.";
            }
        }

        var (isValid, failureReason) = ReferenceSchemaValidator.ValidateExistingVersion1(
            conn,
            referenceSchemaSql,
            expectedChecksum);

        return isValid ? null : (failureReason ?? "Backup failed schema or integrity verification.");
    }

    private static SystemHealth ReadLiveHealth(string livePath)
    {
        var factory = new SqliteConnectionFactory(livePath);
        using var conn = factory.OpenReadOnlyConnection();

        int version;
        using (var verCmd = conn.CreateCommand())
        {
            verCmd.CommandText = "PRAGMA user_version;";
            version = Convert.ToInt32(verCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        bool fkEnabled;
        using (var fkCmd = conn.CreateCommand())
        {
            fkCmd.CommandText = "PRAGMA foreign_keys;";
            fkEnabled = Convert.ToInt32(fkCmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
        }

        int tableCount;
        using (var tblCmd = conn.CreateCommand())
        {
            tblCmd.CommandText = "SELECT count(*) FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
            tableCount = Convert.ToInt32(tblCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        return new SystemHealth
        {
            Status = fkEnabled && tableCount == ReferenceSchemaValidator.ExpectedTableCount && version >= 1
                ? SystemHealthStatus.Healthy
                : SystemHealthStatus.Degraded,
            DatabasePath = livePath,
            SchemaVersion = version,
            ForeignKeysEnabled = fkEnabled,
            TableCount = tableCount
        };
    }

    private static void CheckpointIfExists(string dbPath)
    {
        if (!File.Exists(dbPath))
        {
            return;
        }

        var connString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = false,
            DefaultTimeout = SqliteConnectionFactory.DefaultCommandTimeoutSeconds
        }.ConnectionString;

        using var conn = new SqliteConnection(connString);
        conn.Open();
        SqliteConnectionFactory.ApplyConnectionPragmas(conn);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
        _ = cmd.ExecuteNonQuery();
    }

    private static void RestoreFromRollback(string rollbackPath, string livePath)
    {
        var tempRecover = Path.Combine(
            Path.GetDirectoryName(livePath) ?? Directory.GetCurrentDirectory(),
            $".studiobench-recover-{Guid.NewGuid():N}.tmp");
        try
        {
            CopyFileFlushed(rollbackPath, tempRecover);
            File.Move(tempRecover, livePath, overwrite: true);
            TryDeleteBestEffort($"{livePath}-wal");
            TryDeleteBestEffort($"{livePath}-shm");
        }
        finally
        {
            TryDeleteBestEffort(tempRecover);
        }
    }

    private static void CopyFileFlushed(string sourcePath, string destinationPath)
    {
        using var src = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var dst = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        src.CopyTo(dst);
        dst.Flush(flushToDisk: true);
    }

    private static void WriteMarkerFlushed(string markerPath, RestoreRecoveryGuard.RestoreRecoveryMarker marker)
    {
        var json = JsonSerializer.Serialize(marker);
        using var fs = new FileStream(markerPath, FileMode.Create, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(fs, Encoding.UTF8);
        writer.Write(json);
        writer.Flush();
        fs.Flush(flushToDisk: true);
    }

    private static void TryDeleteBestEffort(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore best-effort cleanup errors.
        }
    }
}
