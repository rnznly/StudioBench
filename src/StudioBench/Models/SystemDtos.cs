namespace StudioBench.Models;

/// <summary>
/// Local database readiness statuses reported by <c>IDatabaseHealthService</c>.
/// </summary>
public enum SystemHealthStatus
{
    Healthy = 0,
    Degraded = 1
}

/// <summary>
/// Stage 2 local database health diagnostic summary.
/// </summary>
public sealed class SystemHealth
{
    public SystemHealthStatus Status { get; set; } = SystemHealthStatus.Healthy;

    public string DatabasePath { get; set; } = string.Empty;

    public int SchemaVersion { get; set; } = 1;

    public bool ForeignKeysEnabled { get; set; }

    public int TableCount { get; set; }
}

/// <summary>
/// Stage 2 payload for staging and restoring a local SQLite backup file.
/// </summary>
public sealed class RestoreDatabaseRequest
{
    public string SourceBackupPath { get; set; } = string.Empty;
}
