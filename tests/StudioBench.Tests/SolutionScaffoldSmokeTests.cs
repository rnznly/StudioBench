using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Forms;
using StudioBench.Models;
using StudioBench.Services;
using Xunit;

namespace StudioBench.Tests;

public sealed class SolutionScaffoldSmokeTests
{
    [Fact]
    public void FrozenCodeCatalogs_MatchExactStage4CountsAndValues()
    {
        Assert.Equal(14, ErrorCodes.All.Count);
        Assert.Contains("ERR_VALIDATION_FAILED", ErrorCodes.All);
        Assert.Contains("ERR_NOT_FOUND", ErrorCodes.All);
        Assert.Contains("ERR_DUPLICATE_INVOICE_NO", ErrorCodes.All);
        Assert.Contains("ERR_ENTITY_IN_USE", ErrorCodes.All);
        Assert.Contains("ERR_INVOICE_EMPTY", ErrorCodes.All);
        Assert.Contains("ERR_OVERPAYMENT_NOT_ALLOWED", ErrorCodes.All);
        Assert.Contains("ERR_INVALID_STATE_TRANSITION", ErrorCodes.All);
        Assert.Contains("ERR_INVALID_BACKUP_FILE", ErrorCodes.All);
        Assert.Contains("ERR_DATABASE_LOCKED", ErrorCodes.All);
        Assert.Contains(ErrorCodes.InvalidDateRange, ErrorCodes.All);
        Assert.Contains(ErrorCodes.EmptyExportDataset, ErrorCodes.All);
        Assert.Contains(ErrorCodes.WorkspaceNotEmpty, ErrorCodes.All);
        Assert.Contains(ErrorCodes.MigrationFailed, ErrorCodes.All);
        Assert.Contains("ERR_STORAGE_IO", ErrorCodes.All);

        Assert.Equal(9, ValidationRuleCodes.All.Count);
        Assert.Contains("REQUIRED", ValidationRuleCodes.All);
        Assert.Contains("MIN_LENGTH", ValidationRuleCodes.All);
        Assert.Contains("MAX_LENGTH", ValidationRuleCodes.All);
        Assert.Contains("RANGE", ValidationRuleCodes.All);
        Assert.Contains("PATTERN", ValidationRuleCodes.All);
        Assert.Contains("DATE_ORDER", ValidationRuleCodes.All);
        Assert.Contains("MIN_ITEMS", ValidationRuleCodes.All);
        Assert.Contains("REQUIRED_TABLES", ValidationRuleCodes.All);
        Assert.Contains("EMPTY_DATASET", ValidationRuleCodes.All);

        Assert.Equal(32, DomainEventTypes.All.Count);
        Assert.Equal(10, DomainEventSources.All.Count);
        Assert.Equal(
            [
                "DatabaseInitializer",
                "MigrationService",
                "DemoSeedService",
                "AppLogger",
                "StudioService",
                "ClientService",
                "ProjectService",
                "InvoiceService",
                "PdfExportService",
                "ReportExportService"
            ],
            DomainEventSources.All);
    }

