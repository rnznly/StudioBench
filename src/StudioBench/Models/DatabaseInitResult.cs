namespace StudioBench.Models;

/// <summary>
/// Result metadata emitted by <c>IDatabaseInitializer.Initialize()</c>.
/// </summary>
public sealed class DatabaseInitResult
{
    public string DatabasePath { get; set; } = string.Empty;

    public int SchemaVersion { get; set; }

    public int TableCount { get; set; }

    public bool IsFirstLaunch { get; set; }

    public bool ForeignKeysEnabled { get; set; }
}
