using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Data;

/// <summary>
/// Initializes and verifies the embedded SQLite database on startup using <c>Data/schema.sql</c>,
/// enforcing workspace locking, restore-marker recovery, layout checks, and programmatic versioning.
/// </summary>
public sealed class DatabaseInitializer : IDatabaseInitializer
{
    public const int CurrentSchemaVersion = ReferenceSchemaValidator.ExpectedSchemaVersion;

    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;
    private readonly string _schemaSqlPath;

    public DatabaseInitializer(
        SqliteConnectionFactory connectionFactory,
        IEventBus eventBus,
        IDateProvider dateProvider,
        IAppLogger? logger = null,
        string? schemaSqlPath = null)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
        _logger = logger;
        _schemaSqlPath = string.IsNullOrWhiteSpace(schemaSqlPath)
            ? Path.Combine(AppContext.BaseDirectory, "Data", "schema.sql")
            : schemaSqlPath;
    }

    public ServiceResult<DatabaseInitResult> Initialize()
    {
        ServiceResult<DatabaseInitResult> outcome;
        IDisposable? workspaceLock = null;
        try
        {
            workspaceLock = _connectionFactory.AcquireWorkspaceLock();

            var (recovered, recoveryError) = RestoreRecoveryGuard.RecoverInterruptedRestoreIfPresent(
                _connectionFactory.DatabasePath);
            if (!recovered)
            {
                _logger?.LogError(recoveryError ?? "Interrupted restore recovery failed.");
                return ServiceResult<DatabaseInitResult>.Fail(
                    ErrorCodes.StorageIo,
                    recoveryError ?? "Database recovery failed.");
            }

            if (!File.Exists(_schemaSqlPath))
            {
                _logger?.LogError("Required Data/schema.sql asset was not found.");
                return ServiceResult<DatabaseInitResult>.Fail(
                    ErrorCodes.StorageIo,
                    "Required database schema definition file is missing.");
            }

            var schemaSql = File.ReadAllText(_schemaSqlPath, Encoding.UTF8);
            var schemaChecksum = ComputeSchemaChecksum(schemaSql);

            var existingFile = new FileInfo(_connectionFactory.DatabasePath);
            outcome = existingFile.Exists && existingFile.Length > 0
                ? InspectExistingDatabase(schemaSql, schemaChecksum)
                : InitializeFreshDatabase(schemaSql, schemaChecksum);
        }
        catch (TimeoutException ex)
        {
            _logger?.LogError("Timed out acquiring SQLite workspace lock.", ex);
            return ServiceResult<DatabaseInitResult>.Fail(
                ErrorCodes.StorageIo,
                "The local workspace database is currently busy.");
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked during database initialization.", ex);
            return ServiceResult<DatabaseInitResult>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error during database initialization.", ex);
            return ServiceResult<DatabaseInitResult>.Fail(
                ErrorCodes.StorageIo,
                "Unable to initialize or verify the local SQLite database.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DirectoryNotFoundException)
        {
            _logger?.LogError("Filesystem error during database initialization.", ex);
            return ServiceResult<DatabaseInitResult>.Fail(
                ErrorCodes.StorageIo,
                "Unable to access the local SQLite database storage path.");
        }
        finally
        {
            workspaceLock?.Dispose();
        }

        if (outcome.IsSuccess && outcome.Data is not null)
        {
            PublishInitializedEvent(outcome.Data);
        }

        return outcome;
    }

    private ServiceResult<DatabaseInitResult> InspectExistingDatabase(
        string referenceSchemaSql,
        string expectedSchemaChecksum)
    {
        using var conn = _connectionFactory.OpenReadOnlyConnection();

        int userVersion;
        int schemaObjectCount;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "PRAGMA user_version;";
            userVersion = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        using (var countCmd = conn.CreateCommand())
        {
            countCmd.CommandText = "SELECT count(*) FROM sqlite_schema;";
            schemaObjectCount = Convert.ToInt32(countCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        if (userVersion > CurrentSchemaVersion)
        {
            _logger?.LogError($"Rejected newer database schema version {userVersion}.");
            return ServiceResult<DatabaseInitResult>.Fail(
                ErrorCodes.StorageIo,
                "The workspace database was created by a newer version of StudioBench and cannot be opened.");
        }

        if (userVersion == 0)
        {
            if (schemaObjectCount > 0)
            {
                _logger?.LogError("Rejected nonempty unversioned SQLite database without modification.");
                return ServiceResult<DatabaseInitResult>.Fail(
                    ErrorCodes.StorageIo,
                    "Existing unversioned database has an unrecognized layout and cannot be initialized safely.");
            }

            if (!ReferenceSchemaValidator.CheckIntegrity(conn))
            {
                _logger?.LogError("Rejected corrupt 0-object SQLite file during pre-initialization check.");
                return ServiceResult<DatabaseInitResult>.Fail(
                    ErrorCodes.StorageIo,
                    "Existing SQLite database failed integrity verification.");
            }

            // Truly empty valid SQLite container file with user_version == 0 and zero schema objects.
            conn.Dispose();
            return InitializeFreshDatabase(referenceSchemaSql, expectedSchemaChecksum);
        }

        if (userVersion != CurrentSchemaVersion)
        {
            _logger?.LogError($"Rejected unsupported SQLite schema version {userVersion}.");
            return ServiceResult<DatabaseInitResult>.Fail(
                ErrorCodes.StorageIo,
                "The workspace database schema version is unrecognized.");
        }

        var (isValid, failureReason) = ReferenceSchemaValidator.ValidateExistingVersion1(
            conn,
            referenceSchemaSql,
            expectedSchemaChecksum);
        if (!isValid)
        {
            _logger?.LogError($"Rejected incompatible v1 database layout: {failureReason}");
            return ServiceResult<DatabaseInitResult>.Fail(
                ErrorCodes.StorageIo,
                "The workspace database layout does not match the expected StudioBench schema.");
        }

        var foreignKeysEnabled = IsForeignKeysEnabled(conn);
        var result = new DatabaseInitResult
        {
            DatabasePath = _connectionFactory.DatabasePath,
            SchemaVersion = CurrentSchemaVersion,
            TableCount = ReferenceSchemaValidator.ExpectedTableCount,
            IsFirstLaunch = false,
            ForeignKeysEnabled = foreignKeysEnabled
        };

        return ServiceResult<DatabaseInitResult>.Ok(result);
    }

    private ServiceResult<DatabaseInitResult> InitializeFreshDatabase(string schemaSql, string schemaChecksum)
    {
        DatabaseInitResult result;
        using (var conn = _connectionFactory.OpenConnection(createDirectory: true))
        {
            using var tx = conn.BeginTransaction();

            using (var ddlCmd = conn.CreateCommand())
            {
                ddlCmd.Transaction = tx;
                ddlCmd.CommandText = schemaSql;
                ddlCmd.ExecuteNonQuery();
            }

            using (var migCmd = conn.CreateCommand())
            {
                migCmd.Transaction = tx;
                migCmd.CommandText = @"
                    INSERT INTO SchemaMigrations (Version, Name, AppliedAt, Checksum)
                    VALUES (@version, @name, @appliedAt, @checksum);";
                migCmd.Parameters.AddWithValue("@version", CurrentSchemaVersion);
                migCmd.Parameters.AddWithValue("@name", "001_InitialSchema");
                migCmd.Parameters.AddWithValue(
                    "@appliedAt",
                    _dateProvider.UtcNow.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
                migCmd.Parameters.AddWithValue("@checksum", schemaChecksum);
                migCmd.ExecuteNonQuery();
            }

            using (var versionCmd = conn.CreateCommand())
            {
                versionCmd.Transaction = tx;
                versionCmd.CommandText = $"PRAGMA user_version = {CurrentSchemaVersion};";
                versionCmd.ExecuteNonQuery();
            }

            int tableCount;
            using (var tblCmd = conn.CreateCommand())
            {
                tblCmd.Transaction = tx;
                tblCmd.CommandText =
                    "SELECT count(*) FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
                tableCount = Convert.ToInt32(tblCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }

            var foreignKeysEnabled = IsForeignKeysEnabled(conn, tx);
            tx.Commit();

            result = new DatabaseInitResult
            {
                DatabasePath = _connectionFactory.DatabasePath,
                SchemaVersion = CurrentSchemaVersion,
                TableCount = tableCount,
                IsFirstLaunch = true,
                ForeignKeysEnabled = foreignKeysEnabled
            };
        }

        return ServiceResult<DatabaseInitResult>.Ok(result);
    }

    private void PublishInitializedEvent(DatabaseInitResult result)
    {
        _eventBus.Publish(new DomainEventEnvelope
        {
            EventId = Guid.NewGuid(),
            EventType = DomainEventTypes.SystemDatabaseInitialized,
            OccurredAt = _dateProvider.UtcNow,
            Source = DomainEventSources.DatabaseInitializer,
            Payload = new Dictionary<string, object?>
            {
                ["databasePath"] = result.DatabasePath,
                ["schemaVersion"] = result.SchemaVersion,
                ["tableCount"] = result.TableCount,
                ["isFirstLaunch"] = result.IsFirstLaunch,
                ["foreignKeysEnabled"] = result.ForeignKeysEnabled
            }
        });
    }

    private static bool IsForeignKeysEnabled(SqliteConnection conn, SqliteTransaction? tx = null)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "PRAGMA foreign_keys;";
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
    }

    internal static string ComputeSchemaChecksum(string schemaSql)
    {
        var normalized = schemaSql.Replace("\r\n", "\n", StringComparison.Ordinal);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized))).ToLowerInvariant();
    }
}
