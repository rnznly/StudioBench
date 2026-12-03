namespace StudioBench.Models;

/// <summary>
/// Runtime environment paths and scaffold readiness metadata for P2A bootstrap inspection.
/// </summary>
public sealed class BootstrapRuntimeInfo
{
    public string AppName { get; set; } = "StudioBench";

    public string ContractVersion { get; set; } = "1.0.3-stage1";

    public string TargetFramework { get; set; } = "net8.0-windows";

    public string DatabasePath { get; set; } = string.Empty;

    public string LogPath { get; set; } = string.Empty;

    public string UiPrefsPath { get; set; } = string.Empty;

    public bool SchemaSqlPresent { get; set; }

    public bool FontsDirectoryReady { get; set; }

    public bool IsP2BBackendWired { get; set; }
}
