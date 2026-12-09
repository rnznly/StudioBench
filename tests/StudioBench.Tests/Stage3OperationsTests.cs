using System.IO.Compression;
using StudioBench.Contracts;
using StudioBench.Forms.Views;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.UI;
using Xunit;

namespace StudioBench.Tests;

public sealed class Stage3OperationsTests
{
    [Fact]
    public void RevenueCsvExport_UsesInclusiveIssueDateCohortAndNeutralizesFormulaText()
    {
        using var workspace = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var clients = workspace.CreateClientService();
        var projects = workspace.CreateProjectService();
        var invoices = workspace.CreateInvoiceService();
        var client = clients.CreateClient(new CreateClientRequest
        {
            FullName = "=HYPERLINK(\"https://bad.example\",\"click\")",
            Notes = "+SUM(1,1)\nsecond line"
        }).Data!;
        var project = projects.CreateProject(new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "-Unsafe project",
            Status = ProjectStatus.InProgress
        }).Data!;

        var partial = CreateInvoice(
            invoices,
            client.Id,
            project.Id,
            new DateOnly(2026, 6, 1),
            10m);
        Assert.True(invoices.RecordPayment(partial.Id, new RecordPaymentRequest
        {
            AmountPaid = 2m,
            PaymentDate = new DateOnly(2026, 6, 10),
            PaymentMethod = PaymentMethod.Cash
        }).IsSuccess);

        _ = CreateInvoice(invoices, client.Id, null, new DateOnly(2026, 6, 30), 12m);
        var voided = CreateInvoice(invoices, client.Id, null, new DateOnly(2026, 6, 15), 4m);
        Assert.True(invoices.VoidInvoice(voided.Id, "Cancelled").IsSuccess);
        _ = CreateInvoice(invoices, client.Id, null, new DateOnly(2026, 6, 15), 5m, CreateInvoiceStatus.Draft);
        _ = CreateInvoice(invoices, client.Id, null, new DateOnly(2026, 7, 1), 7m);

