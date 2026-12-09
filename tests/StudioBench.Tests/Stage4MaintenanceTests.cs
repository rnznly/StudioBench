using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Forms;
using StudioBench.Forms.Views;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.UI;
using Xunit;

namespace StudioBench.Tests;

public sealed class Stage4MaintenanceTests
{
    [Fact]
    public void MigrationService_ListsBaselineAppliesBackupIdempotentlyAndRollsBackFailures()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var backupsDir = Path.Combine(ws.RootDirectory, "backups");
        var baselineService = new MigrationService(
            ws.ConnectionFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger,
            backupsDir);

        var baseline = baselineService.ListSchemaMigrations();
        Assert.True(baseline.IsSuccess, baseline.Error?.Message);
        Assert.Equal(1, baseline.Data!.CurrentSchemaVersion);
        Assert.Equal(0, baseline.Data.PendingCount);
        var baselineRecord = Assert.Single(baseline.Data.AppliedMigrations);
        Assert.Equal("001_InitialSchema", baselineRecord.Name);
        Assert.Matches(@"^[a-f0-9]{64}$", baselineRecord.Checksum);

        var noop = baselineService.ApplyPendingMigrations();
        Assert.True(noop.IsSuccess, noop.Error?.Message);
        Assert.Equal(1, noop.Data!.CurrentSchemaVersion);
        Assert.False(Directory.Exists(backupsDir) && Directory.GetFiles(backupsDir).Length > 0);
        Assert.DoesNotContain(ws.PublishedEvents, e => e.EventType == DomainEventTypes.SystemMigrationApplied);

        var step2 = new SchemaMigrationDefinition(
            2,
            "002_AddReleaseNotes",
            "CREATE TABLE IF NOT EXISTS ReleaseNotes (Id INTEGER PRIMARY KEY, Body TEXT NOT NULL);");
        var forwardService = new MigrationService(
            ws.ConnectionFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger,
            backupsDir,
            [step2]);

        var applied = forwardService.ApplyPendingMigrations();
        Assert.True(applied.IsSuccess, applied.Error?.Message);
        Assert.Equal(2, applied.Data!.CurrentSchemaVersion);
        Assert.Equal(0, applied.Data.PendingCount);
        Assert.Equal(2, applied.Data.AppliedMigrations.Count);
        Assert.True(File.Exists(Path.Combine(backupsDir, "pre-v2.db")));

        var appliedEvt = Assert.Single(ws.PublishedEvents, e => e.EventType == DomainEventTypes.SystemMigrationApplied);
        Assert.Equal(DomainEventSources.MigrationService, appliedEvt.Source);
        Assert.Equal(1, Assert.IsType<int>(appliedEvt.Payload["fromVersion"]));
        Assert.Equal(2, Assert.IsType<int>(appliedEvt.Payload["toVersion"]));

        var failingStep3 = new SchemaMigrationDefinition(
            3,
            "003_AddClientTaxColumn",
            "ALTER TABLE Invoices ADD COLUMN TotalAmount INTEGER;");
        var failingService = new MigrationService(
            ws.ConnectionFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger,
            backupsDir,
            [step2, failingStep3]);

        var failed = failingService.ApplyPendingMigrations();
        Assert.False(failed.IsSuccess);
        Assert.Equal(ErrorCodes.MigrationFailed, failed.Error!.ErrorCode);
        Assert.True(File.Exists(Path.Combine(backupsDir, "pre-v3.db")));

        var postFailStatus = failingService.ListSchemaMigrations();
        Assert.True(postFailStatus.IsSuccess);
        Assert.Equal(2, postFailStatus.Data!.CurrentSchemaVersion);
        Assert.Equal(1, postFailStatus.Data.PendingCount);