    [Fact]
    public void DomainModels_UseExpectedDefaultsAndConstraints()
    {
        var envelope = new DomainEventEnvelope
        {
            EventId = Guid.NewGuid(),
            EventType = DomainEventTypes.StudioProfileUpdated,
            OccurredAt = DateTimeOffset.UtcNow,
            Source = DomainEventSources.StudioService,
            CorrelationId = null
        };
        Assert.Equal("4.0", envelope.SchemaVersion);

        var camelCaseOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var serializedWithoutCorrelation = JsonSerializer.Serialize(envelope, camelCaseOptions);
        Assert.DoesNotContain("correlationId", serializedWithoutCorrelation, StringComparison.Ordinal);

        envelope.CorrelationId = Guid.NewGuid();
        var serializedWithCorrelation = JsonSerializer.Serialize(envelope, camelCaseOptions);
        Assert.Contains("\"correlationId\"", serializedWithCorrelation, StringComparison.Ordinal);

        var profile = new StudioProfile();
        Assert.Equal(1, profile.Id);
        Assert.Equal("₱", profile.CurrencySymbol);
        Assert.False(profile.IsConfigured);

        profile.OwnerName = "Sam Hambunan";
        Assert.True(profile.IsConfigured);

        var profileIdSetter = typeof(StudioProfile).GetProperty(nameof(StudioProfile.Id))!.SetMethod!;
        Assert.Contains(typeof(IsExternalInit), profileIdSetter.ReturnParameter.GetRequiredCustomModifiers());

        var profileRequest = new UpdateStudioProfileRequest();
        Assert.Equal(string.Empty, profileRequest.StudioName);
        Assert.Equal(string.Empty, profileRequest.OwnerName);
        Assert.Equal("₱", profileRequest.CurrencySymbol);

        var exportResult = new ExportResult();
        Assert.Equal(string.Empty, exportResult.OutputPath);
        Assert.Equal(0L, exportResult.BytesWritten);
        Assert.Null(exportResult.RowCount);

        var client = new Client();
        Assert.Equal(0, client.ActiveProjectsCount);

        var projectRequest = new CreateProjectRequest();
        Assert.Equal(ProjectStatus.Lead, projectRequest.Status);
        Assert.Equal(3, projectRequest.MaxRevisions);

        var invoiceRequest = new CreateInvoiceRequest();
        Assert.Equal(CreateInvoiceStatus.Draft, invoiceRequest.Status);
        Assert.Equal([CreateInvoiceStatus.Draft, CreateInvoiceStatus.Unpaid], Enum.GetValues<CreateInvoiceStatus>());

        var invoice = new Invoice();
        Assert.Equal("₱", invoice.CurrencySymbol);

        Assert.Equal("1.0.3-stage4", new BootstrapRuntimeInfo().ContractVersion);
        Assert.Equal("1.0.3-stage4", new ContractCatalog().ContractVersion);
    }

