using System.Globalization;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;

namespace StudioBench.Services;

/// <summary>
/// Inspects SQLite <c>SchemaMigrations</c> / <c>PRAGMA user_version</c> and applies forward
/// migrations with pre-migration online backups and clean rollback on failure.
/// </summary>
public sealed class MigrationService : IMigrationService
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;
    private readonly string _backupsDirectory;
    private readonly IReadOnlyList<SchemaMigrationDefinition> _migrations;

    public MigrationService(
        SqliteConnectionFactory connectionFactory,
        IEventBus eventBus,
        IDateProvider? dateProvider = null,
        IAppLogger? logger = null,
        string? backupsDirectory = null,
        IReadOnlyList<SchemaMigrationDefinition>? migrations = null)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? new SystemDateProvider();
        _logger = logger;
        _backupsDirectory = Path.GetFullPath(
            string.IsNullOrWhiteSpace(backupsDirectory)
                ? Path.Combine(
                    Path.GetDirectoryName(_connectionFactory.DatabasePath) ??
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "backups")
                : backupsDirectory);
        var ordered = (migrations ?? []).OrderBy(step => step?.Version ?? 0).ToArray();
        var seenVersions = new HashSet<int>();
        foreach (var step in ordered)
        {
            if (step is null)
            {
                throw new ArgumentException("Migration definition cannot be null.", nameof(migrations));
            }

            if (step.Version < 1)
            {
                throw new ArgumentException(
                    $"Migration '{step.Name}' has invalid version {step.Version}. Versions must be >= 1.",
                    nameof(migrations));
            }

            if (string.IsNullOrWhiteSpace(step.Name))
            {
                throw new ArgumentException(
                    $"Migration version {step.Version} must have a non-empty name.",
                    nameof(migrations));
            }

            if (string.IsNullOrWhiteSpace(step.Sql))
            {
                throw new ArgumentException(
                    $"Migration '{step.Name}' must have non-empty SQL.",
                    nameof(migrations));
            }

            if (!seenVersions.Add(step.Version))
            {
                throw new ArgumentException(
                    $"Duplicate migration version {step.Version} detected.",
                    nameof(migrations));
            }
        }

        _migrations = ordered;
    }

    public ServiceResult<MigrationStatusResponse> ListSchemaMigrations()
    {
        try
        {
            if (!File.Exists(_connectionFactory.DatabasePath))
            {
                return ServiceResult<MigrationStatusResponse>.Ok(new MigrationStatusResponse
                {
                    CurrentSchemaVersion = 0,
                    PendingCount = _migrations.Count,
                    AppliedMigrations = []
                });
            }

            using var conn = _connectionFactory.OpenReadOnlyConnection();
            var status = ReadMigrationStatus(conn);
            return ServiceResult<MigrationStatusResponse>.Ok(status);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked listing schema migrations.", ex);
            return ServiceResult<MigrationStatusResponse>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error listing schema migrations.", ex);
            return ServiceResult<MigrationStatusResponse>.Fail(
                ErrorCodes.StorageIo,
                "Unable to inspect schema migrations.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger?.LogError("Filesystem error listing schema migrations.", ex);
            return ServiceResult<MigrationStatusResponse>.Fail(
                ErrorCodes.StorageIo,
                "Unable to access local database migrations.");
        }
    }

    public ServiceResult<MigrationStatusResponse> ApplyPendingMigrations()
    {
        IDisposable? workspaceLock = null;
        try
        {
            workspaceLock = _connectionFactory.AcquireWorkspaceLock();

            if (!File.Exists(_connectionFactory.DatabasePath))
            {
                return ServiceResult<MigrationStatusResponse>.Fail(
                    ErrorCodes.StorageIo,
                    "Local workspace database has not been initialized.");
            }

            MigrationStatusResponse beforeStatus;
            List<SchemaMigrationDefinition> pending;
            using (var inspectConn = _connectionFactory.OpenReadOnlyConnection())
            {
                beforeStatus = ReadMigrationStatus(inspectConn);
                pending = _migrations
                    .Where(step => step.Version > beforeStatus.CurrentSchemaVersion)
                    .OrderBy(step => step.Version)
                    .ToList();
            }

            if (pending.Count == 0)
            {
                return ServiceResult<MigrationStatusResponse>.Ok(beforeStatus);
            }

            var targetVersion = pending[^1].Version;
            var preBackupPath = CreatePreMigrationBackup(targetVersion);
            var sanitizedBackupPath = AppLogger.SanitizeText(preBackupPath);

            using var writeConn = _connectionFactory.OpenConnection();
            using var tx = SqliteConnectionFactory.BeginImmediateTransaction(writeConn);
            SchemaMigrationDefinition? failedStep = null;

            try
            {
                SchemaMigrationRunner.ApplySteps(
                    writeConn,
                    tx,
                    pending,
                    _dateProvider.UtcNow,
                    out failedStep);
                tx.Commit();
            }
            catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
            {
                SafeRollback(tx);
                _logger?.LogError("SQLite database locked applying schema migrations.", ex);
                return ServiceResult<MigrationStatusResponse>.Fail(
                    ErrorCodes.DatabaseLocked,
                    "The local workspace database is currently locked. Please try again.");
            }
            catch (Exception ex) when (ex is SqliteException or InvalidOperationException)
            {
                var rolledBack = SafeRollback(tx);
                var failing = failedStep ?? pending[0];
                var safeMessage = AppLogger.SanitizeText(ex.Message);
                _logger?.LogError($"Migration {failing.Name} failed and rolled back cleanly.", ex);

                workspaceLock.Dispose();
                workspaceLock = null;

                _eventBus.Publish(new DomainEventEnvelope
                {
                    EventId = Guid.NewGuid(),
                    EventType = DomainEventTypes.SystemMigrationFailed,
                    OccurredAt = _dateProvider.UtcNow,
                    Source = DomainEventSources.MigrationService,
                    Payload = new Dictionary<string, object?>
                    {
                        ["fromVersion"] = beforeStatus.CurrentSchemaVersion,
                        ["targetVersion"] = failing.Version,
                        ["failedMigrationName"] = failing.Name,
                        ["preMigrationBackupPath"] = sanitizedBackupPath,
                        ["rolledBack"] = rolledBack,
                        ["errorMessage"] = string.IsNullOrWhiteSpace(safeMessage)
                            ? "Migration execution failed."
                            : safeMessage
                    }
                });

                return ServiceResult<MigrationStatusResponse>.Fail(
                    ErrorCodes.MigrationFailed,
                    $"Migration {failing.Name} failed and rolled back cleanly. Pre-migration backup retained.");
            }

            var afterStatus = ReadMigrationStatus(writeConn);

            workspaceLock.Dispose();
            workspaceLock = null;

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.SystemMigrationApplied,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.MigrationService,
                Payload = new Dictionary<string, object?>
                {
                    ["fromVersion"] = beforeStatus.CurrentSchemaVersion,
                    ["toVersion"] = afterStatus.CurrentSchemaVersion,
                    ["preMigrationBackupPath"] = sanitizedBackupPath
                }
            });

            return ServiceResult<MigrationStatusResponse>.Ok(afterStatus);
        }
        catch (TimeoutException ex)
        {
            _logger?.LogError("Timed out acquiring SQLite workspace lock for migrations.", ex);
            return ServiceResult<MigrationStatusResponse>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked during migration.", ex);
            return ServiceResult<MigrationStatusResponse>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            _logger?.LogError("Failed preparing pre-migration backup or accessing database.", ex);
            return ServiceResult<MigrationStatusResponse>.Fail(
                ErrorCodes.StorageIo,
                "Unable to complete schema migration backup or storage operation.");
        }
        finally
        {
            workspaceLock?.Dispose();
        }
    }

    private string CreatePreMigrationBackup(int targetVersion)
    {
        Directory.CreateDirectory(_backupsDirectory);
        var backupPath = Path.Combine(_backupsDirectory, $"pre-v{targetVersion}.db");
        var tempPath = Path.Combine(_backupsDirectory, $".pre-v{targetVersion}.{Guid.NewGuid():N}.tmp");

        try
        {
            var destConnectionString = new SqliteConnectionStringBuilder
            {
                DataSource = tempPath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Pooling = false,
                DefaultTimeout = SqliteConnectionFactory.DefaultCommandTimeoutSeconds
            }.ConnectionString;

            using (var source = _connectionFactory.OpenReadOnlyConnection())
            using (var dest = new SqliteConnection(destConnectionString))
            {
                dest.Open();
                source.BackupDatabase(dest);
            }

            File.Move(tempPath, backupPath, overwrite: true);
            return backupPath;
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
                // Ignore temp cleanup failures on pre-migration staging files.
            }
        }
    }

    private MigrationStatusResponse ReadMigrationStatus(SqliteConnection connection)
    {
        int currentVersion;
        using (var verCmd = connection.CreateCommand())
        {
            verCmd.CommandText = "PRAGMA user_version;";
            currentVersion = Convert.ToInt32(verCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        var applied = new List<MigrationRecord>();
        bool hasTable;
        using (var existsCmd = connection.CreateCommand())
        {
            existsCmd.CommandText =
                "SELECT EXISTS(SELECT 1 FROM sqlite_schema WHERE type = 'table' AND name = 'SchemaMigrations');";
            hasTable = Convert.ToInt32(existsCmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
        }

        if (hasTable)
        {
            using var listCmd = connection.CreateCommand();
            listCmd.CommandText = @"
                SELECT Version, Name, AppliedAt, Checksum
                FROM SchemaMigrations
                ORDER BY Version ASC;";
            using var reader = listCmd.ExecuteReader();
            while (reader.Read())
            {
                applied.Add(new MigrationRecord
                {
                    Version = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    AppliedAt = DateTimeOffset.Parse(
                        reader.GetString(2),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal),
                    Checksum = reader.GetString(3)
                });
            }
        }

        var pendingCount = _migrations.Count(step => step.Version > currentVersion);
        return new MigrationStatusResponse
        {
            CurrentSchemaVersion = currentVersion,
            PendingCount = pendingCount,
            AppliedMigrations = applied
        };
    }

    private bool SafeRollback(SqliteTransaction tx)
    {
        try
        {
            tx.Rollback();
            return true;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning($"Migration transaction rollback warning: {ex.Message}");
            return false;
        }
    }
}
