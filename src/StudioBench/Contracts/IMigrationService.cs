using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Inspects and applies forward SQLite <c>PRAGMA user_version</c> schema migrations safely.
/// </summary>
public interface IMigrationService
{
    ServiceResult<MigrationStatusResponse> ListSchemaMigrations();

    ServiceResult<MigrationStatusResponse> ApplyPendingMigrations();
}
