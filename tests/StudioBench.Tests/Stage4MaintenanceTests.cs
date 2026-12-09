using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;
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
            "CREATE TABLE MigrationProbe (Id INTEGER); ALTER TABLE Invoices ADD COLUMN TotalAmount INTEGER;");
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
        var backup = new SqliteConnectionFactory(Path.Combine(backupsDir, "pre-v3.db"));
        using (var connection = backup.OpenReadOnlyConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA integrity_check;";
            Assert.Equal("ok", command.ExecuteScalar());
            command.CommandText = "SELECT MAX(Version) FROM SchemaMigrations;";
            Assert.Equal(2L, command.ExecuteScalar());
        }

        using (var connection = ws.ConnectionFactory.OpenReadOnlyConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name = 'MigrationProbe';";
            Assert.Equal(0L, command.ExecuteScalar());
        }

        var postFailStatus = failingService.ListSchemaMigrations();
        Assert.True(postFailStatus.IsSuccess);
        Assert.Equal(2, postFailStatus.Data!.CurrentSchemaVersion);
        Assert.Equal(1, postFailStatus.Data.PendingCount);

        var failedEvt = Assert.Single(ws.PublishedEvents, e => e.EventType == DomainEventTypes.SystemMigrationFailed);
        Assert.Equal(DomainEventSources.MigrationService, failedEvt.Source);
        Assert.Equal("4.0", failedEvt.SchemaVersion);
        Assert.Equal(2, Assert.IsType<int>(failedEvt.Payload["fromVersion"]));
        Assert.Equal(3, Assert.IsType<int>(failedEvt.Payload["targetVersion"]));
        Assert.Equal("003_AddClientTaxColumn", failedEvt.Payload["failedMigrationName"]);
        Assert.Equal(true, failedEvt.Payload["rolledBack"]);

        // Locked SQLite writer beyond short busyTimeout returns ERR_DATABASE_LOCKED.
        var lockedMigrationFactory = new SqliteConnectionFactory(
            ws.DatabasePath,
            busyTimeoutMs: 80,
            commandTimeoutSeconds: 2);
        var lockedMigrationService = new MigrationService(
            lockedMigrationFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger,
            backupsDir,
            [new SchemaMigrationDefinition(3, "003_LockedStep", "CREATE TABLE IF NOT EXISTS Dummy (Id INTEGER PRIMARY KEY);")]);
        using (var lockConn = ws.ConnectionFactory.OpenConnection())
        using (var lockTx = SqliteConnectionFactory.BeginImmediateTransaction(lockConn))
        {
            using (var holdCmd = lockConn.CreateCommand())
            {
                holdCmd.Transaction = lockTx;
                holdCmd.CommandText = "UPDATE StudioProfile SET OwnerName = 'Locked' WHERE Id = 1;";
                holdCmd.ExecuteNonQuery();
            }

            var lockedResult = lockedMigrationService.ApplyPendingMigrations();
            Assert.False(lockedResult.IsSuccess);
            Assert.Equal(ErrorCodes.DatabaseLocked, lockedResult.Error!.ErrorCode);
        }
    }

    [Fact]
    public void MigrationService_ValidatesConstructorDefinitions()
    {
        using var ws = new TestWorkspace();
        Assert.Throws<ArgumentException>(() => new MigrationService(
            ws.ConnectionFactory,
            ws.EventBus,
            migrations: [new SchemaMigrationDefinition(0, "000_Invalid", "SELECT 1;")]));
        Assert.Throws<ArgumentException>(() => new MigrationService(
            ws.ConnectionFactory,
            ws.EventBus,
            migrations: [new SchemaMigrationDefinition(2, "   ", "SELECT 1;")]));
        Assert.Throws<ArgumentException>(() => new MigrationService(
            ws.ConnectionFactory,
            ws.EventBus,
            migrations: [new SchemaMigrationDefinition(2, "002_BlankSql", "   ")]));
        Assert.Throws<ArgumentException>(() => new MigrationService(
            ws.ConnectionFactory,
            ws.EventBus,
            migrations:
            [
                new SchemaMigrationDefinition(2, "002_First", "SELECT 1;"),
                new SchemaMigrationDefinition(2, "002_Duplicate", "SELECT 1;")
            ]));
    }

    [Fact]
    public void DemoSeedService_EnforcesStrictIsolationSeedsClearsAndPreservesLiveWorkspace()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        Assert.True(ws.CreateStudioService().UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Live Production Studio",
            OwnerName = "Live Owner",
            CurrencySymbol = "PHP"
        }).IsSuccess);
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

        var liveBeforeDemo = File.ReadAllBytes(ws.DatabasePath);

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

        // Companion -wal alias and NTFS hard-link alias against live studio.db must also fail closed.
        var walAliasDemo = new DemoSeedService(
            new SqliteConnectionFactory(ws.DatabasePath + "-wal"),
            ws.ConnectionFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger);
        Assert.Equal(ErrorCodes.StorageIo, walAliasDemo.SeedDemoWorkspace(new SeedDemoRequest()).Error!.ErrorCode);
        Assert.Equal(ErrorCodes.StorageIo, walAliasDemo.ClearDemoWorkspace().Error!.ErrorCode);

        var hardLinkPath = Path.Combine(ws.RootDirectory, "hardlink-demo.db");
        if (CreateHardLinkW(hardLinkPath, ws.DatabasePath, IntPtr.Zero))
        {
            var hardLinkDemo = new DemoSeedService(
                new SqliteConnectionFactory(hardLinkPath),
                ws.ConnectionFactory,
                ws.EventBus,
                ws.DateProvider,
                ws.Logger);
            Assert.Equal(ErrorCodes.StorageIo, hardLinkDemo.SeedDemoWorkspace(new SeedDemoRequest { ForceReset = true }).Error!.ErrorCode);
            Assert.Equal(ErrorCodes.StorageIo, hardLinkDemo.ClearDemoWorkspace().Error!.ErrorCode);
        }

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
        Assert.Equal("4.0", seededEvt.SchemaVersion);

        // IssuedPresentationJson preserves distinct ClientName / Company / Email / Phone for PDF export.
        using (var demoConn = demoFactory.OpenReadOnlyConnection())
        {
            using var presCmd = demoConn.CreateCommand();
            presCmd.CommandText = "SELECT IssuedPresentationJson FROM Invoices WHERE InvoiceNumber = 'INV-2026-001';";
            var json = (string?)presCmd.ExecuteScalar();
            Assert.False(string.IsNullOrWhiteSpace(json));
            using var doc = JsonDocument.Parse(json!);
            Assert.Equal("Elena Reyes", doc.RootElement.GetProperty("clientName").GetString());
            Assert.Equal("Atelier Sol", doc.RootElement.GetProperty("clientCompany").GetString());
            Assert.Equal("elena@ateliersol.ph", doc.RootElement.GetProperty("clientEmail").GetString());
            Assert.Equal("+63 917 555 0101", doc.RootElement.GetProperty("clientPhone").GetString());
        }

        using (var connection = demoFactory.OpenConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                UPDATE StudioProfile SET StudioName = 'Demo Branding' WHERE Id = 1;
                DELETE FROM Payments;
                DELETE FROM InvoiceItems;
                DELETE FROM Invoices;
                DELETE FROM Deliverables;
                DELETE FROM Projects;
                DELETE FROM Clients WHERE Id <> 1;
                UPDATE Clients SET FullName = 'Existing Demo Client' WHERE Id = 1;
                """;
            command.ExecuteNonQuery();
        }

        // A single existing demo client blocks re-seeding unless forceReset is true.
        var blockedReseed = demoService.SeedDemoWorkspace(new SeedDemoRequest { ForceReset = false });
        Assert.False(blockedReseed.IsSuccess);
        Assert.Equal(ErrorCodes.WorkspaceNotEmpty, blockedReseed.Error!.ErrorCode);
        using (var connection = demoFactory.OpenReadOnlyConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT FullName FROM Clients;";
            using var client = command.ExecuteReader();
            Assert.True(client.Read());
            Assert.Equal("Existing Demo Client", client.GetString(0));
            Assert.False(client.Read());
        }

        // Confirmed forceReset replaces demo rows while preserving SchemaMigrations & StudioProfile (Id=1).
        var resetReseed = demoService.SeedDemoWorkspace(new SeedDemoRequest
        {
            ForceReset = true,
            IncludeOverdueSample = true
        });
        Assert.True(resetReseed.IsSuccess, resetReseed.Error?.Message);
        Assert.Equal(liveBeforeDemo, File.ReadAllBytes(ws.DatabasePath));

        var cleared = demoService.ClearDemoWorkspace();
        Assert.True(cleared.IsSuccess, cleared.Error?.Message);
        Assert.Equal(liveBeforeDemo, File.ReadAllBytes(ws.DatabasePath));
        Assert.Equal(3, cleared.Data!.ClientsDeleted);
        Assert.Equal(4, cleared.Data.ProjectsDeleted);
        Assert.Equal(5, cleared.Data.InvoicesDeleted);
        Assert.Equal(3, cleared.Data.PaymentsDeleted);

        var clearedEvt = ws.PublishedEvents.Last(e => e.EventType == DomainEventTypes.SystemDemoDataCleared);
        Assert.Equal(true, clearedEvt.Payload["studioProfilePreserved"]);

        using (var demoConn = demoFactory.OpenReadOnlyConnection())
        {
            using var profileCmd = demoConn.CreateCommand();
            profileCmd.CommandText = "SELECT StudioName FROM StudioProfile WHERE Id = 1;";
            Assert.Equal("Demo Branding", profileCmd.ExecuteScalar());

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

        // Live invoice number sequence stays intact (next invoice is INV-2026-002).
        var nextLiveInvoice = liveInvoices.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = liveClient.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 25),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Follow-up", Quantity = 1, UnitPrice = 250m }]
        });
        Assert.True(nextLiveInvoice.IsSuccess, nextLiveInvoice.Error?.Message);
        Assert.Equal("INV-2026-002", nextLiveInvoice.Data!.InvoiceNumber);

        // IncludeOverdueSample = false creates 5 invoices with 0 overdue on DashboardSummary.
        var noOverdueSeed = demoService.SeedDemoWorkspace(new SeedDemoRequest
        {
            ForceReset = true,
            IncludeOverdueSample = false
        });
        Assert.True(noOverdueSeed.IsSuccess, noOverdueSeed.Error?.Message);
        var demoDashboard = new DashboardService(new DashboardRepository(demoFactory, ws.DateProvider), ws.Logger);
        var demoSummary = demoDashboard.GetSummary();
        Assert.True(demoSummary.IsSuccess);
        Assert.Equal(0, demoSummary.Data!.OverdueInvoicesCount);

        // Active SQLite write lock on demo.db returns ERR_DATABASE_LOCKED.
        var lockedDemoFactory = new SqliteConnectionFactory(
            demoFactory.DatabasePath,
            busyTimeoutMs: 80,
            commandTimeoutSeconds: 2);
        var lockedDemoService = new DemoSeedService(
            lockedDemoFactory,
            ws.ConnectionFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger);
        using (var lockConn = demoFactory.OpenConnection())
        using (var lockTx = SqliteConnectionFactory.BeginImmediateTransaction(lockConn))
        {
            using (var cmd = lockConn.CreateCommand())
            {
                cmd.Transaction = lockTx;
                cmd.CommandText = "UPDATE StudioProfile SET OwnerName = 'DemoLock' WHERE Id = 1;";
                cmd.ExecuteNonQuery();
            }

            Assert.Equal(ErrorCodes.DatabaseLocked, lockedDemoService.ClearDemoWorkspace().Error!.ErrorCode);
            Assert.Equal(ErrorCodes.DatabaseLocked, lockedDemoService.SeedDemoWorkspace(new SeedDemoRequest { ForceReset = true }).Error!.ErrorCode);
        }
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

        foreach (var nonIsoDate in new[] { "2026-12-09", "12/09/2026" })
        {
            File.WriteAllText(manifestPath, JsonSerializer.Serialize(new
            {
                appVersion = "1.0.0",
                installerFileName = "StudioBench-Setup-v1.0.0.exe",
                sha256Checksum = "894dc53c10e2f14f1dd65db927239139a7184ef324ac4c90038b7c998017ef9f",
                releaseTag = "v1.0.0",
                installedAt = nonIsoDate
            }));

            var dateFailure = service.GetReleaseManifest();
            Assert.False(dateFailure.IsSuccess);
            Assert.Equal(ErrorCodes.ValidationFailed, dateFailure.Error!.ErrorCode);
            var err = Assert.Single(dateFailure.Error.FieldErrors!);
            Assert.Equal("installedAt", err.Field);
            Assert.Equal("PATTERN", err.Rule);
        }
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

            var dirtyChoice = DialogResult.Cancel;
            var migrationPromptChoice = DialogResult.Cancel;

            using var shell = new MainShellForm(
                studioService,
                clientService,
                dashboardService,
                new AppBootstrapService(ws.RootDirectory, eventBus: ws.EventBus, isP2BBackendWired: true),
                ws.EventBus,
                ws.Logger,
                theme,
                dirtyPromptOverride: () => dirtyChoice,
                projectService: projectService,
                invoiceService: invoiceService,
                pdfExportService: pdfService,
                dateProvider: ws.DateProvider,
                appDiagnosticsService: diagnosticsService,
                databaseHealthService: healthService,
                migrationService: migrationService,
                demoSeedService: demoSeedService,
                releaseManifestService: releaseManifestService,
                workspaceSession: session,
                migrationFailedPromptOverride: _ => migrationPromptChoice);
            shell.CreateControl();

            Assert.False(shell.IsDemoModeActive);
            Assert.False(shell.IsDemoBannerVisibleForTest);
            Assert.Equal("● OFFLINE LOCAL DB", shell.OfflineStatusTextForTest);
            Assert.True(shell.SettingsViewInstance.IsBackupEnabledForTest);
            Assert.True(shell.SettingsViewInstance.IsRestoreEnabledForTest);
            Assert.True(shell.TryNavigateTo("settings"));
            Assert.Contains("v1.0.0", shell.SettingsViewInstance.ReleaseManifestTextForTest);
            Assert.Contains("SCHEMA VERSION v1", shell.SettingsViewInstance.MigrationStatusTextForTest);

            // Preserve unsaved Settings profile edits on Apply Migrations and dirty-guard Cancel when toggling Demo Mode.
            shell.SettingsViewInstance.SetProfileInputsForTest("Unsaved Edit Studio", "Live Owner", "₱");
            Assert.True(shell.SettingsViewInstance.HasUnsavedChanges);
            shell.SettingsViewInstance.TriggerApplyMigrationsForTest();
            Assert.Contains("MIGRATIONS AT v1", shell.SettingsViewInstance.MigrationResultTextForTest);
            Assert.True(shell.SettingsViewInstance.HasUnsavedChanges);

            dirtyChoice = DialogResult.Cancel;
            Assert.False(shell.TrySetDemoModeForTest(true));
            Assert.False(shell.IsDemoModeActive);

            dirtyChoice = DialogResult.No; // Discard
            Assert.True(shell.TrySetDemoModeForTest(true));
            Assert.False(shell.SettingsViewInstance.HasUnsavedChanges);
            Assert.True(shell.IsDemoModeActive);
            Assert.True(shell.IsDemoBannerVisibleForTest);
            Assert.Equal("● DEMO MODE (demo.db)", shell.OfflineStatusTextForTest);
            Assert.Contains("DEMO MODE", shell.DemoBannerTextForTest);
            Assert.False(shell.SettingsViewInstance.IsBackupEnabledForTest);
            Assert.False(shell.SettingsViewInstance.IsRestoreEnabledForTest);
            Assert.Equal(ErrorCodes.InvalidStateTransition, shell.SettingsViewInstance.ExecuteBackupForTest(Path.Combine(ws.RootDirectory, "blocked.db")).Error!.ErrorCode);
            Assert.Equal(ErrorCodes.InvalidStateTransition, shell.SettingsViewInstance.RestoreBackupForTest(Path.Combine(ws.RootDirectory, "blocked.db")).Error!.ErrorCode);
            Assert.Empty(shell.ClientsViewInstance.LoadedClients);

            shell.SettingsViewInstance.TriggerSeedDemoForTest();
            Assert.Contains("DEMO SEEDED (demo.db)", shell.SettingsViewInstance.DemoStatusTextForTest);
            Assert.Equal(3, shell.ClientsViewInstance.LoadedClients.Count);
            Assert.Equal(4, shell.ProjectsViewInstance.LoadedProjects.Count);
            Assert.Equal(5, shell.InvoicesViewInstance.LoadedInvoices.Count);
            Assert.Equal(2, shell.DashboardViewInstance.CurrentSummary.ActiveProjectsCount);
            Assert.Equal(1, shell.DashboardViewInstance.CurrentSummary.OverdueInvoicesCount);

            // Preserve unsaved edits during Demo Seed/Clear and exercise ERR_WORKSPACE_NOT_EMPTY cancel/confirm flow.
            shell.SettingsViewInstance.SetProfileInputsForTest("Draft Unsaved Demo Edit", "Owner", "₱");
            shell.SettingsViewInstance.SetConfirmDemoResetOverrideForTest(() => false);
            shell.SettingsViewInstance.TriggerSeedDemoForTest();
            Assert.Contains("DEMO SEED CANCELED", shell.SettingsViewInstance.DemoStatusTextForTest);
            Assert.True(shell.SettingsViewInstance.HasUnsavedChanges);

            shell.SettingsViewInstance.SetConfirmDemoResetOverrideForTest(() => true);
            shell.SettingsViewInstance.TriggerSeedDemoForTest();
            Assert.Contains("DEMO SEEDED (demo.db)", shell.SettingsViewInstance.DemoStatusTextForTest);
            Assert.True(shell.SettingsViewInstance.HasUnsavedChanges);

            shell.SettingsViewInstance.TriggerClearDemoForTest();
            Assert.Contains("DEMO CLEARED (demo.db)", shell.SettingsViewInstance.DemoStatusTextForTest);
            Assert.Empty(shell.ClientsViewInstance.LoadedClients);
            Assert.Empty(shell.ProjectsViewInstance.LoadedProjects);
            Assert.Empty(shell.InvoicesViewInstance.LoadedInvoices);
            Assert.Equal(0, shell.DashboardViewInstance.CurrentSummary.ActiveProjectsCount);
            Assert.True(shell.SettingsViewInstance.HasUnsavedChanges);

            // Exit Demo Mode discards or saves per dirty prompt, restores live studio.db workspace, and re-enables backup/restore.
            dirtyChoice = DialogResult.No;
            Assert.True(shell.TrySetDemoModeForTest(false));
            Assert.False(shell.IsDemoModeActive);
            Assert.False(shell.IsDemoBannerVisibleForTest);
            Assert.Equal("● OFFLINE LOCAL DB", shell.OfflineStatusTextForTest);
            Assert.True(shell.SettingsViewInstance.IsBackupEnabledForTest);
            Assert.True(shell.SettingsViewInstance.IsRestoreEnabledForTest);
            var liveClient = Assert.Single(shell.ClientsViewInstance.LoadedClients);
            Assert.Equal("Only Live Client", liveClient.FullName);

            // Malformed release manifest shows explicit invalid status instead of "standalone".
            File.WriteAllText(manifestPath, "{ invalid json");
            shell.SettingsViewInstance.RefreshSystemStatusOnly();
            Assert.Contains("RELEASE MANIFEST INVALID", shell.SettingsViewInstance.ReleaseManifestTextForTest);

            // system.migration.failed event triggers modal prompt & diagnostics export action.
            var exportedDiagPath = Path.Combine(ws.RootDirectory, "migration-failure-diag.txt");
            shell.SettingsViewInstance.SetDiagnosticsOutputPathOverrideForTest(exportedDiagPath);
            migrationPromptChoice = DialogResult.Yes;
            ws.EventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.SystemMigrationFailed,
                OccurredAt = ws.DateProvider.UtcNow,
                Source = DomainEventSources.MigrationService,
                Payload = new Dictionary<string, object?>
                {
                    ["fromVersion"] = 1,
                    ["targetVersion"] = 2,
                    ["failedMigrationName"] = "002_SimulatedFailure",
                    ["preMigrationBackupPath"] = Path.Combine(ws.RootDirectory, "backups", "pre-v2.db"),
                    ["rolledBack"] = true,
                    ["errorMessage"] = "Simulated migration failure"
                }
            });
            Assert.NotNull(shell.LastMigrationFailedEventForTest);
            Assert.Equal("settings", shell.ActiveViewKey);
            Assert.True(File.Exists(exportedDiagPath));
        });
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLinkW(string lpFileName, string lpExistingFileName, IntPtr lpSecurityAttributes);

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
