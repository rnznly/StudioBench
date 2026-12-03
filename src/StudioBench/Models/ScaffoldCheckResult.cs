namespace StudioBench.Models;

/// <summary>
/// Result payload returned by <c>IAppBootstrapService.VerifyScaffold()</c>.
/// </summary>
public sealed class ScaffoldCheckResult
{
    public bool Passed { get; set; }

    public bool DataDirectoryReady { get; set; }

    public bool SchemaSqlCopied { get; set; }

    public bool EventBusRegistered { get; set; }

    public bool LoggerWritable { get; set; }

    public DateTimeOffset CheckedAt { get; set; }

    public IReadOnlyList<string> Notes { get; set; } = Array.Empty<string>();
}
