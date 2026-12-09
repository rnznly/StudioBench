namespace StudioBench.Models;

public sealed class MigrationRecord
{
    public int Version { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTimeOffset AppliedAt { get; set; }

    public string Checksum { get; set; } = string.Empty;
}

public sealed class MigrationStatusResponse
{
    public int CurrentSchemaVersion { get; set; }

    public int PendingCount { get; set; }

    public List<MigrationRecord> AppliedMigrations { get; set; } = [];
}

public sealed class SeedDemoRequest
{
    public bool ForceReset { get; set; }

    public bool IncludeOverdueSample { get; set; } = true;
}

public sealed class SeedDemoResult
{
    public int ClientsSeeded { get; set; }

    public int ProjectsSeeded { get; set; }

    public int InvoicesSeeded { get; set; }

    public int PaymentsSeeded { get; set; }
}

public sealed class ClearDemoResult
{
    public int ClientsDeleted { get; set; }

    public int ProjectsDeleted { get; set; }

    public int InvoicesDeleted { get; set; }

    public int PaymentsDeleted { get; set; }
}

public sealed class ReleaseManifest
{
    public string AppVersion { get; set; } = string.Empty;

    public string InstallerFileName { get; set; } = string.Empty;

    public string Sha256Checksum { get; set; } = string.Empty;

    public string ReleaseTag { get; set; } = string.Empty;

    public DateTimeOffset InstalledAt { get; set; }
}
