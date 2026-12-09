using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Forms;
using StudioBench.Forms.Modals;
using StudioBench.Forms.Views;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.Services.Pdf;
using StudioBench.UI;
using Xunit;

namespace StudioBench.Tests;

public sealed class Phase3QaAuditTests
{
    public Phase3QaAuditTests()
    {
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
    }

    [Fact]
    public void Stage1And2_EndToEndBusinessLifecycle_ExecutesFullJourneyAndSnapshotImmutability()
    {
        RunOnStaThread(() =>
        {
            using var ws = new TestWorkspace(
                today: new DateOnly(2026, 7, 10),
                utcNow: new DateTimeOffset(2026, 7, 10, 9, 0, 0, TimeSpan.Zero));

            // 1. Clean database initialization + schema/index + health/scaffold verification.
            var initResult = ws.DatabaseInitializer.Initialize();
            Assert.True(initResult.IsSuccess);
            Assert.NotNull(initResult.Data);
            Assert.Equal(1, initResult.Data!.SchemaVersion);
            Assert.Equal(ReferenceSchemaValidator.ExpectedTableCount, initResult.Data.TableCount);
            Assert.True(initResult.Data.IsFirstLaunch);
            Assert.True(initResult.Data.ForeignKeysEnabled);

            AssertDatabaseLayout(ws.ConnectionFactory);

            var healthService = ws.CreateDatabaseHealthService();
            var healthResult = healthService.GetSystemHealth();
            Assert.True(healthResult.IsSuccess);
            Assert.Equal(SystemHealthStatus.Healthy, healthResult.Data!.Status);
            Assert.True(healthResult.Data.ForeignKeysEnabled);
            Assert.Equal(ReferenceSchemaValidator.ExpectedTableCount, healthResult.Data.TableCount);

            var bootstrapService = new AppBootstrapService(
                ws.RootDirectory,
                eventBus: ws.EventBus,
                isP2BBackendWired: true);
            var scaffold = bootstrapService.VerifyScaffold();
            Assert.True(scaffold.IsSuccess);
            Assert.True(scaffold.Data!.Passed);
            Assert.True(scaffold.Data.DataDirectoryReady);
            Assert.True(scaffold.Data.SchemaSqlCopied);
            Assert.True(scaffold.Data.LoggerWritable);

            // 2. Studio branding setup + logo asset import (currency stays unlocked until first project/invoice).
            var studioService = ws.CreateStudioService();
            var clientService = ws.CreateClientService();
            var projectService = ws.CreateProjectService();
            var invoiceService = ws.CreateInvoiceService();
            var dashboardService = ws.CreateDashboardService();

            var capturedLogger = new CapturingAppLogger();
            var pdfExportService = new PdfExportService(
                new InvoiceRepository(ws.ConnectionFactory, ws.DateProvider),
                ws.EventBus,
                ws.DateProvider,
                capturedLogger);

            var assetsDir = Path.Combine(ws.RootDirectory, "assets");
            var sourceLogo = Path.Combine(ws.RootDirectory, "studio-brand-logo.png");
            CreateSamplePng(sourceLogo, System.Drawing.Color.Black);

            using var themeManager = new ThemeManager(
                new UiPrefsStore(Path.Combine(ws.RootDirectory, "ui-prefs.json"), ws.Logger),
                logger: ws.Logger,
                isHighContrastOverride: () => false,
                isOsLightThemeOverride: () => true,
                isReducedMotionOverride: () => false,
                hookSystemEvents: false);

            using var shell = new MainShellForm(
                studioService,
                clientService,
                dashboardService,
                bootstrapService,
                ws.EventBus,
                ws.Logger,
                themeManager,
                assetsDir,
                projectService: projectService,
                invoiceService: invoiceService,
                pdfExportService: pdfExportService,
                dateProvider: ws.DateProvider);
            shell.CreateControl();

            var settings = shell.SettingsViewInstance;
            var importedLogoPath = settings.ImportLogoFile(sourceLogo);
            Assert.NotNull(importedLogoPath);
            Assert.True(File.Exists(importedLogoPath));

            settings.SetProfileInputsForTest(
                studioName: "Kamunggay Creative",
                ownerName: "Anastasya Santos",
                currencySymbol: "$",
                email: "hello@kamunggay.ph",
                phone: "+63 917 555 0100",
                paymentInstructions: "GCash / BPI Ref #001245");
            Assert.True(settings.TrySaveChanges());

            // Changing currency while unlocked still works cleanly.
            settings.SetProfileInputsForTest(
                studioName: "Kamunggay Creative",
                ownerName: "Anastasya Santos",
                currencySymbol: "₱",
                email: "hello@kamunggay.ph",
                phone: "+63 917 555 0100",
                paymentInstructions: "GCash / BPI Ref #001245");
            Assert.True(settings.TrySaveChanges());
            Assert.Equal("kamunggay creative", shell.StudioHeaderTitle);
            Assert.True(shell.HasLoadedStudioLogoForTest);

            // 3. Client create, update, archive (blocks invoicing), and unarchive.
            var createdClient = clientService.CreateClient(new CreateClientRequest
            {
                FullName = "Mateo Villanueva",
                CompanyName = "Bayan Roasters",
                Email = "mateo@bayanroasters.ph",
                Phone = "+63 917 888 2211",
                Notes = "Priority Q3 branding retainer"
            });
            Assert.True(createdClient.IsSuccess);
            var clientId = createdClient.Data!.Id;

            var updatedClient = clientService.UpdateClient(clientId, new CreateClientRequest
            {
                FullName = "Mateo V. Villanueva",
                CompanyName = "Bayan Roasters Co.",
                Email = "mateo@bayanroasters.ph",
                Phone = "+63 917 888 2211",
                Notes = "Priority Q3 branding retainer"
            });
            Assert.True(updatedClient.IsSuccess);

            Assert.True(clientService.ArchiveClient(clientId).IsSuccess);
            var archivedList = clientService.ListClients(search: "Bayan", includeArchived: true);
            Assert.True(archivedList.IsSuccess);
            Assert.Single(archivedList.Data!);
            Assert.True(archivedList.Data![0].IsArchived);

            var blockedInvoiceOnArchived = invoiceService.CreateInvoice(new CreateInvoiceRequest
            {
                ClientId = clientId,
                IssueDate = ws.DateProvider.Today,
                DueDate = ws.DateProvider.Today.AddDays(5),
                Status = CreateInvoiceStatus.Draft,
                Items = [new InvoiceItemInput { Description = "Audit", Quantity = 1, UnitPrice = 100m }]
            });
            Assert.False(blockedInvoiceOnArchived.IsSuccess);
            Assert.Equal(ErrorCodes.InvalidStateTransition, blockedInvoiceOnArchived.Error!.ErrorCode);

            Assert.True(clientService.UnarchiveClient(clientId).IsSuccess);

            // 4. Project creation (locks currency!), deliverables CRUD, transitions, and +1 revision limit alert.
            var createdProject = projectService.CreateProject(new CreateProjectRequest
            {
                ClientId = clientId,
                Title = "Roastery Identity System",
                Category = "Brand Identity",
                Status = ProjectStatus.Lead,
                AgreedRate = 45000.55m,
                MaxRevisions = 2,
                DueDate = ws.DateProvider.Today.AddDays(14)
            });
            Assert.True(createdProject.IsSuccess);
            var projectId = createdProject.Data!.Id;

            // Verify currency lock now rejects any currency mutation with 409 (InvalidStateTransition).
            var lockedCurrencyAttempt = studioService.UpdateProfile(new UpdateStudioProfileRequest
            {
                StudioName = "Kamunggay Creative",
                OwnerName = "Anastasya Santos",
                CurrencySymbol = "$",
                PaymentInstructions = "GCash / BPI Ref #001245"
            });
            Assert.False(lockedCurrencyAttempt.IsSuccess);
            Assert.Equal(ErrorCodes.InvalidStateTransition, lockedCurrencyAttempt.Error!.ErrorCode);

            // Deliverables add/toggle/delete + status transitions + LogRevision past MaxRevisions.
            shell.TryNavigateTo("projects");
            var projectsView = shell.ProjectsViewInstance;
            Assert.True(projectsView.SelectProjectByIdForTest(projectId));
            Assert.True(projectsView.AddDeliverableForTest("Primary Wordmark SVG"));
            Assert.True(projectsView.AddDeliverableForTest("Packaging Mockups"));
            Assert.Equal(2, projectsView.SelectedDeliverables.Count);

            var firstDeliverableId = projectsView.SelectedDeliverables[0].Id;
            var secondDeliverableId = projectsView.SelectedDeliverables[1].Id;
            Assert.True(projectsView.ToggleDeliverableForTest(firstDeliverableId, true));
            Assert.True(projectsView.SelectedDeliverables.Single(d => d.Id == firstDeliverableId).IsCompleted);
            Assert.True(projectsView.DeleteDeliverableForTest(secondDeliverableId));
            Assert.Single(projectsView.SelectedDeliverables);

            Assert.True(projectsView.TransitionSelectedStatusForTest(ProjectStatus.InProgress));
            Assert.True(projectsView.TransitionSelectedStatusForTest(ProjectStatus.ForReview));
            Assert.False(projectsView.IsRevisionLimitBadgeVisibleForTest);

            Assert.True(projectsView.ClickLogRevisionForTest()); // 1 / 2
            Assert.False(projectsView.IsRevisionLimitBadgeVisibleForTest);
            Assert.True(projectsView.ClickLogRevisionForTest()); // 2 / 2
            Assert.False(projectsView.IsRevisionLimitBadgeVisibleForTest);
            Assert.True(projectsView.ClickLogRevisionForTest()); // 3 / 2 (+1 past MaxRevisions!)
            Assert.True(projectsView.IsRevisionLimitBadgeVisibleForTest);
            Assert.Contains(ws.PublishedEvents, e => e.EventType == DomainEventTypes.ProjectRevisionLimitExceeded);

            // 5. MoneyConverter decimal precision/AwayFromZero check + Invoice Draft -> PUT UpdateDraftInvoice -> IssueInvoice (logoBytesBase64 + schemaVersion).
            Assert.Equal(10.01m, MoneyConverter.RoundCurrency(10.005m));
            Assert.Equal(1001L, MoneyConverter.ToCents(MoneyConverter.RoundCurrency(10.005m)));
            Assert.Equal(10.01m, MoneyConverter.FromCents(1001L));

            var invalidScaleDraft = invoiceService.CreateInvoice(new CreateInvoiceRequest
            {
                ClientId = clientId,
                ProjectId = projectId,
                IssueDate = ws.DateProvider.Today,
                DueDate = ws.DateProvider.Today.AddDays(3),
                Status = CreateInvoiceStatus.Draft,
                Items = [new InvoiceItemInput { Description = "Invalid Scale", Quantity = 1, UnitPrice = 1000.005m }]
            });
            Assert.False(invalidScaleDraft.IsSuccess);
            Assert.Equal(ErrorCodes.ValidationFailed, invalidScaleDraft.Error!.ErrorCode);

            var draftResult = invoiceService.CreateInvoice(new CreateInvoiceRequest
            {
                ClientId = clientId,
                ProjectId = projectId,
                IssueDate = ws.DateProvider.Today,
                DueDate = ws.DateProvider.Today.AddDays(3),
                Status = CreateInvoiceStatus.Draft,
                Items =
                [
                    new InvoiceItemInput { Description = "Discovery Workshop", Quantity = 1, UnitPrice = 1000.05m }
                ]
            });
            Assert.True(draftResult.IsSuccess);
            Assert.Equal(1000.05m, draftResult.Data!.TotalAmount);
            var primaryInvoiceId = draftResult.Data.Id;

            var editedDraft = invoiceService.UpdateDraftInvoice(primaryInvoiceId, new CreateInvoiceRequest
            {
                ClientId = clientId,
                ProjectId = projectId,
                IssueDate = ws.DateProvider.Today,
                DueDate = ws.DateProvider.Today.AddDays(3),
                Status = CreateInvoiceStatus.Draft,
                Items =
                [
                    new InvoiceItemInput { Description = "Brand Identity System", Quantity = 2, UnitPrice = 500.25m },
                    new InvoiceItemInput { Description = "Packaging Guidelines", Quantity = 1, UnitPrice = 250.50m }
                ]
            });
            Assert.True(editedDraft.IsSuccess);
            Assert.Equal(1251.00m, editedDraft.Data!.TotalAmount);

            var issuedResult = invoiceService.IssueInvoice(primaryInvoiceId);
            Assert.True(issuedResult.IsSuccess);
            Assert.Equal(InvoiceStatus.Unpaid, issuedResult.Data!.Status);

            var capturedPresentationJson = ReadIssuedPresentationJson(ws.ConnectionFactory, primaryInvoiceId);
            Assert.NotNull(capturedPresentationJson);
            using (var doc = JsonDocument.Parse(capturedPresentationJson!))
            {
                Assert.Equal(1, doc.RootElement.GetProperty("schemaVersion").GetInt32());
                var base64 = doc.RootElement.GetProperty("logoBytesBase64").GetString();
                Assert.False(string.IsNullOrWhiteSpace(base64));
                Assert.True(Convert.FromBase64String(base64!).Length > 0);
            }

            // 6. Historical snapshot immutability + Verified Bug #1 (post-issuance logo deletion survival).
            File.Delete(importedLogoPath!);
            var studioPostEdit = studioService.UpdateProfile(new UpdateStudioProfileRequest
            {
                StudioName = "Renamed Studio Later",
                OwnerName = "Different Owner",
                LogoPath = null,
                CurrencySymbol = "₱",
                PaymentInstructions = "Updated Future Bank Account"
            });
            Assert.True(studioPostEdit.IsSuccess);

            var clientPostEdit = clientService.UpdateClient(clientId, new CreateClientRequest
            {
                FullName = "Mateo Renamed After Issuance",
                CompanyName = "Renamed Co.",
                Email = "renamed@example.com",
                Phone = "+63 900 000 0000"
            });
            Assert.True(clientPostEdit.IsSuccess);

            // Snapshot remains unchanged while PDF renders captured base64 logo cleanly with zero missing-logo warnings!
            var pdfPath = Path.Combine(ws.RootDirectory, "exports", "primary-invoice.pdf");
            var pdfOk = pdfExportService.ExportInvoicePdf(primaryInvoiceId, pdfPath);
            Assert.True(pdfOk.IsSuccess);
            Assert.True(File.Exists(pdfPath));
            AssertPdfMagicHeader(pdfPath);
            Assert.DoesNotContain(capturedLogger.Warnings, w => w.Contains("missing on disk", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(capturedLogger.Warnings, w => w.Contains("could not be decoded", StringComparison.OrdinalIgnoreCase));

            var snapshotAfterEdits = ReadIssuedPresentationJson(ws.ConnectionFactory, primaryInvoiceId)!;
            Assert.Contains("Kamunggay Creative", snapshotAfterEdits, StringComparison.Ordinal);
            Assert.Contains("Mateo V. Villanueva", snapshotAfterEdits, StringComparison.Ordinal);
            Assert.DoesNotContain("Renamed Studio Later", snapshotAfterEdits, StringComparison.Ordinal);

            // Sibling-temp atomic failure preserves prior PDF bytes cleanly when target file is locked.
            var originalPdfBytes = File.ReadAllBytes(pdfPath);
            using (var lockStream = new FileStream(pdfPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                var failedOverwrite = pdfExportService.ExportInvoicePdf(primaryInvoiceId, pdfPath);
                Assert.False(failedOverwrite.IsSuccess);
                Assert.Equal(ErrorCodes.StorageIo, failedOverwrite.Error!.ErrorCode);
            }
            Assert.Equal(originalPdfBytes, File.ReadAllBytes(pdfPath));

            // Legacy snapshot with corrupt disk logo file degrades cleanly via real ExportInvoicePdf to wordmark without crashing.
            var corruptLogoPath = Path.Combine(ws.RootDirectory, "corrupt-logo.png");
            File.WriteAllText(corruptLogoPath, "not-valid-image-bytes");
            var legacyPresentation = new IssuedInvoicePresentation
            {
                SchemaVersion = 1,
                StudioName = "Legacy Studio",
                OwnerName = "Legacy Owner",
                LogoPath = corruptLogoPath,
                LogoBytesBase64 = null,
                ClientName = "Mateo V. Villanueva"
            };

            var legacyInvoiceId = InsertSyntheticIssuedInvoice(
                ws.ConnectionFactory,
                clientId,
                projectId,
                "INV-2025-999",
                new DateOnly(2025, 12, 1),
                new DateOnly(2025, 12, 15),
                InvoiceStatus.Paid,
                30000L,
                "₱",
                legacyPresentation.ToJson());
            var legacyPdfPath = Path.Combine(ws.RootDirectory, "exports", "legacy-corrupt-logo.pdf");
            var legacyExportResult = pdfExportService.ExportInvoicePdf(legacyInvoiceId, legacyPdfPath);
            Assert.True(legacyExportResult.IsSuccess);
            Assert.True(File.Exists(legacyPdfPath));
            AssertPdfMagicHeader(legacyPdfPath);
            Assert.Contains(capturedLogger.Warnings, w => w.Contains("could not be decoded", StringComparison.OrdinalIgnoreCase));

            // Paid synthetic legacy invoice is paid cleanly (zero remaining balance) or delete before summary math so summary checks stay exact.
            DeleteSyntheticInvoiceForCleanSummary(ws.ConnectionFactory, legacyInvoiceId);

            // 7. Overdue detection across midnight (startup / DashboardView.RefreshData + demand sync), Overdue Void, and Day 2 daily dedup.
            var partialPastDueInvoice = invoiceService.CreateInvoice(new CreateInvoiceRequest
            {
                ClientId = clientId,
                ProjectId = projectId,
                IssueDate = ws.DateProvider.Today,
                DueDate = ws.DateProvider.Today.AddDays(3),
                Status = CreateInvoiceStatus.Unpaid,
                Items = [new InvoiceItemInput { Description = "Retainer", Quantity = 1, UnitPrice = 600.00m }]
            });
            Assert.True(partialPastDueInvoice.IsSuccess);
            var partialInvoiceId = partialPastDueInvoice.Data!.Id;

            Assert.True(invoiceService.RecordPayment(partialInvoiceId, new RecordPaymentRequest
            {
                AmountPaid = 200.00m,
                PaymentDate = ws.DateProvider.Today,
                PaymentMethod = PaymentMethod.BankTransfer,
                ReferenceNo = "BPI-001"
            }).IsSuccess);

            var overdueVoidCandidate = invoiceService.CreateInvoice(new CreateInvoiceRequest
            {
                ClientId = clientId,
                ProjectId = projectId,
                IssueDate = ws.DateProvider.Today,
                DueDate = ws.DateProvider.Today.AddDays(3),
                Status = CreateInvoiceStatus.Unpaid,
                Items = [new InvoiceItemInput { Description = "Overdue To Void", Quantity = 1, UnitPrice = 777.00m }]
            }).Data!;

            // Draft + Unpaid->Void invoices must be excluded from ClientFinancialSummary!
            var excludedDraft = invoiceService.CreateInvoice(new CreateInvoiceRequest
            {
                ClientId = clientId,
                IssueDate = ws.DateProvider.Today,
                DueDate = ws.DateProvider.Today.AddDays(3),
                Status = CreateInvoiceStatus.Draft,
                Items = [new InvoiceItemInput { Description = "Future Draft", Quantity = 1, UnitPrice = 9999.00m }]
            });
            Assert.True(excludedDraft.IsSuccess);

            var voidedZeroPaid = invoiceService.CreateInvoice(new CreateInvoiceRequest
            {
                ClientId = clientId,
                IssueDate = ws.DateProvider.Today,
                DueDate = ws.DateProvider.Today.AddDays(3),
                Status = CreateInvoiceStatus.Unpaid,
                Items = [new InvoiceItemInput { Description = "Cancelled Item", Quantity = 1, UnitPrice = 8888.00m }]
            });
            Assert.True(voidedZeroPaid.IsSuccess);
            Assert.True(invoiceService.VoidInvoice(voidedZeroPaid.Data!.Id, "Client cancelled scope").IsSuccess);

            // Advance clock across midnight past DueDate (2026-07-10 + 3 = 2026-07-13 -> move to 2026-07-14).
            ws.DateProvider.Today = new DateOnly(2026, 7, 14);
            ws.DateProvider.UtcNow = new DateTimeOffset(2026, 7, 14, 0, 5, 0, TimeSpan.Zero);

            // DashboardView demand sync refreshes overdue statuses across midnight.
            var alertsBeforeDay1 = ws.PublishedEvents.Count(e => e.EventType == DomainEventTypes.InvoiceStatusOverdueDetected);
            shell.DashboardViewInstance.RefreshData();
            var alertsAfterDay1 = ws.PublishedEvents.Count(e => e.EventType == DomainEventTypes.InvoiceStatusOverdueDetected);
            Assert.Equal(3, alertsAfterDay1 - alertsBeforeDay1); // primaryInvoiceId, overdueVoidCandidate, partialInvoiceId

            var reloadedPrimary = invoiceService.GetInvoiceById(primaryInvoiceId).Data!;
            Assert.Equal(InvoiceStatus.Overdue, reloadedPrimary.Status);
            Assert.True(reloadedPrimary.IsOverdue);

            var reloadedPartial = invoiceService.GetInvoiceById(partialInvoiceId).Data!;
            Assert.Equal(InvoiceStatus.Partial, reloadedPartial.Status);
            Assert.True(reloadedPartial.IsOverdue);

            var reloadedOverdueVoid = invoiceService.GetInvoiceById(overdueVoidCandidate.Id).Data!;
            Assert.Equal(InvoiceStatus.Overdue, reloadedOverdueVoid.Status);

            // Running overdue sync again on the same day emits zero duplicate alerts (daily dedup).
            var sameDayResync = invoiceService.RefreshOverdueStatuses();
            Assert.True(sameDayResync.IsSuccess);
            Assert.Equal(0, sameDayResync.Data);
            Assert.Equal(alertsAfterDay1, ws.PublishedEvents.Count(e => e.EventType == DomainEventTypes.InvoiceStatusOverdueDetected));

            // Advancing to Day 2 (2026-07-15) emits a fresh daily overdue alert per open past-due invoice.
            ws.DateProvider.Today = new DateOnly(2026, 7, 15);
            ws.DateProvider.UtcNow = new DateTimeOffset(2026, 7, 15, 0, 5, 0, TimeSpan.Zero);
            var day2Resync = invoiceService.RefreshOverdueStatuses();
            Assert.True(day2Resync.IsSuccess);
            Assert.Equal(3, day2Resync.Data);

            // Voiding a zero-paid Overdue invoice succeeds and clears IsOverdue; voiding Partial/Paid/Void is forbidden (409).
            var voidOverdueRes = invoiceService.VoidInvoice(overdueVoidCandidate.Id, "Written off after overdue notice");
            Assert.True(voidOverdueRes.IsSuccess);
            Assert.Equal(InvoiceStatus.Void, voidOverdueRes.Data!.Status);
            Assert.False(voidOverdueRes.Data.IsOverdue);
            Assert.Equal(ErrorCodes.InvalidStateTransition, invoiceService.VoidInvoice(partialInvoiceId).Error!.ErrorCode);

            var overpayResult = invoiceService.RecordPayment(primaryInvoiceId, new RecordPaymentRequest
            {
                AmountPaid = 1251.01m,
                PaymentDate = ws.DateProvider.Today,
                PaymentMethod = PaymentMethod.Cash
            });
            Assert.False(overpayResult.IsSuccess);
            Assert.Equal(ErrorCodes.OverpaymentNotAllowed, overpayResult.Error!.ErrorCode);

            var fullPay = invoiceService.RecordPayment(primaryInvoiceId, new RecordPaymentRequest
            {
                AmountPaid = 1251.00m,
                PaymentDate = ws.DateProvider.Today,
                PaymentMethod = PaymentMethod.EWallet,
                ReferenceNo = "GCASH-9921"
            });
            Assert.True(fullPay.IsSuccess);
            Assert.Equal(InvoiceStatus.Paid, fullPay.Data!.Status);
            Assert.Equal(0m, fullPay.Data.RemainingBalance);
            Assert.Contains(ws.PublishedEvents, e => e.EventType == DomainEventTypes.InvoiceStatusPaidInFull);

            Assert.Equal(ErrorCodes.InvalidStateTransition, invoiceService.VoidInvoice(primaryInvoiceId).Error!.ErrorCode);
            Assert.Equal(ErrorCodes.InvalidStateTransition, invoiceService.VoidInvoice(voidedZeroPaid.Data.Id).Error!.ErrorCode);

            // Verify ClientFinancialSummary excludes Draft (9999) and Void (8888): only 1251 + 600 = 1851 billed!
            var summary = clientService.GetClientSummary(clientId);
            Assert.True(summary.IsSuccess);
            Assert.Equal(1851.00m, summary.Data!.TotalBilledAmount);
            Assert.Equal(1451.00m, summary.Data.TotalPaidAmount);
            Assert.Equal(400.00m, summary.Data.TotalUnpaidBalance);
        });
    }

    [Fact]
    public void Stage2_BackupStagedRestoreAndStartupRecovery_PreservesAndReloadsWorkspace()
    {
        RunOnStaThread(() =>
        {
            using var ws = new TestWorkspace();
            Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

            var studioService = ws.CreateStudioService();
            var clientService = ws.CreateClientService();
            var projectService = ws.CreateProjectService();
            var invoiceService = ws.CreateInvoiceService();
            var dashboardService = ws.CreateDashboardService();
            var pdfExportService = ws.CreatePdfExportService();
            var bootstrapService = new AppBootstrapService(ws.RootDirectory, eventBus: ws.EventBus, isP2BBackendWired: true);

            // Seed baseline workspace state.
            Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
            {
                StudioName = "Baseline Studio",
                OwnerName = "Owner One",
                CurrencySymbol = "₱",
                PaymentInstructions = "Original Bank Info"
            }).IsSuccess);

            var c1 = clientService.CreateClient(new CreateClientRequest { FullName = "Baseline Client" }).Data!;
            var p1 = projectService.CreateProject(new CreateProjectRequest
            {
                ClientId = c1.Id,
                Title = "Baseline Project",
                Status = ProjectStatus.InProgress,
                AgreedRate = 1000m
            }).Data!;
            var i1 = invoiceService.CreateInvoice(new CreateInvoiceRequest
            {
                ClientId = c1.Id,
                ProjectId = p1.Id,
                IssueDate = ws.DateProvider.Today,
                DueDate = ws.DateProvider.Today.AddDays(7),
                Status = CreateInvoiceStatus.Unpaid,
                Items = [new InvoiceItemInput { Description = "Baseline Work", Quantity = 1, UnitPrice = 500m }]
            }).Data!;

            using var themeManager = new ThemeManager(
                new UiPrefsStore(Path.Combine(ws.RootDirectory, "ui-prefs.json"), ws.Logger),
                logger: ws.Logger,
                isHighContrastOverride: () => false,
                isOsLightThemeOverride: () => true,
                hookSystemEvents: false);

            using var shell = new MainShellForm(
                studioService,
                clientService,
                dashboardService,
                bootstrapService,
                ws.EventBus,
                ws.Logger,
                themeManager,
                Path.Combine(ws.RootDirectory, "assets"),
                projectService: projectService,
                invoiceService: invoiceService,
                pdfExportService: pdfExportService,
                dateProvider: ws.DateProvider);
            shell.CreateControl();

            // Self-overwrite backup rejected.
            var selfOverwrite = shell.SettingsViewInstance.ExecuteBackupForTest(ws.DatabasePath);
            Assert.False(selfOverwrite.IsSuccess);
            Assert.Equal(ErrorCodes.ValidationFailed, selfOverwrite.Error!.ErrorCode);

            // Export valid backup.
            var backupPath = Path.Combine(ws.RootDirectory, "backups", "studio-baseline.db");
            var backupRes = shell.SettingsViewInstance.ExecuteBackupForTest(backupPath);
            Assert.True(backupRes.IsSuccess);
            Assert.True(backupRes.Data!.BytesWritten > 0);
            Assert.Contains(ws.PublishedEvents, e => e.EventType == DomainEventTypes.StudioBackupCreated);

            // Pre-swap restore rejections (422 ERR_INVALID_BACKUP_FILE) leave live DB untouched.
            var emptyFile = Path.Combine(ws.RootDirectory, "empty.db");
            File.WriteAllBytes(emptyFile, Array.Empty<byte>());
            Assert.Equal(ErrorCodes.InvalidBackupFile, studioService.RestoreDatabaseBackup(emptyFile).Error!.ErrorCode);

            var corruptFile = Path.Combine(ws.RootDirectory, "not-sqlite.db");
            File.WriteAllText(corruptFile, "this is plain text, not sqlite");
            Assert.Equal(ErrorCodes.InvalidBackupFile, studioService.RestoreDatabaseBackup(corruptFile).Error!.ErrorCode);

            var missingSchemaDb = Path.Combine(ws.RootDirectory, "wrong-schema.db");
            using (var badConn = new SqliteConnection($"Data Source={missingSchemaDb};Pooling=False"))
            {
                badConn.Open();
                using var cmd = badConn.CreateCommand();
                cmd.CommandText = "CREATE TABLE ForeignTable (Id INTEGER PRIMARY KEY);";
                cmd.ExecuteNonQuery();
            }
            Assert.Equal(ErrorCodes.InvalidBackupFile, studioService.RestoreDatabaseBackup(missingSchemaDb).Error!.ErrorCode);

            // Mutate live DB after backup across Studio, Clients, Projects, and Invoices.
            Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
            {
                StudioName = "Post-Backup Studio",
                OwnerName = "Owner Two",
                CurrencySymbol = "₱"
            }).IsSuccess);
            var c2 = clientService.CreateClient(new CreateClientRequest { FullName = "Post-Backup Client" }).Data!;
            var p2 = projectService.CreateProject(new CreateProjectRequest
            {
                ClientId = c2.Id,
                Title = "Post-Backup Project",
                Status = ProjectStatus.Lead,
                AgreedRate = 2500m
            }).Data!;
            var i2 = invoiceService.CreateInvoice(new CreateInvoiceRequest
            {
                ClientId = c2.Id,
                ProjectId = p2.Id,
                IssueDate = ws.DateProvider.Today,
                DueDate = ws.DateProvider.Today.AddDays(7),
                Status = CreateInvoiceStatus.Unpaid,
                Items = [new InvoiceItemInput { Description = "Post-Backup Item", Quantity = 1, UnitPrice = 900m }]
            }).Data!;
            Assert.True(i2.Id > i1.Id);
            shell.DashboardViewInstance.RefreshData();
            shell.ClientsViewInstance.RefreshClients();
            shell.ProjectsViewInstance.RefreshProjects();
            shell.InvoicesViewInstance.RefreshInvoices();

            Assert.Equal("post-backup studio", shell.StudioHeaderTitle);
            Assert.Equal(2, shell.ClientsViewInstance.LoadedClients.Count);
            Assert.Equal(2, shell.ProjectsViewInstance.LoadedProjects.Count);
            Assert.Equal(2, shell.InvoicesViewInstance.LoadedInvoices.Count);

            // Restore from backup and confirm ALL 5 views + sidebar identity reload automatically!
            var restoreRes = shell.SettingsViewInstance.RestoreBackupForTest(backupPath);
            Assert.True(restoreRes.IsSuccess);
            Assert.Equal(SystemHealthStatus.Healthy, restoreRes.Data!.Status);
            Assert.Contains(ws.PublishedEvents, e => e.EventType == DomainEventTypes.StudioDatabaseRestored);

            Assert.Equal("baseline studio", shell.StudioHeaderTitle);
            Assert.Single(shell.ClientsViewInstance.LoadedClients);
            Assert.Equal("Baseline Client", shell.ClientsViewInstance.LoadedClients[0].FullName);
            Assert.Single(shell.ProjectsViewInstance.LoadedProjects);
            Assert.Equal("Baseline Project", shell.ProjectsViewInstance.LoadedProjects[0].Title);
            Assert.Single(shell.InvoicesViewInstance.LoadedInvoices);
            Assert.Equal(500.00m, shell.InvoicesViewInstance.LoadedInvoices[0].TotalAmount);
            Assert.Equal("₱500.00", shell.DashboardViewInstance.UnpaidStatText);
            Assert.False(shell.SettingsViewInstance.HasUnsavedChanges);
        });
    }

    [Fact]
    public void Stage2_StartupRecoveryGuardAndDatabaseLock_RecoverCleanlyAndSurface503()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Pre-Crash Valid Studio",
            OwnerName = "Owner",
            CurrencySymbol = "₱"
        }).IsSuccess);

        var rollbackPath = Path.Combine(ws.RootDirectory, "studio.rollback.db");
        Assert.True(studioService.ExportBackup(rollbackPath).IsSuccess);

        // Simulate crash mid-restore: corrupt live DB, leave WAL/SHM remnants, and incomplete marker file.
        File.WriteAllText(ws.DatabasePath, "CORRUPTED-PARTIAL-WRITE");
        File.WriteAllText($"{ws.DatabasePath}-wal", "stale-wal");
        File.WriteAllText($"{ws.DatabasePath}-shm", "stale-shm");
        var markerPath = RestoreRecoveryGuard.GetMarkerPath(ws.DatabasePath);
        File.WriteAllText(markerPath, JsonSerializer.Serialize(new RestoreRecoveryGuard.RestoreRecoveryMarker
        {
            RollbackBackupPath = rollbackPath,
            OriginalLivePath = ws.DatabasePath,
            Completed = false
        }));

        // DatabaseInitializer.Initialize() invokes RestoreRecoveryGuard first and heals live DB.
        var recoveredInit = ws.DatabaseInitializer.Initialize();
        Assert.True(recoveredInit.IsSuccess);
        Assert.False(File.Exists(markerPath));
        Assert.False(File.Exists($"{ws.DatabasePath}-wal"));
        Assert.False(File.Exists($"{ws.DatabasePath}-shm"));
        Assert.Equal("Pre-Crash Valid Studio", studioService.GetProfile().Data!.StudioName);
        Assert.Equal(SystemHealthStatus.Healthy, ws.CreateDatabaseHealthService().GetSystemHealth().Data!.Status);

        // Reject backup containing empty or corrupt IssuedPresentationJson on issued invoices (ReferenceSchemaValidator).
        var cleanSeedBackup = Path.Combine(ws.RootDirectory, "clean-seed.db");
        Assert.True(studioService.ExportBackup(cleanSeedBackup).IsSuccess);

        var emptySnapshotBackup = Path.Combine(ws.RootDirectory, "bad-empty-snapshot.db");
        File.Copy(cleanSeedBackup, emptySnapshotBackup, overwrite: true);
        using (var snapConn = new SqliteConnection($"Data Source={emptySnapshotBackup};Pooling=False"))
        {
            snapConn.Open();
            using var cidCmd = snapConn.CreateCommand();
            cidCmd.CommandText = "INSERT INTO Clients (FullName, CreatedAt) VALUES ('Snap Client', '2026-07-01T00:00:00Z'); SELECT last_insert_rowid();";
            var cid = Convert.ToInt64(cidCmd.ExecuteScalar());
            using var invCmd = snapConn.CreateCommand();
            invCmd.CommandText = """
                INSERT INTO Invoices (ClientId, InvoiceNumber, IssueDate, DueDate, Status, TotalAmount, CurrencySymbol, IssuedPresentationJson)
                VALUES (@cid, 'INV-2026-777', '2026-07-01', '2026-07-02', 'Unpaid', 1000, '₱', '{}');
                """;
            invCmd.Parameters.AddWithValue("@cid", cid);
            invCmd.ExecuteNonQuery();
        }
        Assert.Equal(ErrorCodes.InvalidBackupFile, studioService.RestoreDatabaseBackup(emptySnapshotBackup).Error!.ErrorCode);

        var badBase64Backup = Path.Combine(ws.RootDirectory, "bad-base64-snapshot.db");
        File.Copy(cleanSeedBackup, badBase64Backup, overwrite: true);
        using (var b64Conn = new SqliteConnection($"Data Source={badBase64Backup};Pooling=False"))
        {
            b64Conn.Open();
            using var cidCmd = b64Conn.CreateCommand();
            cidCmd.CommandText = "INSERT INTO Clients (FullName, CreatedAt) VALUES ('Snap Client', '2026-07-01T00:00:00Z'); SELECT last_insert_rowid();";
            var cid = Convert.ToInt64(cidCmd.ExecuteScalar());
            using var invCmd = b64Conn.CreateCommand();
            invCmd.CommandText = """
                INSERT INTO Invoices (ClientId, InvoiceNumber, IssueDate, DueDate, Status, TotalAmount, CurrencySymbol, IssuedPresentationJson)
                VALUES (@cid, 'INV-2026-778', '2026-07-01', '2026-07-02', 'Unpaid', 1000, '₱', '{"studioName":"Test","logoBytesBase64":"!not-base64!"}');
                """;
            invCmd.Parameters.AddWithValue("@cid", cid);
            invCmd.ExecuteNonQuery();
        }
        Assert.Equal(ErrorCodes.InvalidBackupFile, studioService.RestoreDatabaseBackup(badBase64Backup).Error!.ErrorCode);

        // Active SQLite exclusive lock exceeds short BusyTimeoutMs -> both read health & write paths return 503 ERR_DATABASE_LOCKED cleanly.
        var shortTimeoutFactory = new SqliteConnectionFactory(ws.DatabasePath, busyTimeoutMs: 100, commandTimeoutSeconds: 2);
        var lockedHealthService = new DatabaseHealthService(shortTimeoutFactory, ws.Logger);
        var lockedClientService = new ClientService(
            new ClientRepository(shortTimeoutFactory, ws.DateProvider),
            ws.EventBus,
            ws.DateProvider,
            ws.Logger);

        using var holder = ws.ConnectionFactory.OpenConnection();
        using var lockCmd = holder.CreateCommand();
        lockCmd.CommandText = "BEGIN EXCLUSIVE;";
        lockCmd.ExecuteNonQuery();

        try
        {
            var lockedWrite = lockedClientService.CreateClient(new CreateClientRequest { FullName = "Blocked Client" });
            Assert.False(lockedWrite.IsSuccess);
            Assert.Equal(ErrorCodes.DatabaseLocked, lockedWrite.Error!.ErrorCode);

            var lockedHealth = lockedHealthService.GetSystemHealth();
            Assert.False(lockedHealth.IsSuccess);
            Assert.Equal(ErrorCodes.DatabaseLocked, lockedHealth.Error!.ErrorCode);
        }
        finally
        {
            using var rollbackCmd = holder.CreateCommand();
            rollbackCmd.CommandText = "ROLLBACK;";
            rollbackCmd.ExecuteNonQuery();
        }
    }

    [Fact]
    public void Stage4_CatalogAudit_ProducesAll32DomainEventsAndCoversAll14ErrorCodesSafely()
    {
        using var ws = new TestWorkspace(
            today: new DateOnly(2026, 8, 1),
            utcNow: new DateTimeOffset(2026, 8, 1, 10, 0, 0, TimeSpan.Zero));
        var initRes = ws.DatabaseInitializer.Initialize();
        Assert.True(initRes.IsSuccess);

        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var invoiceService = ws.CreateInvoiceService();
        var pdfService = ws.CreatePdfExportService();

        // Trigger system.error.logged via AppLogger attached to IEventBus.
        ws.Logger.AttachEventBus(ws.EventBus);
        ws.Logger.LogError("Simulated recoverable diagnostic error.", new InvalidOperationException("diagnostic"));

        // Studio update + backup + restore events.
        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Event Audit Studio",
            OwnerName = "Owner",
            CurrencySymbol = "₱"
        }).IsSuccess);
        var backupFile = Path.Combine(ws.RootDirectory, "audit-backup.db");
        Assert.True(studioService.ExportBackup(backupFile).IsSuccess);

        // Client created, updated, archived, unarchived events.
        var c = clientService.CreateClient(new CreateClientRequest { FullName = "Audit Client" }).Data!;
        Assert.True(clientService.UpdateClient(c.Id, new CreateClientRequest { FullName = "Audit Client v2" }).IsSuccess);
        Assert.True(clientService.ArchiveClient(c.Id).IsSuccess);
        Assert.True(clientService.UnarchiveClient(c.Id).IsSuccess);

        // Project created, updated, status changed, deliverables CRUD, revisions + limit exceeded events.
        var p = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = c.Id,
            Title = "Audit Project",
            Status = ProjectStatus.Lead,
            AgreedRate = 1000m,
            MaxRevisions = 0
        }).Data!;
        Assert.True(projectService.UpdateProject(p.Id, new CreateProjectRequest
        {
            ClientId = c.Id,
            Title = "Audit Project v2",
            Status = ProjectStatus.Lead,
            AgreedRate = 1200m,
            MaxRevisions = 0
        }).IsSuccess);
        Assert.True(projectService.UpdateProjectStatus(p.Id, ProjectStatus.InProgress).IsSuccess);
        var deliv = projectService.AddDeliverable(p.Id, "Audit Asset").Data!;
        Assert.True(projectService.ToggleDeliverable(deliv.Id, true).IsSuccess);
        Assert.True(projectService.DeleteDeliverable(deliv.Id).IsSuccess);
        Assert.True(projectService.LogRevision(p.Id).IsSuccess); // 1 > 0 emits both logged and limit_exceeded

        // Invoice created, updated, issued, overdue, payment recorded, paid in full, pdf exported, voided events.
        var draftInv = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = c.Id,
            ProjectId = p.Id,
            IssueDate = new DateOnly(2026, 8, 1),
            DueDate = new DateOnly(2026, 8, 2),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Draft Item", Quantity = 1, UnitPrice = 200m }]
        }).Data!;
        Assert.True(invoiceService.UpdateDraftInvoice(draftInv.Id, new CreateInvoiceRequest
        {
            ClientId = c.Id,
            ProjectId = p.Id,
            IssueDate = new DateOnly(2026, 8, 1),
            DueDate = new DateOnly(2026, 8, 2),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Draft Item v2", Quantity = 1, UnitPrice = 300m }]
        }).IsSuccess);
        Assert.True(invoiceService.IssueInvoice(draftInv.Id).IsSuccess);

        ws.DateProvider.Today = new DateOnly(2026, 8, 5);
        Assert.True(invoiceService.RefreshOverdueStatuses().IsSuccess);

        Assert.True(invoiceService.RecordPayment(draftInv.Id, new RecordPaymentRequest
        {
            AmountPaid = 300m,
            PaymentDate = ws.DateProvider.Today,
            PaymentMethod = PaymentMethod.Cash
        }).IsSuccess);
        Assert.True(pdfService.ExportInvoicePdf(draftInv.Id, Path.Combine(ws.RootDirectory, "audit.pdf")).IsSuccess);

        var voidTarget = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = c.Id,
            IssueDate = ws.DateProvider.Today,
            DueDate = ws.DateProvider.Today.AddDays(5),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "To Void", Quantity = 1, UnitPrice = 50m }]
        }).Data!;
        Assert.True(invoiceService.VoidInvoice(voidTarget.Id, "Void check").IsSuccess);
        Assert.True(studioService.RestoreDatabaseBackup(backupFile).IsSuccess);

        var databaseHealthService = ws.CreateDatabaseHealthService();
        Assert.True(databaseHealthService.VerifyFirstLaunchSetup().Data!.Passed);
        var diagnosticsService = new AppDiagnosticsService(
            databaseHealthService,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger,
            ws.LogPath);
        Assert.True(diagnosticsService.ExportDiagnosticsBundle(new ExportDiagnosticsBundleRequest
        {
            OutputPath = Path.Combine(ws.RootDirectory, "audit-diagnostics.zip")
        }).IsSuccess);

        var stage3Client = clientService.CreateClient(new CreateClientRequest
        {
            FullName = "Stage 3 Export Client"
        }).Data!;
        _ = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = stage3Client.Id,
            IssueDate = ws.DateProvider.Today,
            DueDate = ws.DateProvider.Today.AddDays(10),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Revenue", Quantity = 1, UnitPrice = 10m }]
        });
        var reportExportService = new ReportExportService(
            invoiceService,
            clientService,
            projectService,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger);
        Assert.True(reportExportService.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = ws.DateProvider.Today,
            ToDate = ws.DateProvider.Today,
            OutputPath = Path.Combine(ws.RootDirectory, "audit-revenue.csv")
        }).IsSuccess);

        var demoFactory = new SqliteConnectionFactory(Path.Combine(ws.RootDirectory, "audit-demo.db"));
        var demoSeedService = new DemoSeedService(
            demoFactory,
            ws.ConnectionFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger);
        Assert.True(demoSeedService.SeedDemoWorkspace(new SeedDemoRequest { ForceReset = false }).IsSuccess);
        Assert.True(demoSeedService.ClearDemoWorkspace().IsSuccess);

        var migrationDbPath = Path.Combine(ws.RootDirectory, "audit-migration.db");
        File.Copy(ws.DatabasePath, migrationDbPath, overwrite: true);
        var migrationFactory = new SqliteConnectionFactory(migrationDbPath);
        var applyV2 = new MigrationService(
            migrationFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger,
            Path.Combine(ws.RootDirectory, "audit-backups"),
            [new SchemaMigrationDefinition(2, "002_AddAppNotes", "CREATE TABLE IF NOT EXISTS AppNotes (Id INTEGER PRIMARY KEY);")]);
        Assert.True(applyV2.ApplyPendingMigrations().IsSuccess);

        var failV3 = new MigrationService(
            migrationFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger,
            Path.Combine(ws.RootDirectory, "audit-backups"),
            [
                new SchemaMigrationDefinition(2, "002_AddAppNotes", "CREATE TABLE IF NOT EXISTS AppNotes (Id INTEGER PRIMARY KEY);"),
                new SchemaMigrationDefinition(3, "003_InvalidColumn", "ALTER TABLE Invoices ADD COLUMN TotalAmount INTEGER;")
            ]);

        var observedTypes = ws.PublishedEvents.Select(e => e.EventType).ToHashSet(StringComparer.Ordinal);
        // Trigger system.migration.failed before final catalog verification
        var failedMigOutcome = failV3.ApplyPendingMigrations();
        Assert.False(failedMigOutcome.IsSuccess);
        observedTypes = ws.PublishedEvents.Select(e => e.EventType).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(32, DomainEventTypes.All.Count);
        var missingEvents = DomainEventTypes.All.Except(observedTypes).ToList();
        Assert.Empty(missingEvents);

        // Verify all 14 canonical ErrorCodes and confirm clean user messages (no raw stack traces).
        Assert.Equal(14, ErrorCodes.All.Count);
        var observedErrors = new List<(string Code, string Message)>();

        void RecordFailure<T>(ServiceResult<T> failure)
        {
            Assert.False(failure.IsSuccess);
            Assert.NotNull(failure.Error);
            observedErrors.Add((failure.Error!.ErrorCode, failure.Error.Message));
        }

        RecordFailure(clientService.CreateClient(new CreateClientRequest { FullName = " " })); // ERR_VALIDATION_FAILED
        RecordFailure(clientService.GetClientById(999999)); // ERR_NOT_FOUND
        var errClient = clientService.CreateClient(new CreateClientRequest { FullName = "Error Catalog Client" }).Data!;
        var zeroDraft = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = errClient.Id,
            IssueDate = ws.DateProvider.Today,
            DueDate = ws.DateProvider.Today.AddDays(1),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Zero", Quantity = 1, UnitPrice = 0m }]
        }).Data!;
        RecordFailure(invoiceService.IssueInvoice(zeroDraft.Id)); // ERR_INVOICE_EMPTY

        var activeInv = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = errClient.Id,
            IssueDate = ws.DateProvider.Today,
            DueDate = ws.DateProvider.Today.AddDays(1),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Payable", Quantity = 1, UnitPrice = 100m }]
        }).Data!;
        RecordFailure(invoiceService.RecordPayment(activeInv.Id, new RecordPaymentRequest
        {
            AmountPaid = 101m,
            PaymentDate = ws.DateProvider.Today,
            PaymentMethod = PaymentMethod.Cash
        })); // ERR_OVERPAYMENT_NOT_ALLOWED

        RecordFailure(invoiceService.IssueInvoice(activeInv.Id)); // ERR_INVALID_STATE_TRANSITION
        RecordFailure(studioService.RestoreDatabaseBackup(Path.Combine(ws.RootDirectory, "missing-backup.db"))); // ERR_INVALID_BACKUP_FILE
        RecordFailure(reportExportService.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = ws.DateProvider.Today,
            ToDate = ws.DateProvider.Today.AddDays(-1),
            OutputPath = Path.Combine(ws.RootDirectory, "invalid-range.csv")
        })); // ERR_INVALID_DATE_RANGE
        RecordFailure(reportExportService.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = new DateOnly(1990, 1, 1),
            ToDate = new DateOnly(1990, 1, 2),
            OutputPath = Path.Combine(ws.RootDirectory, "empty-range.csv")
        })); // ERR_EMPTY_EXPORT_DATASET
        Assert.True(demoSeedService.SeedDemoWorkspace(new SeedDemoRequest { ForceReset = false }).IsSuccess);
        RecordFailure(demoSeedService.SeedDemoWorkspace(new SeedDemoRequest { ForceReset = false })); // ERR_WORKSPACE_NOT_EMPTY
        RecordFailure(failedMigOutcome); // ERR_MIGRATION_FAILED

        // Trigger ERR_DATABASE_LOCKED via exclusive transaction + short timeout factory.
        var shortFactory = new SqliteConnectionFactory(ws.DatabasePath, busyTimeoutMs: 80, commandTimeoutSeconds: 2);
        var lockedStudio = new StudioService(
            new StudioProfileRepository(shortFactory),
            shortFactory,
            ws.EventBus,
            ws.DateProvider,
            ws.Logger);
        using (var lockConn = ws.ConnectionFactory.OpenConnection())
        using (var lockTx = SqliteConnectionFactory.BeginImmediateTransaction(lockConn))
        {
            using (var cmd = lockConn.CreateCommand())
            {
                cmd.Transaction = lockTx;
                cmd.CommandText = "UPDATE StudioProfile SET OwnerName = 'Lock' WHERE Id = 1;";
                cmd.ExecuteNonQuery();
            }
            RecordFailure(lockedStudio.UpdateProfile(new UpdateStudioProfileRequest
            {
                StudioName = "Blocked",
                OwnerName = "Blocked",
                CurrencySymbol = "₱"
            })); // ERR_DATABASE_LOCKED
        }

        // Trigger ERR_STORAGE_IO via locked PDF target path.
        var lockedPdf = Path.Combine(ws.RootDirectory, "locked.pdf");
        File.WriteAllBytes(lockedPdf, [1, 2, 3]);
        var pdfSuccessEventsBefore = ws.PublishedEvents.Count(e => e.EventType == DomainEventTypes.InvoicePdfExported);
        using (var pdfLock = new FileStream(lockedPdf, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            RecordFailure(pdfService.ExportInvoicePdf(activeInv.Id, lockedPdf)); // ERR_STORAGE_IO
        }

        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(lockedPdf));
        Assert.Equal(pdfSuccessEventsBefore, ws.PublishedEvents.Count(e => e.EventType == DomainEventTypes.InvoicePdfExported));

        var activeCodesCovered = observedErrors.Select(e => e.Code).ToHashSet(StringComparer.Ordinal);
        Assert.Contains(ErrorCodes.ValidationFailed, activeCodesCovered);
        Assert.Contains(ErrorCodes.NotFound, activeCodesCovered);
        Assert.Contains(ErrorCodes.InvoiceEmpty, activeCodesCovered);
        Assert.Contains(ErrorCodes.OverpaymentNotAllowed, activeCodesCovered);
        Assert.Contains(ErrorCodes.InvalidStateTransition, activeCodesCovered);
        Assert.Contains(ErrorCodes.InvalidBackupFile, activeCodesCovered);
        Assert.Contains(ErrorCodes.DatabaseLocked, activeCodesCovered);
        Assert.Contains(ErrorCodes.InvalidDateRange, activeCodesCovered);
        Assert.Contains(ErrorCodes.EmptyExportDataset, activeCodesCovered);
        Assert.Contains(ErrorCodes.WorkspaceNotEmpty, activeCodesCovered);
        Assert.Contains(ErrorCodes.MigrationFailed, activeCodesCovered);
        Assert.Contains(ErrorCodes.StorageIo, activeCodesCovered);

        // Verify schema constraints backing ERR_DUPLICATE_INVOICE_NO and reserved ERR_ENTITY_IN_USE.
        using (var conn = ws.ConnectionFactory.OpenConnection())
        {
            using var dupCmd = conn.CreateCommand();
            dupCmd.CommandText = """
                INSERT INTO Invoices (ClientId, InvoiceNumber, IssueDate, DueDate, Status, TotalAmount, CurrencySymbol)
                VALUES (@clientId, @invNo, '2026-08-05', '2026-08-06', 'Draft', 0, '₱');
                """;
            dupCmd.Parameters.AddWithValue("@clientId", errClient.Id);
            dupCmd.Parameters.AddWithValue("@invNo", activeInv.InvoiceNumber);
            var dupEx = Assert.Throws<SqliteException>(() => dupCmd.ExecuteNonQuery());
            Assert.Equal(19, dupEx.SqliteErrorCode);

            using var fkCmd = conn.CreateCommand();
            fkCmd.CommandText = "DELETE FROM Clients WHERE Id = @clientId;";
            fkCmd.Parameters.AddWithValue("@clientId", errClient.Id);
            var fkEx = Assert.Throws<SqliteException>(() => fkCmd.ExecuteNonQuery());
            Assert.Equal(19, fkEx.SqliteErrorCode);
        }

        // Confirm zero stack traces or internal exception leakage in surfaced ErrorResponse messages.
        foreach (var (_, message) in observedErrors)
        {
            Assert.False(string.IsNullOrWhiteSpace(message));
            Assert.DoesNotContain("Microsoft.Data.", message, StringComparison.Ordinal);
            Assert.DoesNotContain("Exception", message, StringComparison.Ordinal);
            Assert.DoesNotContain(" at ", message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void CodeAnastasyaMinimal_ThemeDpiKeyboardReducedMotionAndCleanup_MeetsAccessibilityGateB()
    {
        RunOnStaThread(() =>
        {
            using var ws = new TestWorkspace();
            Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

            var studioService = ws.CreateStudioService();
            var clientService = ws.CreateClientService();
            var projectService = ws.CreateProjectService();
            var invoiceService = ws.CreateInvoiceService();
            var dashboardService = ws.CreateDashboardService();
            var pdfService = ws.CreatePdfExportService();
            var bootstrapService = new AppBootstrapService(ws.RootDirectory, eventBus: ws.EventBus, isP2BBackendWired: true);

            var client = clientService.CreateClient(new CreateClientRequest { FullName = "Accessibility Client" }).Data!;
            var project = projectService.CreateProject(new CreateProjectRequest
            {
                ClientId = client.Id,
                Title = "High Contrast Project",
                Status = ProjectStatus.InProgress,
                MaxRevisions = 0
            }).Data!;
            Assert.True(projectService.LogRevision(project.Id).IsSuccess); // triggers ! LIMIT EXCEEDED

            var pastDueInv = invoiceService.CreateInvoice(new CreateInvoiceRequest
            {
                ClientId = client.Id,
                ProjectId = project.Id,
                IssueDate = ws.DateProvider.Today.AddDays(-10),
                DueDate = ws.DateProvider.Today.AddDays(-2),
                Status = CreateInvoiceStatus.Unpaid,
                Items = [new InvoiceItemInput { Description = "Past Due Item", Quantity = 1, UnitPrice = 250m }]
            }).Data!;
            Assert.True(invoiceService.RefreshOverdueStatuses().IsSuccess);

            var isHighContrast = false;
            var isOsLight = true;
            var reducedMotion = true;

            using var themeManager = new ThemeManager(
                new UiPrefsStore(Path.Combine(ws.RootDirectory, "ui-prefs.json"), ws.Logger),
                logger: ws.Logger,
                isHighContrastOverride: () => isHighContrast,
                isOsLightThemeOverride: () => isOsLight,
                isReducedMotionOverride: () => reducedMotion,
                hookSystemEvents: false);

            var promptChoice = DialogResult.Cancel;
            var promptCount = 0;

            using var shell = new MainShellForm(
                studioService,
                clientService,
                dashboardService,
                bootstrapService,
                ws.EventBus,
                ws.Logger,
                themeManager,
                Path.Combine(ws.RootDirectory, "assets"),
                dirtyPromptOverride: () =>
                {
                    promptCount++;
                    return promptChoice;
                },
                projectService: projectService,
                invoiceService: invoiceService,
                pdfExportService: pdfService,
                dateProvider: ws.DateProvider);
            shell.CreateControl();

            // 1. Themes (System -> Light -> Dark -> High Contrast) + explicit WCAG AA/SC 1.4.11 contrast + static reduced-motion badges.
            foreach (var palette in new[] { CodeAnastasyaPalette.CreateLight(), CodeAnastasyaPalette.CreateDark() })
            {
                Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.Ink, palette.Background) >= 12.0);
                Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.TextMuted, palette.Background) >= 4.5);
                Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.TextMuted, palette.Gray50) >= 4.5);
                Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.TextMuted, palette.Gray100) >= 4.5);
                Assert.True(CodeAnastasyaPalette.GetContrastRatio(palette.ControlBorder, palette.Background) >= 3.0);
            }

            Assert.Equal("SYSTEM", themeManager.PaletteButtonLabel);
            Assert.Equal("SYS", themeManager.CompactPaletteButtonLabel);
            Assert.Equal(shell.IsSidebarCompact ? "SYS" : "SYSTEM", shell.ThemeCycleButtonTextForTest);

            themeManager.SetMode(ThemeMode.Dark);
            Assert.True(themeManager.CurrentPalette.IsDark);
            Assert.Equal("DARK", themeManager.PaletteButtonLabel);
            Assert.Equal("DRK", themeManager.CompactPaletteButtonLabel);
            Assert.Equal(shell.IsSidebarCompact ? "DRK" : "DARK", shell.ThemeCycleButtonTextForTest);

            isHighContrast = true;
            themeManager.RefreshSystemPreference();
            Assert.True(themeManager.CurrentPalette.IsHighContrast);
            Assert.Equal("HIGH CONTRAST", themeManager.PaletteButtonLabel);
            Assert.Equal("HC", themeManager.CompactPaletteButtonLabel);
            Assert.Equal(shell.IsSidebarCompact ? "HC" : "HIGH CONTRAST", shell.ThemeCycleButtonTextForTest);
            Assert.Equal(SystemColors.Window, themeManager.CurrentPalette.Background);
            Assert.Equal(SystemColors.WindowText, themeManager.CurrentPalette.Ink);
            Assert.Equal(SystemColors.Highlight, themeManager.CurrentPalette.Highlight);

            isHighContrast = false;
            themeManager.SetMode(ThemeMode.Light);
            Assert.False(themeManager.CurrentPalette.IsDark);
            Assert.Equal("LIGHT", themeManager.PaletteButtonLabel);
            Assert.Equal("LGT", themeManager.CompactPaletteButtonLabel);
            Assert.Equal(shell.IsSidebarCompact ? "LGT" : "LIGHT", shell.ThemeCycleButtonTextForTest);

            // Reduced motion preserves legible static critical alert states (! LIMIT EXCEEDED and ! OVERDUE).
            shell.TryNavigateTo("projects");
            Assert.True(shell.ProjectsViewInstance.SelectProjectByIdForTest(project.Id));
            Assert.True(shell.ProjectsViewInstance.IsRevisionLimitBadgeVisibleForTest);

            shell.TryNavigateTo("invoices");
            Assert.True(shell.InvoicesViewInstance.SelectInvoiceByIdForTest(pastDueInv.Id));
            Assert.True(shell.InvoicesViewInstance.IsOverdueAlertBadgeVisibleForTest);

            // 2. MonochromeFilterPill reuse, accessibility descriptions, TabStop, focused paint, and toolbar wrap checks.
            var filterPills = CollectControls<MonochromeFilterPill>(shell.ProjectsViewInstance);
            Assert.Equal(8, filterPills.Count);
            Assert.All(filterPills, pill => Assert.True(pill.TabStop));
            var allPill = filterPills.Single(b => b.Text == "ALL");
            var pendingPill = filterPills.Single(b => b.Text == "PENDING DELIVERABLES");
            Assert.Equal("Selected filter", allPill.AccessibleDescription);
            Assert.Equal("Filter option", pendingPill.AccessibleDescription);
            Assert.True(pendingPill.Width > 120);

            foreach (var pill in filterPills)
            {
                pill.Focus();
                using var paintBmp = new Bitmap(Math.Max(1, pill.Width), Math.Max(1, pill.Height));
                pill.DrawToBitmap(paintBmp, new Rectangle(Point.Empty, paintBmp.Size));
            }

            shell.Size = new Size(800, 440);
            shell.PerformLayout();
            Assert.Equal(new Size(800, 440), shell.MinimumSize);
            Assert.True(shell.IsSidebarCompact);
            Assert.Equal(MainShellForm.CompactSidebarWidth, shell.SidebarWidth);
            Assert.Equal("LGT", shell.ThemeCycleButtonTextForTest);

            var workingArea = Screen.FromControl(shell).WorkingArea;
            if (workingArea.Width >= 800 && workingArea.Height >= 440)
            {
                Assert.True(shell.Bounds.Left >= workingArea.Left);
                Assert.True(shell.Bounds.Top >= workingArea.Top);
                Assert.True(shell.Bounds.Right <= workingArea.Right);
                Assert.True(shell.Bounds.Bottom <= workingArea.Bottom);
            }

            // Check Projects filter pills + toolbar wrap height across 100%, 125%, and 150% DPI width/scale ratios.
            foreach (var simulatedDpiScale in new[] { 1.0f, 1.25f, 1.50f })
            {
                var logicalWidth = (int)Math.Round(1280f / simulatedDpiScale);
                var logicalHeight = (int)Math.Round(720f / simulatedDpiScale);
                shell.Size = new Size(Math.Max(800, logicalWidth), Math.Max(440, logicalHeight));
                shell.PerformLayout();
                Assert.True(pendingPill.Width >= TextRenderer.MeasureText("PENDING DELIVERABLES", pendingPill.Font).Width);
                Assert.True(pendingPill.Parent!.Height >= pendingPill.Bottom);
            }

            shell.Size = new Size(1280, 720);
            shell.PerformLayout();
            if (shell.ClientSize.Width >= MainShellForm.CompactBreakpointWidth)
            {
                Assert.False(shell.IsSidebarCompact);
                Assert.Equal(MainShellForm.ExpandedSidebarWidth, shell.SidebarWidth);
                Assert.Equal("LIGHT", shell.ThemeCycleButtonTextForTest);
            }
            else
            {
                Assert.True(shell.IsSidebarCompact);
                Assert.Equal(MainShellForm.CompactSidebarWidth, shell.SidebarWidth);
                Assert.Equal("LGT", shell.ThemeCycleButtonTextForTest);
            }

            // 3. Keyboard shortcuts Ctrl+1..5, Escape dismissal & WorkingArea clamping across all 5 modals, and dirty-form navigation guard.
            InvokeProcessCmdKey(shell, Keys.Control | Keys.D1);
            Assert.Equal("dashboard", shell.ActiveViewKey);
            InvokeProcessCmdKey(shell, Keys.Control | Keys.D2);
            Assert.Equal("clients", shell.ActiveViewKey);
            InvokeProcessCmdKey(shell, Keys.Control | Keys.D3);
            Assert.Equal("projects", shell.ActiveViewKey);
            InvokeProcessCmdKey(shell, Keys.Control | Keys.D4);
            Assert.Equal("invoices", shell.ActiveViewKey);
            InvokeProcessCmdKey(shell, Keys.Control | Keys.D5);
            Assert.Equal("settings", shell.ActiveViewKey);

            var lightPalette = CodeAnastasyaPalette.CreateLight();
            var typography = themeManager.Typography;
            var modalWorkingArea = Screen.FromControl(shell).WorkingArea;
            Form[] modals =
            [
                new ClientEditorModal(clientService, lightPalette, typography),
                new ProjectEditorModal(projectService, clientService, lightPalette, typography),
                new InvoiceEditorModal(invoiceService, clientService, projectService, lightPalette, typography, ws.DateProvider),
                new RecordPaymentModal(invoiceService, pastDueInv, lightPalette, typography, ws.DateProvider),
                new VoidInvoiceModal(invoiceService, pastDueInv, lightPalette, typography)
            ];
            foreach (var modal in modals)
            {
                using (modal)
                {
                    ModalDialogHelper.ClampModalToWorkingArea(modal, shell, 680, 720);
                    Assert.True(modal.AutoScroll);
                    Assert.True(modal.MaximumSize.Width <= Math.Max(300, modalWorkingArea.Width - 64));
                    Assert.True(modal.MaximumSize.Height <= Math.Max(260, modalWorkingArea.Height - 64));
                    InvokeProcessCmdKey(modal, Keys.Escape);
                    Assert.Equal(DialogResult.Cancel, modal.DialogResult);
                }
            }

            // Make SettingsView dirty -> Cancel keeps user on settings, No discards changes and navigates away cleanly.
            shell.SettingsViewInstance.SetProfileInputsForTest("Dirty Unsaved Name", "Owner", "₱");
            Assert.True(shell.SettingsViewInstance.HasUnsavedChanges);
            promptChoice = DialogResult.Cancel;
            Assert.False(shell.TryNavigateTo("dashboard"));
            Assert.Equal("settings", shell.ActiveViewKey);
            Assert.Equal(1, promptCount);

            promptChoice = DialogResult.No;
            Assert.True(shell.TryNavigateTo("dashboard"));
            Assert.Equal("dashboard", shell.ActiveViewKey);
            Assert.False(shell.SettingsViewInstance.HasUnsavedChanges);

            // 4. Listener disposal audit: disposing shell cleans all view subscriptions so subsequent events do not throw or leak.
            shell.Dispose();
            var lateClient = clientService.CreateClient(new CreateClientRequest { FullName = "Post-Dispose Event Client" });
            Assert.True(lateClient.IsSuccess);
            Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
            {
                StudioName = "Post-Dispose Studio",
                OwnerName = "Owner",
                CurrencySymbol = "₱"
            }).IsSuccess);
        });
    }

    private static void AssertDatabaseLayout(SqliteConnectionFactory factory)
    {
        using var conn = factory.OpenReadOnlyConnection();

        var expectedTables = new HashSet<string>(StringComparer.Ordinal)
        {
            "StudioProfile",
            "Clients",
            "Projects",
            "Deliverables",
            "Invoices",
            "InvoiceItems",
            "Payments",
            "SchemaMigrations"
        };

        var actualTables = new HashSet<string>(StringComparer.Ordinal);
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                actualTables.Add(reader.GetString(0));
            }
        }
        Assert.Equal(expectedTables, actualTables);

        var expectedIndexes = new HashSet<string>(StringComparer.Ordinal)
        {
            "UX_Invoices_InvoiceNumber",
            "IX_Projects_ClientId",
            "IX_Projects_Status_DueDate",
            "IX_Deliverables_ProjectId",
            "IX_Invoices_ClientId",
            "IX_Invoices_Status_DueDate",
            "IX_Payments_InvoiceId"
        };

        var actualIndexes = new HashSet<string>(StringComparer.Ordinal);
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT name FROM sqlite_schema WHERE type = 'index' AND name NOT LIKE 'sqlite_%';";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                actualIndexes.Add(reader.GetString(0));
            }
        }
        Assert.Equal(expectedIndexes, actualIndexes);

        using (var migCmd = conn.CreateCommand())
        {
            migCmd.CommandText = "SELECT Version, Name FROM SchemaMigrations ORDER BY Version;";
            using var reader = migCmd.ExecuteReader();
            Assert.True(reader.Read());
            Assert.Equal(1, reader.GetInt32(0));
            Assert.Equal("001_InitialSchema", reader.GetString(1));
            Assert.False(reader.Read());
        }
    }

    private static string? ReadIssuedPresentationJson(SqliteConnectionFactory factory, int invoiceId)
    {
        using var conn = factory.OpenReadOnlyConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT IssuedPresentationJson FROM Invoices WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", invoiceId);
        var val = cmd.ExecuteScalar();
        return val is DBNull or null ? null : Convert.ToString(val);
    }

    private static void AssertPdfMagicHeader(string path)
    {
        var header = new byte[5];
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var read = fs.Read(header, 0, header.Length);
        Assert.Equal(5, read);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(header));
    }

    private static void CreateSamplePng(string path, System.Drawing.Color fillColor)
    {
        using var bitmap = new Bitmap(64, 64);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(fillColor);
        }

        bitmap.Save(path, ImageFormat.Png);
    }

    private static List<T> CollectControls<T>(Control root) where T : Control
    {
        var results = new List<T>();
        foreach (Control child in root.Controls)
        {
            if (child is T typed)
            {
                results.Add(typed);
            }

            results.AddRange(CollectControls<T>(child));
        }

        return results;
    }

    private static int InsertSyntheticIssuedInvoice(
        SqliteConnectionFactory factory,
        int clientId,
        int projectId,
        string invoiceNumber,
        DateOnly issueDate,
        DateOnly dueDate,
        InvoiceStatus status,
        long totalCents,
        string currencySymbol,
        string presentationJson)
    {
        using var conn = factory.OpenConnection();
        using var tx = SqliteConnectionFactory.BeginImmediateTransaction(conn);

        int newId;
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                INSERT INTO Invoices (
                    ClientId, ProjectId, InvoiceNumber, IssueDate, DueDate, Status,
                    TotalAmount, CurrencySymbol, IssuedPresentationJson
                ) VALUES (
                    @clientId, @projectId, @invoiceNumber, @issueDate, @dueDate, @status,
                    @totalAmount, @currencySymbol, @presentationJson
                );
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("@clientId", clientId);
            cmd.Parameters.AddWithValue("@projectId", projectId);
            cmd.Parameters.AddWithValue("@invoiceNumber", invoiceNumber);
            cmd.Parameters.AddWithValue("@issueDate", issueDate.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("@dueDate", dueDate.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("@status", status.ToString());
            cmd.Parameters.AddWithValue("@totalAmount", totalCents);
            cmd.Parameters.AddWithValue("@currencySymbol", currencySymbol);
            cmd.Parameters.AddWithValue("@presentationJson", presentationJson);
            newId = Convert.ToInt32(cmd.ExecuteScalar());
        }

        using (var itemCmd = conn.CreateCommand())
        {
            itemCmd.Transaction = tx;
            itemCmd.CommandText = """
                INSERT INTO InvoiceItems (InvoiceId, Description, Quantity, UnitPrice)
                VALUES (@invoiceId, 'Legacy Brand Item', 1, @totalCents);
                """;
            itemCmd.Parameters.AddWithValue("@invoiceId", newId);
            itemCmd.Parameters.AddWithValue("@totalCents", totalCents);
            itemCmd.ExecuteNonQuery();
        }

        tx.Commit();
        return newId;
    }

    private static void DeleteSyntheticInvoiceForCleanSummary(SqliteConnectionFactory factory, int invoiceId)
    {
        using var conn = factory.OpenConnection();
        using var tx = SqliteConnectionFactory.BeginImmediateTransaction(conn);
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM Invoices WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", invoiceId);
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    private static void InvokeProcessCmdKey(Form form, Keys keyData)
    {
        var method = form.GetType().GetMethod(
            "ProcessCmdKey",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        var msg = new Message();
        object?[] args = [msg, keyData];
        var handled = (bool)(method!.Invoke(form, args) ?? false);
        Assert.True(handled);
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
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(captured).Throw();
        }
    }

    private sealed class CapturingAppLogger : IAppLogger
    {
        public List<string> Warnings { get; } = [];
        public List<string> Errors { get; } = [];

        public void LogInfo(string message)
        {
        }

        public void LogWarning(string message) => Warnings.Add(message);

        public void LogError(string message, Exception? exception = null) => Errors.Add(message);
    }
}
