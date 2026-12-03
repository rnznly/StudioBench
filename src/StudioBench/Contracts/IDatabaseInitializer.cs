using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Initializes and verifies the embedded SQLite database on startup using <c>Data/schema.sql</c>.
/// </summary>
public interface IDatabaseInitializer
{
    ServiceResult<DatabaseInitResult> Initialize();
}
