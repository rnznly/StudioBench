using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;

namespace StudioBench.Services;

/// <summary>
/// Stage 2 local SQLite database health diagnostics service (<c>GET /system/health</c>).
/// </summary>
public sealed class DatabaseHealthService : IDatabaseHealthService
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IAppLogger? _logger;
    private readonly string _schemaSqlPath;

    public DatabaseHealthService(
        SqliteConnectionFactory connectionFactory,
        IAppLogger? logger = null,
        string? schemaSqlPath = null)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _logger = logger;
        _schemaSqlPath = string.IsNullOrWhiteSpace(schemaSqlPath)
            ? Path.Combine(AppContext.BaseDirectory, "Data", "schema.sql")
            : schemaSqlPath;
    }

    public ServiceResult<SystemHealth> GetSystemHealth()
    {
        try
        {
            if (!File.Exists(_connectionFactory.DatabasePath))
            {
                return ServiceResult<SystemHealth>.Ok(new SystemHealth
                {
                    Status = SystemHealthStatus.Degraded,
                    DatabasePath = _connectionFactory.DatabasePath,
                    SchemaVersion = 0,
                    ForeignKeysEnabled = false,
                    TableCount = 0
                });
            }

            using var conn = _connectionFactory.OpenReadOnlyConnection();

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
                tblCmd.CommandText =
                    "SELECT count(*) FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
                tableCount = Convert.ToInt32(tblCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }

            var layoutValid = tableCount == ReferenceSchemaValidator.ExpectedTableCount && version >= 1;
            if (layoutValid && File.Exists(_schemaSqlPath) && version == ReferenceSchemaValidator.ExpectedSchemaVersion)
            {
                var sql = File.ReadAllText(_schemaSqlPath, Encoding.UTF8);
                var checksum = DatabaseInitializer.ComputeSchemaChecksum(sql);
                var (isValid, _) = ReferenceSchemaValidator.ValidateExistingVersion1(conn, sql, checksum);
                layoutValid = isValid;
            }

            return ServiceResult<SystemHealth>.Ok(new SystemHealth
            {
                Status = fkEnabled && layoutValid ? SystemHealthStatus.Healthy : SystemHealthStatus.Degraded,
                DatabasePath = _connectionFactory.DatabasePath,
                SchemaVersion = version,
                ForeignKeysEnabled = fkEnabled,
                TableCount = tableCount
            });
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("SQLite database locked checking system health.", ex);
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error checking system health.", ex);
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.StorageIo,
                "Unable to inspect local database health.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger?.LogError("Filesystem error checking system health.", ex);
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.StorageIo,
                "Unable to access local database health.");
        }
    }
}