    [Fact]
    public void FrozenServiceSignatures_IncludeReconciledStage2Contracts()
    {
        Assert.Equal(
            typeof(ServiceResult<StudioProfile>),
            typeof(IStudioService).GetMethod(nameof(IStudioService.UpdateProfile), [typeof(UpdateStudioProfileRequest)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<ExportResult>),
            typeof(IStudioService).GetMethod(nameof(IStudioService.ExportBackup), [typeof(string)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<SystemHealth>),
            typeof(IStudioService).GetMethod(nameof(IStudioService.RestoreDatabaseBackup), [typeof(string)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<Client>),
            typeof(IClientService).GetMethod(nameof(IClientService.UnarchiveClient), [typeof(int)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<ClientFinancialSummary>),
            typeof(IClientService).GetMethod(nameof(IClientService.GetClientSummary), [typeof(int)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<Project>),
            typeof(IProjectService).GetMethod(nameof(IProjectService.GetProjectById), [typeof(int)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult),
            typeof(IProjectService).GetMethod(nameof(IProjectService.DeleteDeliverable), [typeof(int)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<Invoice>),
            typeof(IInvoiceService).GetMethod(nameof(IInvoiceService.UpdateDraftInvoice), [typeof(int), typeof(CreateInvoiceRequest)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<Invoice>),
            typeof(IInvoiceService).GetMethod(nameof(IInvoiceService.VoidInvoice), [typeof(int), typeof(string)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<int>),
            typeof(IInvoiceService).GetMethod(nameof(IInvoiceService.RefreshOverdueStatuses), Type.EmptyTypes)!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<ExportResult>),
            typeof(IPdfExportService).GetMethod(nameof(IPdfExportService.ExportInvoicePdf), [typeof(int), typeof(string)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<SystemHealth>),
            typeof(IDatabaseHealthService).GetMethod(nameof(IDatabaseHealthService.GetSystemHealth), Type.EmptyTypes)!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<FirstLaunchVerificationResult>),
            typeof(IDatabaseHealthService).GetMethod(nameof(IDatabaseHealthService.VerifyFirstLaunchSetup), Type.EmptyTypes)!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<ExportResult>),
            typeof(IReportExportService).GetMethod(nameof(IReportExportService.ExportRevenueCsv), [typeof(ExportRevenueCsvRequest)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<AppVersionInfo>),
            typeof(IAppDiagnosticsService).GetMethod(nameof(IAppDiagnosticsService.GetAppVersionInfo), Type.EmptyTypes)!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<MigrationStatusResponse>),
            typeof(IMigrationService).GetMethod(nameof(IMigrationService.ListSchemaMigrations), Type.EmptyTypes)!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<MigrationStatusResponse>),
            typeof(IMigrationService).GetMethod(nameof(IMigrationService.ApplyPendingMigrations), Type.EmptyTypes)!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<SeedDemoResult>),
            typeof(IDemoSeedService).GetMethod(nameof(IDemoSeedService.SeedDemoWorkspace), [typeof(SeedDemoRequest)])!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<ClearDemoResult>),
            typeof(IDemoSeedService).GetMethod(nameof(IDemoSeedService.ClearDemoWorkspace), Type.EmptyTypes)!.ReturnType);
        Assert.Equal(
            typeof(ServiceResult<ReleaseManifest>),
            typeof(IReleaseManifestService).GetMethod(nameof(IReleaseManifestService.GetReleaseManifest), Type.EmptyTypes)!.ReturnType);
    }

    [Theory]
    [InlineData(typeof(CreateProjectRequest), nameof(CreateProjectRequest.AgreedRate))]
    [InlineData(typeof(Project), nameof(Project.AgreedRate))]
    [InlineData(typeof(InvoiceItemInput), nameof(InvoiceItemInput.UnitPrice))]
    [InlineData(typeof(InvoiceItem), nameof(InvoiceItem.UnitPrice))]
    [InlineData(typeof(InvoiceItem), nameof(InvoiceItem.LineTotal))]
    [InlineData(typeof(Invoice), nameof(Invoice.TotalAmount))]
    [InlineData(typeof(Invoice), nameof(Invoice.AmountPaid))]
    [InlineData(typeof(Invoice), nameof(Invoice.RemainingBalance))]
    [InlineData(typeof(RecordPaymentRequest), nameof(RecordPaymentRequest.AmountPaid))]
    [InlineData(typeof(Payment), nameof(Payment.AmountPaid))]
    [InlineData(typeof(DashboardSummary), nameof(DashboardSummary.TotalUnpaidAmount))]
    public void MonetaryProperties_UseDecimalType(Type modelType, string propertyName)
    {
        var property = modelType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(property);
        Assert.Equal(typeof(decimal), property!.PropertyType);
    }

    /// <summary>
    /// Verifies the P2A placeholder <c>Data/schema.sql</c> copy without <c>CREATE TABLE</c> DDL;
    /// Track B1 replaces this assertion in P2B once the 8-table + 7-index SQLite DDL lands.
    /// </summary>
    [Fact]
    public void SchemaSql_IsCopiedToOutputAndDefinesCanonicalTablesIndexesAndTriggers()
    {
        var schemaSqlPath = Path.Combine(AppContext.BaseDirectory, "Data", "schema.sql");
        Assert.True(File.Exists(schemaSqlPath), $"Expected copied schema at {schemaSqlPath}");

        var content = File.ReadAllText(schemaSqlPath);
        Assert.DoesNotContain("PRAGMA user_version", content, StringComparison.OrdinalIgnoreCase);

        foreach (var table in new[]
        {
            "StudioProfile",
            "Clients",
            "Projects",
            "Deliverables",
            "Invoices",
            "InvoiceItems",
            "Payments",
            "SchemaMigrations"
        })
        {
            Assert.Contains($"CREATE TABLE IF NOT EXISTS {table}", content, StringComparison.Ordinal);
        }

        foreach (var index in new[]
        {
            "UX_Invoices_InvoiceNumber",
            "IX_Projects_ClientId",
            "IX_Projects_Status_DueDate",
            "IX_Deliverables_ProjectId",
            "IX_Invoices_ClientId",
            "IX_Invoices_Status_DueDate",
            "IX_Payments_InvoiceId"
        })
        {
            Assert.Contains($"INDEX IF NOT EXISTS {index}", content, StringComparison.Ordinal);
        }

        foreach (var trigger in new[]
        {
            "TR_Projects_LockCurrency",
            "TR_Invoices_LockCurrency",
            "TR_StudioProfile_RetainCurrency",
            "TR_Invoices_RetainPresentation"
        })
        {
            Assert.Contains($"CREATE TRIGGER IF NOT EXISTS {trigger}", content, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AppBootstrapService_GetRuntimeInfo_ReturnsDefaultLocalAppDataPathsAndReadyFontsDirectory()
    {
        var service = new AppBootstrapService();
        var result = service.GetRuntimeInfo();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);

        var expectedDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudioBench");

        Assert.Equal("StudioBench", result.Data!.AppName);
        Assert.Equal("1.0.3-stage4", result.Data.ContractVersion);
        Assert.Equal("net8.0-windows", result.Data.TargetFramework);
        Assert.True(result.Data.SchemaSqlPresent);
        Assert.True(result.Data.FontsDirectoryReady);
        Assert.False(result.Data.IsP2BBackendWired);
        Assert.Equal(Path.Combine(expectedDataDir, "studio.db"), result.Data.DatabasePath);
        Assert.Equal(Path.Combine(expectedDataDir, "app.log"), result.Data.LogPath);
        Assert.Equal(Path.Combine(expectedDataDir, "ui-prefs.json"), result.Data.UiPrefsPath);
    }

    [Fact]
    public void AppBootstrapService_VerifyScaffold_PassesInIsolatedTempDirectoryWithoutTempProbeDebris()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"studiobench-p2a-{Guid.NewGuid():N}");
        try
        {
            var service = new AppBootstrapService(localDataDirectory: tempDir);
            var result = service.VerifyScaffold();

            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Data);
            Assert.True(result.Data!.Passed);
            Assert.True(result.Data.DataDirectoryReady);
            Assert.True(result.Data.SchemaSqlCopied);
            Assert.True(result.Data.LoggerWritable);
            Assert.False(result.Data.EventBusRegistered);
            Assert.True(File.Exists(Path.Combine(tempDir, "app.log")));
            Assert.Empty(Directory.GetFiles(tempDir, ".scaffold-probe-*"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void AppBootstrapService_VerifyScaffold_AcceptsEventBusAndSanitizesIoErrors()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"studiobench-p2a-{Guid.NewGuid():N}");
        var blockingFile = Path.Combine(tempDir, "not-a-directory");
        try
        {
            Directory.CreateDirectory(tempDir);

            var busService = new AppBootstrapService(localDataDirectory: tempDir, eventBus: new NoOpEventBus());
            var busResult = busService.VerifyScaffold();
            Assert.True(busResult.IsSuccess);
            Assert.True(busResult.Data!.EventBusRegistered);

            var wiredService = new AppBootstrapService(
                localDataDirectory: tempDir,
                eventBus: new NoOpEventBus(),
                isP2BBackendWired: true);
            var wiredInfo = wiredService.GetRuntimeInfo();
            Assert.True(wiredInfo.IsSuccess);
            Assert.True(wiredInfo.Data!.IsP2BBackendWired);

            File.WriteAllText(blockingFile, "lock");
            var failingService = new AppBootstrapService(localDataDirectory: blockingFile);
            var failResult = failingService.VerifyScaffold();

            Assert.False(failResult.IsSuccess);
            Assert.NotNull(failResult.Error);
            Assert.Equal(ErrorCodes.StorageIo, failResult.Error!.ErrorCode);
            Assert.Equal("Local application data directory or log file is not writable.", failResult.Error.Message);
            Assert.DoesNotContain(blockingFile, failResult.Error.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void ContractCatalogService_GetCatalog_ReturnsAll18InterfacesAnd32Stage4Events()
    {
        var service = new ContractCatalogService();
        var result = service.GetCatalog();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);

        var catalog = result.Data!;
        Assert.Equal("1.0.3-stage4", catalog.ContractVersion);
        Assert.Equal("4.0", catalog.EventEnvelopeSchemaVersion);
        Assert.Equal(ErrorCodes.All, catalog.ErrorCodes);
        Assert.Equal(ValidationRuleCodes.All, catalog.ValidationRuleCodes);
        Assert.Equal(DomainEventTypes.All, catalog.EventTypes);

        var expectedEventTypes = new[]
        {
            "system.database.initialized",
            "system.first_launch.verified",
            "system.diagnostics.exported",
            "system.error.logged",
            "system.migration.applied",
            "system.migration.failed",
            "system.demo_data.seeded",
            "system.demo_data.cleared",
            "studio.profile.updated",
            "studio.backup.created",
            "studio.database.restored",
            "client.record.created",
            "client.record.updated",
            "client.record.archived",
            "client.record.unarchived",
            "project.record.created",
            "project.record.updated",
            "project.status.changed",
            "project.revision.logged",
            "project.revision.limit_exceeded",
            "project.deliverable.created",
            "project.deliverable.toggled",
            "project.deliverable.deleted",
            "invoice.record.created",
            "invoice.record.updated",
            "invoice.status.issued",
            "invoice.status.voided",
            "invoice.status.overdue_detected",
            "invoice.payment.recorded",
            "invoice.status.paid_in_full",
            "invoice.pdf.exported",
            "report.revenue_csv.exported"
        };
        Assert.Equal(expectedEventTypes, catalog.EventTypes);
        Assert.Equal(18, catalog.ServiceInterfaces.Count);

        var expectedInterfaces = new[]
        {
            nameof(IAppBootstrapService),
            nameof(IContractCatalogService),
            nameof(IDatabaseInitializer),
            nameof(IDatabaseHealthService),
            nameof(IMigrationService),
            nameof(IDemoSeedService),
            nameof(IReleaseManifestService),
            nameof(IEventBus),
            nameof(IAppLogger),
            nameof(IDateProvider),
            nameof(IStudioService),
            nameof(IClientService),
            nameof(IProjectService),
            nameof(IInvoiceService),
            nameof(IPdfExportService),
            nameof(IReportExportService),
            nameof(IAppDiagnosticsService),
            nameof(IDashboardService)
        };
        Assert.Equal(expectedInterfaces, catalog.ServiceInterfaces);
    }

    [Fact]
    public void MainShellForm_ClampsBoundsToWorkingAreaAndConfiguresMinimumSize()
    {
        using var form = new MainShellForm();
        var workingArea = Screen.FromControl(form).WorkingArea;

        Assert.True(form.AutoScroll);
        Assert.True(form.MinimumSize.Width <= workingArea.Width);
        Assert.True(form.MinimumSize.Height <= workingArea.Height);
        if (workingArea.Width >= 800 && workingArea.Height >= 440)
        {
            Assert.Equal(new Size(800, 440), form.MinimumSize);
        }

        Assert.True(workingArea.Contains(form.Bounds));
    }

    private sealed class NoOpEventBus : IEventBus
    {
        public void Publish(DomainEventEnvelope domainEvent)
        {
        }

        public IDisposable Subscribe(string eventType, Action<DomainEventEnvelope> handler) =>
            NoOpDisposable.Instance;

        public IDisposable SubscribeAll(Action<DomainEventEnvelope> handler) =>
            NoOpDisposable.Instance;

        private sealed class NoOpDisposable : IDisposable
        {
            public static readonly NoOpDisposable Instance = new();

            public void Dispose()
            {
            }
        }
    }
}
