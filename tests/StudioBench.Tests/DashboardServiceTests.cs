using StudioBench.Models;
using Xunit;

namespace StudioBench.Tests;

public sealed class DashboardServiceTests
{
    [Fact]
    public void GetSummary_FreshDatabase_ReturnsZeroTotalsAndEmptyLists()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        var dashboard = ws.CreateDashboardService();

        var summary = dashboard.GetSummary();

        Assert.True(summary.IsSuccess);
        Assert.NotNull(summary.Data);
        Assert.Equal(0, summary.Data!.ActiveProjectsCount);
        Assert.Equal(0, summary.Data.PendingDeliverablesCount);
        Assert.Equal(0m, summary.Data.TotalUnpaidAmount);
        Assert.Equal(0, summary.Data.OverdueInvoicesCount);
        Assert.Empty(summary.Data.UpcomingDeadlines);
        Assert.Empty(summary.Data.OverdueInvoices);
    }

    [Fact]
    public void GetSummary_UsesDateProviderDeadlinesExcludesDraftPaidVoidAndComputesDecimalTotals()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var client = ws.CreateClientService().CreateClient(new CreateClientRequest { FullName = "Studio Client" }).Data!;

        using (var conn = ws.ConnectionFactory.OpenConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                INSERT INTO Projects (Id, ClientId, Title, Status, AgreedRate, DueDate, CreatedAt) VALUES
                (1, @cid, 'Due Today', 'InProgress', 10050, '2026-06-15', '2026-06-01T00:00:00Z'),
                (2, @cid, 'Due In 7 Days', 'ForReview', 20000, '2026-06-22', '2026-06-01T00:00:00Z'),
                (3, @cid, 'Due In 8 Days', 'InProgress', 30000, '2026-06-23', '2026-06-01T00:00:00Z'),
                (4, @cid, 'Yesterday Active', 'InProgress', 40000, '2026-06-14', '2026-06-01T00:00:00Z'),
                (5, @cid, 'Completed Due Today', 'Completed', 50000, '2026-06-15', '2026-06-01T00:00:00Z');

                INSERT INTO Deliverables (ProjectId, Title, IsCompleted) VALUES
                (1, 'Mockups', 0),
                (1, 'Approved Concept', 1),
                (2, 'Export Assets', 0),
                (5, 'Ignored Completed Project Item', 0);

                INSERT INTO Invoices (Id, ClientId, ProjectId, InvoiceNumber, IssueDate, DueDate, Status, TotalAmount, CurrencySymbol, IssuedPresentationJson) VALUES
                (1, @cid, 1, 'INV-2026-001', '2026-06-01', '2026-06-10', 'Unpaid', 10005, '₱', '{""studioName"":""Studio""}'),
                (2, @cid, 2, 'INV-2026-002', '2026-06-01', '2026-06-14', 'Partial', 50000, '₱', '{""studioName"":""Studio""}'),
                (3, @cid, 3, 'INV-2026-0603', '2026-06-05', '2026-06-25', 'Unpaid', 20000, '₱', '{""studioName"":""Studio""}'),
                (4, @cid, 4, 'INV-2026-004', '2026-05-01', '2026-05-15', 'Draft', 99999, '₱', NULL),
                (5, @cid, 4, 'INV-2026-005', '2026-05-01', '2026-05-15', 'Void', 88888, '₱', '{""studioName"":""Studio""}'),
                (6, @cid, 4, 'INV-2026-006', '2026-05-01', '2026-05-15', 'Paid', 77777, '₱', '{""studioName"":""Studio""}');

                INSERT INTO Payments (InvoiceId, AmountPaid, PaymentDate, PaymentMethod) VALUES
                (2, 12345, '2026-06-10', 'Cash'),
                (6, 77777, '2026-05-10', 'Cash');";
            cmd.Parameters.AddWithValue("@cid", client.Id);
            cmd.ExecuteNonQuery();
        }

        var result = ws.CreateDashboardService().GetSummary();

        Assert.True(result.IsSuccess);
        var s = result.Data!;

        // 4 active projects (1,2,3,4); Project 5 is Completed.
        Assert.Equal(4, s.ActiveProjectsCount);
        // 2 incomplete deliverables on active projects (Projects 1 and 2; Project 5 excluded).
        Assert.Equal(2, s.PendingDeliverablesCount);

        // UpcomingDeadlines strictly within [2026-06-15, 2026-06-22] on InProgress/ForReview: Projects 1 and 2.
        Assert.Equal([1, 2], s.UpcomingDeadlines.Select(p => p.Id).ToArray());
        Assert.Equal(100.50m, s.UpcomingDeadlines[0].AgreedRate);

        // TotalUnpaidAmount = (100.05) + (500.00 - 123.45 = 376.55) + (200.00) = 676.60m (Draft/Void/Paid excluded).
        Assert.Equal(676.60m, s.TotalUnpaidAmount);

        // OverdueInvoices: Invoice 1 (Unpaid past due) and Invoice 2 (Partial past due, preserves Partial + IsOverdue=true).
        Assert.Equal(2, s.OverdueInvoicesCount);
        Assert.Equal([1, 2], s.OverdueInvoices.Select(i => i.Id).ToArray());
        Assert.Equal(InvoiceStatus.Partial, s.OverdueInvoices[1].Status);
        Assert.True(s.OverdueInvoices[1].IsOverdue);
        Assert.Equal(376.55m, s.OverdueInvoices[1].RemainingBalance);
    }
}
