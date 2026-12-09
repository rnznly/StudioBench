namespace StudioBench.Models;

public sealed class FirstLaunchVerificationResult
{
    public bool Passed { get; set; }

    public bool DatabaseFileCreated { get; set; }

    public bool ForeignKeysEnabled { get; set; }

    public bool IntegrityCheckOk { get; set; }

    public int TableCount { get; set; }

    public bool StudioProfileSeeded { get; set; }
}

public sealed class AppVersionInfo
{
    public string AppName { get; set; } = "StudioBench";

    public string AppVersion { get; set; } = string.Empty;

    public string RuntimeTarget { get; set; } = string.Empty;

    public string DeploymentMode { get; set; } = string.Empty;

    public int SchemaVersion { get; set; }

    public string DatabasePath { get; set; } = string.Empty;
}

public sealed class ExportRevenueCsvRequest
{
    public DateOnly FromDate { get; set; }

    public DateOnly ToDate { get; set; }

    public string OutputPath { get; set; } = string.Empty;

    public bool IncludeVoided { get; set; }
}

public sealed class ExportDiagnosticsBundleRequest
{
    public string OutputPath { get; set; } = string.Empty;
}
