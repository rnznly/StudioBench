using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data.Repositories;
using StudioBench.Models;

namespace StudioBench.Services;

/// <summary>
/// Stage 1 Dashboard KPI aggregation and deadline/overdue summary service.
/// </summary>
public sealed class DashboardService : IDashboardService
{
    private readonly DashboardRepository _repository;
    private readonly IAppLogger? _logger;

    public DashboardService(DashboardRepository repository, IAppLogger? logger = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger;
    }

    public ServiceResult<DashboardSummary> GetSummary()
    {
        try
        {
            return ServiceResult<DashboardSummary>.Ok(_repository.GetSummary());
        }
        catch (SqliteException ex)
        {
            _logger?.LogError("SQLite error loading dashboard summary.", ex);
            return ServiceResult<DashboardSummary>.Fail(
                ErrorCodes.StorageIo,
                "Unable to load dashboard summary.");
        }
    }
}
