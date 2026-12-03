namespace StudioBench.Models;

/// <summary>
/// File export metadata returned after writing a backup database or PDF document to disk.
/// </summary>
public sealed class ExportResult
{
    public string OutputPath { get; set; } = string.Empty;

    public long BytesWritten { get; set; }

    public int? RowCount { get; set; }
}
