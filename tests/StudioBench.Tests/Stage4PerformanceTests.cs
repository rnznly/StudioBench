using System.Diagnostics;
using System.Runtime.InteropServices;
using Xunit;
using Xunit.Abstractions;

namespace StudioBench.Tests;

public sealed class Stage4PerformanceTests(ITestOutputHelper output)
{
    [Fact]
    public void PopulatedWorkspace_MeetsInitializationAndWarmQueryBudgets()
    {
        var today = new DateOnly(2026, 1, 15);
        using var fixture = new TestWorkspace(today);
        Assert.True(fixture.DatabaseInitializer.Initialize().IsSuccess);

        using (var connection = fixture.ConnectionFactory.OpenConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "benchmark.sql"));
            command.ExecuteNonQuery();

            command.CommandText = "SELECT sqlite_version()";
            output.WriteLine($"{RuntimeInformation.OSDescription}, {RuntimeInformation.ProcessArchitecture}, " +
                $"{RuntimeInformation.FrameworkDescription}, SQLite {command.ExecuteScalar()}");

            command.CommandText = """
                SELECT (SELECT COUNT(*) FROM Clients), (SELECT COUNT(*) FROM Projects),
                       (SELECT COUNT(*) FROM Deliverables), (SELECT COUNT(*) FROM Invoices),
                       (SELECT COUNT(*) FROM InvoiceItems), (SELECT COUNT(*) FROM Payments);
                """;
            using var counts = command.ExecuteReader();
            Assert.True(counts.Read());
            Assert.Equal(new[] { 100, 200, 300, 150, 150, 100 },
                Enumerable.Range(0, 6).Select(counts.GetInt32));
        }

        for (var trial = 1; trial <= 5; trial++)
        {
            using var workspace = new TestWorkspace(today);
            Assert.True(fixture.CreateStudioService().ExportBackup(workspace.DatabasePath).IsSuccess);
            var start = Stopwatch.GetTimestamp();
            var initialized = workspace.DatabaseInitializer.Initialize();
            var overdue = workspace.CreateInvoiceService().RefreshOverdueStatuses();
            var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            output.WriteLine($"Populated database initialization and overdue refresh {trial}: {elapsed:F2} ms");
            Assert.True(initialized.IsSuccess, initialized.Error?.Message);
            Assert.True(overdue.IsSuccess, overdue.Error?.Message);
            Assert.True(elapsed < 1500, $"Initialization took {elapsed:F2} ms.");
        }

        var clients = fixture.CreateClientService();
        var projects = fixture.CreateProjectService();
        var invoices = fixture.CreateInvoiceService();
        var dashboard = fixture.CreateDashboardService();
        Measure("DashboardSummary", () => dashboard.GetSummary().IsSuccess);
        Measure("ListClients", () => clients.ListClients().Data?.Count == 100);
        Measure("ListProjects", () => projects.ListProjects().Data?.Count == 200);
        Measure("ListInvoices", () => invoices.ListInvoices().Data?.Count == 150);
    }

    private void Measure(string name, Func<bool> query)
    {
        for (var i = 0; i < 5; i++)
        {
            Assert.True(query(), name);
        }

        var durations = new double[100];
        for (var i = 0; i < durations.Length; i++)
        {
            var start = Stopwatch.GetTimestamp();
            var succeeded = query();
            durations[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            Assert.True(succeeded, name);
        }

        Array.Sort(durations);
        var p95 = durations[94];
        output.WriteLine($"{name} p95: {p95:F2} ms");
        Assert.True(p95 < 500, $"{name} p95 took {p95:F2} ms.");
    }
}
