using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Exports issue-date-cohort revenue reports to local CSV files.
/// </summary>
public interface IReportExportService
{
    ServiceResult<ExportResult> ExportRevenueCsv(ExportRevenueCsvRequest request);
}
