using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Stage 1 Dashboard KPI aggregation service contract.
/// </summary>
public interface IDashboardService
{
    ServiceResult<DashboardSummary> GetSummary();
}
