namespace StudioBench.Models;

/// <summary>
/// Aggregated KPI metrics and action lists rendered on the StudioBench Dashboard.
/// </summary>
public sealed class DashboardSummary
{
    public int ActiveProjectsCount { get; set; }

    public int PendingDeliverablesCount { get; set; }

    public decimal TotalUnpaidAmount { get; set; }

    public int OverdueInvoicesCount { get; set; }

    public IReadOnlyList<Project> UpcomingDeadlines { get; set; } = Array.Empty<Project>();

    public IReadOnlyList<Invoice> OverdueInvoices { get; set; } = Array.Empty<Invoice>();
}