        var failedEvt = Assert.Single(ws.PublishedEvents, e => e.EventType == DomainEventTypes.SystemMigrationFailed);
        Assert.Equal(DomainEventSources.MigrationService, failedEvt.Source);
        Assert.Equal(2, Assert.IsType<int>(failedEvt.Payload["fromVersion"]));
        Assert.Equal(3, Assert.IsType<int>(failedEvt.Payload["targetVersion"]));
        Assert.Equal("003_AddClientTaxColumn", failedEvt.Payload["failedMigrationName"]);
        Assert.Equal(true, failedEvt.Payload["rolledBack"]);
    }

    [Fact]
    public void DemoSeedService_EnforcesStrictIsolationSeedsClearsAndPreservesLiveWorkspace()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var liveClients = ws.CreateClientService();
        var liveClient = liveClients.CreateClient(new CreateClientRequest
        {
            FullName = "Live Production Client",
            CompanyName = "Prod Studio Co."
        }).Data!;
        var liveInvoices = ws.CreateInvoiceService();
        var liveInvoice = liveInvoices.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = liveClient.Id,
            IssueDate = new DateOnly(2026, 6, 10),
            DueDate = new DateOnly(2026, 6, 20),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Live Work", Quantity = 1, UnitPrice = 999m }]
        }).Data!;

        // File-identity conflict against live studio.db must fail without opening a write transaction.
        var conflictingDemo = new DemoSeedService(
            new SqliteConnectionFactory(ws.DatabasePath),
            ws.ConnectionFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger);
        var conflictSeed = conflictingDemo.SeedDemoWorkspace(new SeedDemoRequest { ForceReset = true });
        Assert.False(conflictSeed.IsSuccess);
        Assert.Equal(ErrorCodes.StorageIo, conflictSeed.Error!.ErrorCode);
        var conflictClear = conflictingDemo.ClearDemoWorkspace();
        Assert.False(conflictClear.IsSuccess);
        Assert.Equal(ErrorCodes.StorageIo, conflictClear.Error!.ErrorCode);

        var demoFactory = new SqliteConnectionFactory(Path.Combine(ws.RootDirectory, "demo.db"));
        var demoService = new DemoSeedService(
            demoFactory,
            ws.ConnectionFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger);

        // Idempotent clear before demo.db exists returns 0 counts without touching live studio.db.
        var emptyClear = demoService.ClearDemoWorkspace();
        Assert.True(emptyClear.IsSuccess, emptyClear.Error?.Message);
        Assert.Equal(0, emptyClear.Data!.ClientsDeleted);

        var seeded = demoService.SeedDemoWorkspace(new SeedDemoRequest
        {
            ForceReset = false,
            IncludeOverdueSample = true
        });
        Assert.True(seeded.IsSuccess, seeded.Error?.Message);
        Assert.Equal(3, seeded.Data!.ClientsSeeded);
        Assert.Equal(4, seeded.Data.ProjectsSeeded);
        Assert.Equal(5, seeded.Data.InvoicesSeeded);
        Assert.Equal(3, seeded.Data.PaymentsSeeded);

        var seededEvt = Assert.Single(ws.PublishedEvents, e => e.EventType == DomainEventTypes.SystemDemoDataSeeded);
        Assert.Equal(DomainEventSources.DemoSeedService, seededEvt.Source);

        // Populated demo.db blocks re-seeding unless forceReset == true.
        var blockedReseed = demoService.SeedDemoWorkspace(new SeedDemoRequest { ForceReset = false });
        Assert.False(blockedReseed.IsSuccess);
        Assert.Equal(ErrorCodes.WorkspaceNotEmpty, blockedReseed.Error!.ErrorCode);

        // Confirmed forceReset replaces demo rows while preserving SchemaMigrations & StudioProfile (Id=1).
        var resetReseed = demoService.SeedDemoWorkspace(new SeedDemoRequest
        {
            ForceReset = true,
            IncludeOverdueSample = true
        });
        Assert.True(resetReseed.IsSuccess, resetReseed.Error?.Message);

        var cleared = demoService.ClearDemoWorkspace();
        Assert.True(cleared.IsSuccess, cleared.Error?.Message);
        Assert.Equal(3, cleared.Data!.ClientsDeleted);
        Assert.Equal(4, cleared.Data.ProjectsDeleted);
        Assert.Equal(5, cleared.Data.InvoicesDeleted);
        Assert.Equal(3, cleared.Data.PaymentsDeleted);

        var clearedEvt = ws.PublishedEvents.Last(e => e.EventType == DomainEventTypes.SystemDemoDataCleared);
        Assert.Equal(true, clearedEvt.Payload["studioProfilePreserved"]);

        using (var demoConn = demoFactory.OpenReadOnlyConnection())
        {
            using var profileCmd = demoConn.CreateCommand();
            profileCmd.CommandText = "SELECT count(*) FROM StudioProfile WHERE Id = 1;";
            Assert.Equal(1L, (long)profileCmd.ExecuteScalar()!);

            using var migCmd = demoConn.CreateCommand();
            migCmd.CommandText = "SELECT count(*) FROM SchemaMigrations WHERE Version = 1;";
            Assert.Equal(1L, (long)migCmd.ExecuteScalar()!);
        }

        // Live studio.db remains completely intact.
        var liveClientsAfter = liveClients.ListClients(includeArchived: true).Data!;
        Assert.Single(liveClientsAfter);
        Assert.Equal(liveClient.FullName, liveClientsAfter[0].FullName);
        var liveInvoicesAfter = liveInvoices.ListInvoices().Data!;
        Assert.Single(liveInvoicesAfter);
        Assert.Equal(liveInvoice.InvoiceNumber, liveInvoicesAfter[0].InvoiceNumber);
    }

    [Fact]
    public void ReleaseManifestService_HandlesMissingValidAndMalformedManifests()
    {
        using var ws = new TestWorkspace();
        var manifestPath = Path.Combine(ws.RootDirectory, "release-manifest.json");
        var service = new ReleaseManifestService(manifestPath, ws.Logger);

        var missing = service.GetReleaseManifest();
        Assert.False(missing.IsSuccess);
        Assert.Equal(ErrorCodes.NotFound, missing.Error!.ErrorCode);

        var validPayload = new
        {
            appVersion = "1.0.0",
            installerFileName = "StudioBench-Setup-v1.0.0.exe",
            sha256Checksum = "894dc53c10e2f14f1dd65db927239139a7184ef324ac4c90038b7c998017ef9f",
            releaseTag = "v1.0.0",
            installedAt = "2026-12-09T08:00:00Z"
        };
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(validPayload));

        var valid = service.GetReleaseManifest();
        Assert.True(valid.IsSuccess, valid.Error?.Message);
        Assert.Equal("1.0.0", valid.Data!.AppVersion);
        Assert.Equal("StudioBench-Setup-v1.0.0.exe", valid.Data.InstallerFileName);
        Assert.Equal("v1.0.0", valid.Data.ReleaseTag);
        Assert.Equal(DateTimeOffset.Parse("2026-12-09T08:00:00Z", CultureInfo.InvariantCulture), valid.Data.InstalledAt);

        File.WriteAllText(manifestPath, JsonSerializer.Serialize(new
        {
            appVersion = "1.0",
            installerFileName = "bad.exe",
            sha256Checksum = "not-hex",
            releaseTag = "1.0.0",
            installedAt = "not-a-date"
        }));

        var invalid = service.GetReleaseManifest();
        Assert.False(invalid.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, invalid.Error!.ErrorCode);
        Assert.Equal(5, invalid.Error.FieldErrors!.Count);
        Assert.All(invalid.Error.FieldErrors, error => Assert.Equal("PATTERN", error.Rule));
    }

    [Fact]
    public void MainShellFormAndSettingsView_ToggleDemoBannerSyncDashboardAndRestoreLiveWorkspace()
    {
        RunOnStaThread(() =>
        {
            using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
            Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

            var demoFactory = new SqliteConnectionFactory(Path.Combine(ws.RootDirectory, "demo.db"));
            var session = new WorkspaceSession(ws.ConnectionFactory, demoFactory, ws.DateProvider, ws.Logger);
            var activeFactory = session.ActiveConnectionFactory;

            var studioService = new StudioService(new StudioProfileRepository(activeFactory), activeFactory, ws.EventBus, ws.DateProvider, ws.Logger);
            var clientService = new ClientService(new ClientRepository(activeFactory, ws.DateProvider), ws.EventBus, ws.DateProvider, ws.Logger);
            var projectService = new ProjectService(new ProjectRepository(activeFactory, ws.DateProvider), new DeliverableRepository(activeFactory), ws.EventBus, ws.DateProvider, ws.Logger);
            var invoiceService = new InvoiceService(new InvoiceRepository(activeFactory, ws.DateProvider), new PaymentRepository(activeFactory), ws.EventBus, ws.DateProvider, ws.Logger);
            var pdfService = new PdfExportService(new InvoiceRepository(activeFactory, ws.DateProvider), ws.EventBus, ws.DateProvider, ws.Logger);
            var dashboardService = new DashboardService(new DashboardRepository(activeFactory, ws.DateProvider), ws.Logger);
            var healthService = new DatabaseHealthService(activeFactory, ws.Logger, eventBus: ws.EventBus);
            var diagnosticsService = new AppDiagnosticsService(healthService, ws.EventBus, ws.DateProvider, ws.Logger, ws.LogPath);
            var migrationService = new MigrationService(ws.ConnectionFactory, ws.EventBus, ws.DateProvider, ws.Logger);
            var demoSeedService = new DemoSeedService(demoFactory, ws.ConnectionFactory, ws.EventBus, ws.DateProvider, ws.Logger);

            var manifestPath = Path.Combine(ws.RootDirectory, "release-manifest.json");
            File.WriteAllText(manifestPath, """
                {
                  "appVersion": "1.0.0",
                  "installerFileName": "StudioBench-Setup-v1.0.0.exe",
                  "sha256Checksum": "894dc53c10e2f14f1dd65db927239139a7184ef324ac4c90038b7c998017ef9f",
                  "releaseTag": "v1.0.0",
                  "installedAt": "2026-12-09T08:00:00Z"
                }
                """);
            var releaseManifestService = new ReleaseManifestService(manifestPath, ws.Logger);

            Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
            {
                StudioName = "Live Studio Name",
                OwnerName = "Live Owner",
                CurrencySymbol = "₱"
            }).IsSuccess);
            Assert.True(clientService.CreateClient(new CreateClientRequest { FullName = "Only Live Client" }).IsSuccess);

            using var theme = new ThemeManager(
                new UiPrefsStore(Path.Combine(ws.RootDirectory, "ui-prefs.json"), ws.Logger),
                logger: ws.Logger,
                hookSystemEvents: false);

            using var shell = new MainShellForm(
                studioService,
                clientService,
                dashboardService,
                new AppBootstrapService(ws.RootDirectory, eventBus: ws.EventBus, isP2BBackendWired: true),
                ws.EventBus,
                ws.Logger,
                theme,
                projectService: projectService,
                invoiceService: invoiceService,
                pdfExportService: pdfService,
                dateProvider: ws.DateProvider,
                appDiagnosticsService: diagnosticsService,
                databaseHealthService: healthService,
                migrationService: migrationService,
                demoSeedService: demoSeedService,
                releaseManifestService: releaseManifestService,
                workspaceSession: session);
            shell.CreateControl();

            Assert.False(shell.IsDemoModeActive);
            Assert.False(shell.IsDemoBannerVisibleForTest);
            Assert.Equal("● OFFLINE LOCAL DB", shell.OfflineStatusTextForTest);
            Assert.True(shell.TryNavigateTo("settings"));
            Assert.Contains("v1.0.0", shell.SettingsViewInstance.ReleaseManifestTextForTest);
            Assert.Contains("SCHEMA VERSION v1", shell.SettingsViewInstance.MigrationStatusTextForTest);

            shell.SettingsViewInstance.TriggerApplyMigrationsForTest();
            Assert.Contains("MIGRATIONS AT v1", shell.SettingsViewInstance.MigrationResultTextForTest);

            // Enter isolated Demo Mode, verify banner + isolated data + live dashboard sync.
            Assert.True(shell.TrySetDemoModeForTest(true));
            Assert.True(shell.IsDemoModeActive);
            Assert.True(shell.IsDemoBannerVisibleForTest);
            Assert.Equal("● DEMO MODE (demo.db)", shell.OfflineStatusTextForTest);
            Assert.Contains("DEMO MODE", shell.DemoBannerTextForTest);
            Assert.Empty(shell.ClientsViewInstance.LoadedClients);

            shell.SettingsViewInstance.TriggerSeedDemoForTest();
            Assert.Contains("DEMO SEEDED (demo.db)", shell.SettingsViewInstance.DemoStatusTextForTest);
            Assert.Equal(3, shell.ClientsViewInstance.LoadedClients.Count);
            Assert.Equal(2, shell.DashboardViewInstance.CurrentSummary.ActiveProjectsCount);
            Assert.Equal(1, shell.DashboardViewInstance.CurrentSummary.OverdueInvoicesCount);

            shell.SettingsViewInstance.TriggerClearDemoForTest();
            Assert.Contains("DEMO CLEARED (demo.db)", shell.SettingsViewInstance.DemoStatusTextForTest);
            Assert.Empty(shell.ClientsViewInstance.LoadedClients);
            Assert.Equal(0, shell.DashboardViewInstance.CurrentSummary.ActiveProjectsCount);

            // Exit Demo Mode restores live studio.db workspace and hides the banner.
            Assert.True(shell.TrySetDemoModeForTest(false));
            Assert.False(shell.IsDemoModeActive);
            Assert.False(shell.IsDemoBannerVisibleForTest);
            Assert.Equal("● OFFLINE LOCAL DB", shell.OfflineStatusTextForTest);
            var liveClient = Assert.Single(shell.ClientsViewInstance.LoadedClients);
            Assert.Equal("Only Live Client", liveClient.FullName);
        });
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            throw new InvalidOperationException("STA UI test thread threw an exception.", captured);
        }
    }
}