        var exporter = new ReportExportService(
            invoices,
            clients,
            projects,
            workspace.EventBus,
            workspace.DateProvider,
            workspace.Logger);
        var outputPath = Path.Combine(workspace.RootDirectory, "nested", "revenue.csv");
        var result = exporter.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 30),
            OutputPath = outputPath
        });

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(2, result.Data!.RowCount);
        var csv = File.ReadAllText(outputPath);
        Assert.StartsWith(
            "InvoiceNumber,IssueDate,DueDate,ClientName,ProjectTitle,Status,TotalAmount,AmountPaid,RemainingBalance,ClientNotes",
            csv);
        Assert.Contains("'=HYPERLINK", csv);
        Assert.Contains("'-Unsafe project", csv);
        Assert.Contains("'+SUM(1,1)", csv);
        Assert.Contains("\"'-Unsafe project\"", csv);
        Assert.Contains(Environment.NewLine, csv);
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(outputPath)!, ".revenue.csv.*.tmp"));

        var exportedEvent = Assert.Single(
            workspace.PublishedEvents,
            item => item.EventType == DomainEventTypes.ReportRevenueCsvExported);
        Assert.Equal(2, Assert.IsType<int>(exportedEvent.Payload["rowCount"]));
        Assert.Equal(2m, Assert.IsType<decimal>(exportedEvent.Payload["totalCollected"]));

        var includeVoided = exporter.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = new DateOnly(2026, 6, 1),
            ToDate = new DateOnly(2026, 6, 30),
            IncludeVoided = true,
            OutputPath = Path.Combine(workspace.RootDirectory, "revenue-with-voids.csv")
        });
        Assert.True(includeVoided.IsSuccess, includeVoided.Error?.Message);
        Assert.Equal(3, includeVoided.Data!.RowCount);

        var invalidRange = exporter.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = new DateOnly(2026, 6, 30),
            ToDate = new DateOnly(2026, 6, 1),
            OutputPath = Path.Combine(workspace.RootDirectory, "invalid.csv")
        });
        Assert.Equal(ErrorCodes.InvalidDateRange, invalidRange.Error!.ErrorCode);

        var emptyRange = exporter.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = new DateOnly(1990, 1, 1),
            ToDate = new DateOnly(1990, 1, 31),
            OutputPath = Path.Combine(workspace.RootDirectory, "empty.csv")
        });
        Assert.Equal(ErrorCodes.EmptyExportDataset, emptyRange.Error!.ErrorCode);
        var voidOnlyRange = exporter.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = new DateOnly(2026, 6, 15),
            ToDate = new DateOnly(2026, 6, 15),
            OutputPath = Path.Combine(workspace.RootDirectory, "void-only.csv")
        });
        Assert.Equal(ErrorCodes.EmptyExportDataset, voidOnlyRange.Error!.ErrorCode);
    }

    [Fact]
    public void InvoicesView_ValidatesRevenueRangeInlineAndExportsThroughButton()
    {
        using var workspace = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);
        var clients = workspace.CreateClientService();
        var projects = workspace.CreateProjectService();
        var invoices = workspace.CreateInvoiceService();
        var pdf = workspace.CreatePdfExportService();
        var client = clients.CreateClient(new CreateClientRequest { FullName = "CSV UI Client" }).Data!;
        _ = CreateInvoice(invoices, client.Id, null, new DateOnly(2026, 6, 15), 25m);
        var exporter = new ReportExportService(
            invoices,
            clients,
            projects,
            workspace.EventBus,
            workspace.DateProvider,
            workspace.Logger);

        using var view = new InvoicesView(
            invoices,
            pdf,
            clients,
            projects,
            workspace.EventBus,
            workspace.DateProvider,
            reportExportService: exporter);
        view.SetRevenueExportInputsForTest(new DateOnly(2026, 6, 20), new DateOnly(2026, 6, 1), false);
        view.TriggerRevenueCsvExportForTest(Path.Combine(workspace.RootDirectory, "invalid-ui.csv"));
        Assert.Contains("cannot be earlier", view.CsvValidationTextForTest, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(Path.Combine(workspace.RootDirectory, "invalid-ui.csv")));

        view.SetRevenueExportInputsForTest(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30), false);
        var outputPath = Path.Combine(workspace.RootDirectory, "ui-export.csv");
        view.TriggerRevenueCsvExportForTest(outputPath);
        Assert.True(File.Exists(outputPath));
        Assert.Contains("CSV EXPORTED", view.CsvValidationTextForTest);
    }

    [Fact]
    public void FirstLaunchCheckAndDiagnosticsExport_ReportReadinessAndRedactUserPaths()
    {
        using var workspace = new TestWorkspace();
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var health = workspace.CreateDatabaseHealthService();
        var missingDbHealth = new DatabaseHealthService(
            new StudioBench.Data.SqliteConnectionFactory(Path.Combine(workspace.RootDirectory, "missing.db")),
            workspace.Logger,
            eventBus: workspace.EventBus);
        var missingDbCheck = missingDbHealth.VerifyFirstLaunchSetup();
        Assert.True(missingDbCheck.IsSuccess);
        Assert.False(missingDbCheck.Data!.Passed);
        Assert.False(missingDbCheck.Data.DatabaseFileCreated);
        var verification = health.VerifyFirstLaunchSetup();
        Assert.True(verification.IsSuccess);
        Assert.True(verification.Data!.Passed);
        Assert.Equal(8, verification.Data.TableCount);
        Assert.Contains(
            workspace.PublishedEvents,
            item => item.EventType == DomainEventTypes.SystemFirstLaunchVerified);

        File.WriteAllText(
            workspace.LogPath,
            @"User file: C:\Users\private-name\AppData\Local\StudioBench\app.log");
        var diagnostics = new AppDiagnosticsService(
            health,
            workspace.EventBus,
            workspace.DateProvider,
            workspace.Logger,
            workspace.LogPath);
        var version = diagnostics.GetAppVersionInfo();
        Assert.True(version.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(version.Data!.AppVersion));

        var outputPath = Path.Combine(workspace.RootDirectory, "diagnostics.zip");
        var export = diagnostics.ExportDiagnosticsBundle(new ExportDiagnosticsBundleRequest { OutputPath = outputPath });
        Assert.True(export.IsSuccess, export.Error?.Message);
        using var archive = ZipFile.OpenRead(outputPath);
        var healthEntry = Assert.IsType<ZipArchiveEntry>(archive.GetEntry("health.json"));
        using (var healthReader = new StreamReader(healthEntry.Open()))
        {
            var healthJson = healthReader.ReadToEnd();
            Assert.Contains("\"appName\"", healthJson, StringComparison.Ordinal);
            Assert.Contains("\"appVersion\"", healthJson, StringComparison.Ordinal);
            Assert.Contains("\"runtimeTarget\"", healthJson, StringComparison.Ordinal);
            Assert.Contains("\"deploymentMode\"", healthJson, StringComparison.Ordinal);
        }
        var logEntry = Assert.IsType<ZipArchiveEntry>(archive.GetEntry("app.log"));
        using var reader = new StreamReader(logEntry.Open());
        var logText = reader.ReadToEnd();
        Assert.DoesNotContain("private-name", logText, StringComparison.Ordinal);
        Assert.Contains("<redacted>", logText, StringComparison.Ordinal);
        Assert.Contains(
            workspace.PublishedEvents,
            item => item.EventType == DomainEventTypes.SystemDiagnosticsExported);

        foreach (var extension in new[] { ".txt", ".log" })
        {
            var textPath = Path.Combine(workspace.RootDirectory, "nested", $"diagnostics{extension}");
            var textExport = diagnostics.ExportDiagnosticsBundle(
                new ExportDiagnosticsBundleRequest { OutputPath = textPath });
            Assert.True(textExport.IsSuccess, textExport.Error?.Message);
            var textBundle = File.ReadAllText(textPath);
            Assert.Contains("\"appName\"", textBundle, StringComparison.Ordinal);
            Assert.Contains("\"appVersion\"", textBundle, StringComparison.Ordinal);
            Assert.Contains("\"runtimeTarget\"", textBundle, StringComparison.Ordinal);
            Assert.Contains("\"deploymentMode\"", textBundle, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ExportServices_ValidateOutputPathsBeforeEmptyDataset()
    {
        using var workspace = new TestWorkspace();
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);
        var clients = workspace.CreateClientService();
        var projects = workspace.CreateProjectService();
        var invoices = workspace.CreateInvoiceService();
        var exporter = new ReportExportService(invoices, clients, projects, workspace.EventBus);
        var invalidCsv = exporter.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = new DateOnly(2020, 1, 1),
            ToDate = new DateOnly(2020, 1, 31),
            OutputPath = Path.Combine(workspace.RootDirectory, "invalid.txt")
        });
        Assert.Equal(ErrorCodes.ValidationFailed, invalidCsv.Error?.ErrorCode);
        Assert.Contains(invalidCsv.Error!.FieldErrors!, error => error.Rule == "PATTERN");

        var health = workspace.CreateDatabaseHealthService();
        var diagnostics = new AppDiagnosticsService(health, workspace.EventBus, logFilePath: workspace.LogPath);
        var invalidDiagnostics = diagnostics.ExportDiagnosticsBundle(new ExportDiagnosticsBundleRequest
        {
            OutputPath = Path.Combine(workspace.RootDirectory, "invalid.csv")
        });
        Assert.Equal(ErrorCodes.ValidationFailed, invalidDiagnostics.Error?.ErrorCode);
        Assert.Contains(invalidDiagnostics.Error!.FieldErrors!, error => error.Rule == "PATTERN");

        var nestedCsv = exporter.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = new DateOnly(2026, 1, 1),
            ToDate = new DateOnly(2026, 12, 31),
            OutputPath = Path.Combine(workspace.RootDirectory, "nested", "revenue.csv")
        });
        Assert.Equal(ErrorCodes.EmptyExportDataset, nestedCsv.Error?.ErrorCode);
    }

    [Fact]
    public void SettingsView_TriggersVersionFirstLaunchAndDiagnosticsActions_AndDisposesCleanly()
    {
        using var workspace = new TestWorkspace();
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);
        var health = workspace.CreateDatabaseHealthService();
        var diagnostics = new AppDiagnosticsService(
            health,
            workspace.EventBus,
            workspace.DateProvider,
            workspace.Logger,
            workspace.LogPath);
        using var theme = new ThemeManager(logger: workspace.Logger, hookSystemEvents: false);
        using var view = new SettingsView(
            workspace.CreateStudioService(),
            new AppBootstrapService(
                workspace.RootDirectory,
                eventBus: workspace.EventBus,
                isP2BBackendWired: true),
            workspace.EventBus,
            theme,
            workspace.Logger,
            appDiagnosticsService: diagnostics,
            databaseHealthService: health);

        Assert.Contains("APP VERSION", view.AppVersionTextForTest);
        Assert.Contains("DB SCHEMA", view.AppVersionTextForTest);
        Assert.DoesNotContain("unavailable", view.AppVersionTextForTest, StringComparison.OrdinalIgnoreCase);
        view.TriggerFirstLaunchCheckForTest();
        Assert.Contains("SELF-CHECK PASSED", view.SelfCheckResultTextForTest);

        var outputPath = Path.Combine(workspace.RootDirectory, "settings-diagnostics.txt");
        view.TriggerDiagnosticsExportForTest(outputPath);
        Assert.True(File.Exists(outputPath));
        Assert.Contains("DIAGNOSTICS EXPORTED", view.DiagnosticsResultTextForTest);
    }

    private static Invoice CreateInvoice(
        IInvoiceService invoices,
        int clientId,
        int? projectId,
        DateOnly issueDate,
        decimal amount,
        CreateInvoiceStatus status = CreateInvoiceStatus.Unpaid) =>
        invoices.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = clientId,
            ProjectId = projectId,
            IssueDate = issueDate,
            DueDate = issueDate.AddDays(30),
            Status = status,
            Items = [new InvoiceItemInput { Description = "Service", Quantity = 1, UnitPrice = amount }]
        }).Data!;
}
