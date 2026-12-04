using System.Text;
using StudioBench.Contracts;
using StudioBench.Forms;
using StudioBench.Forms.Modals;
using StudioBench.Forms.Views;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.Services.Pdf;
using StudioBench.UI;
using Xunit;

namespace StudioBench.Tests;

public sealed class InvoicesViewTests
{
    [Fact]
    public void InvoicesView_FiltersUnpaidAndOverdueIncludingPastDuePartial_AndExecutesActions()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var invoiceService = ws.CreateInvoiceService();
        var pdfExportService = ws.CreatePdfExportService();

        var client = clientService.CreateClient(new CreateClientRequest { FullName = "Luzviminda Arts" }).Data!;
        var project = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "Editorial Layout",
            Status = ProjectStatus.InProgress,
            AgreedRate = 25000m
        }).Data!;

        // 1) Draft invoice
        var draftInv = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            ProjectId = project.Id,
            IssueDate = new DateOnly(2026, 6, 10),
            DueDate = new DateOnly(2026, 6, 25),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Draft Item", Quantity = 1, UnitPrice = 2000m }]
        }).Data!;

        // 2) Future-due Unpaid invoice
        var unpaidFuture = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            ProjectId = project.Id,
            IssueDate = new DateOnly(2026, 6, 10),
            DueDate = new DateOnly(2026, 6, 30),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Design Sprint", Quantity = 2, UnitPrice = 3000m }]
        }).Data!;

        // 3) Past-due Partial invoice -> Status remains Partial, IsOverdue == true
        var pastPartial = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            IssueDate = new DateOnly(2026, 5, 1),
            DueDate = new DateOnly(2026, 5, 20),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Retainer", Quantity = 1, UnitPrice = 8000m }]
        }).Data!;
        var payRes = invoiceService.RecordPayment(pastPartial.Id, new RecordPaymentRequest
        {
            AmountPaid = 3000m,
            PaymentDate = new DateOnly(2026, 5, 15),
            PaymentMethod = PaymentMethod.BankTransfer,
            ReferenceNo = "BPI-001"
        });
        Assert.True(payRes.IsSuccess);
        Assert.Equal(InvoiceStatus.Partial, payRes.Data!.Status);

        // 4) Past-due Overdue invoice (via RefreshOverdueStatuses)
        var pastUnpaid = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            IssueDate = new DateOnly(2026, 5, 1),
            DueDate = new DateOnly(2026, 5, 25),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Brand Guidelines", Quantity = 1, UnitPrice = 5000m }]
        }).Data!;
        var overdueSync = invoiceService.RefreshOverdueStatuses();
        Assert.True(overdueSync.IsSuccess);
        Assert.Equal(2, overdueSync.Data);
        Assert.Equal(0, invoiceService.RefreshOverdueStatuses().Data);

        // 5) Void invoice created cleanly
        var toVoid = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            IssueDate = new DateOnly(2026, 6, 1),
            DueDate = new DateOnly(2026, 6, 20),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Cancelled Extra", Quantity = 1, UnitPrice = 1000m }]
        }).Data!;
        Assert.True(invoiceService.VoidInvoice(toVoid.Id, "Superseded by consolidated invoice").IsSuccess);

        using var view = new InvoicesView(invoiceService, pdfExportService, clientService, projectService, ws.EventBus, ws.DateProvider);
        using var typography = new TypographyRegistry();
        view.ApplyTheme(CodeAnastasyaPalette.CreateLight(), typography);
        view.SetReducedMotion(true);

        Assert.Equal(5, view.LoadedInvoices.Count);

        view.SetPresetFilter("UnpaidOnly");
        Assert.Equal(3, view.LoadedInvoices.Count);
        Assert.Contains(view.LoadedInvoices, i => i.Id == unpaidFuture.Id);
        Assert.Contains(view.LoadedInvoices, i => i.Id == pastPartial.Id);
        Assert.Contains(view.LoadedInvoices, i => i.Id == pastUnpaid.Id);

        view.SetPresetFilter("OverdueOnly");
        Assert.Equal(2, view.LoadedInvoices.Count);
        Assert.Contains(view.LoadedInvoices, i => i.Id == pastPartial.Id);
        Assert.Contains(view.LoadedInvoices, i => i.Id == pastUnpaid.Id);

        Assert.True(view.SelectInvoiceByIdForTest(pastPartial.Id));
        Assert.NotNull(view.SelectedInvoice);
        Assert.Equal(InvoiceStatus.Partial, view.SelectedInvoice!.Status);
        Assert.True(view.SelectedInvoice.IsOverdue);
        Assert.True(view.IsOverdueAlertBadgeVisibleForTest);
        Assert.Single(view.SelectedPayments);

        // Export A4 QuestPDF from issued invoice
        PdfFontRegistration.EnsureRegistered(logger: ws.Logger);
        var pdfPath = Path.Combine(ws.RootDirectory, "partial-export.pdf");
        var pdfResult = view.ExportSelectedPdfForTest(pdfPath);
        Assert.True(pdfResult.IsSuccess);
        Assert.True(File.Exists(pdfPath));
        Assert.Contains("PDF EXPORTED:", view.ExportResultTextForTest, StringComparison.Ordinal);
        var headerBytes = File.ReadAllBytes(pdfPath).Take(5).ToArray();
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(headerBytes));

        // Issue Draft from UI view & record full payoff
        view.SetPresetFilter("Draft");
        Assert.Single(view.LoadedInvoices);
        Assert.True(view.SelectInvoiceByIdForTest(draftInv.Id));
        Assert.True(view.ClickIssueSelectedForTest());

        view.SetPresetFilter("ALL");
        Assert.True(view.SelectInvoiceByIdForTest(draftInv.Id));
        Assert.Equal(InvoiceStatus.Unpaid, view.SelectedInvoice!.Status);

        Assert.True(view.RecordPaymentForTest(new RecordPaymentRequest
        {
            AmountPaid = 2000m,
            PaymentDate = new DateOnly(2026, 6, 15),
            PaymentMethod = PaymentMethod.EWallet,
            ReferenceNo = "GCASH-888"
        }));
        Assert.True(view.SelectInvoiceByIdForTest(draftInv.Id));
        Assert.Equal(InvoiceStatus.Paid, view.SelectedInvoice!.Status);

        // Void unpaidFuture from UI view
        Assert.True(view.SelectInvoiceByIdForTest(unpaidFuture.Id));
        Assert.True(view.VoidSelectedForTest("Scope merged"));
        view.SetPresetFilter("Void");
        Assert.Equal(2, view.LoadedInvoices.Count);
    }

    [Fact]
    public void InvoiceModals_CreateEditIssuePaymentAndVoid_ValidateAndPersist()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var invoiceService = ws.CreateInvoiceService();

        var client = clientService.CreateClient(new CreateClientRequest { FullName = "Sierra Creative" }).Data!;
        var project = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "Motion Pack",
            Status = ProjectStatus.InProgress
        }).Data!;

        using var typography = new TypographyRegistry();
        var palette = CodeAnastasyaPalette.CreateLight();

        // 1) Create Draft via InvoiceEditorModal
        using var createModal = new InvoiceEditorModal(
            invoiceService,
            clientService,
            projectService,
            palette,
            typography,
            ws.DateProvider);
        createModal.SetHeaderInputsForTest(client.Id, project.Id, "2026-06-15", "2026-06-30", CreateInvoiceStatus.Draft);
        createModal.SetItemsForTest(
        [
            new InvoiceItemInput { Description = "Opener", Quantity = 2, UnitPrice = 1500m },
            new InvoiceItemInput { Description = "Stinger", Quantity = 1, UnitPrice = 500m }
        ]);
        Assert.True(createModal.TrySubmit());
        var draft = createModal.SavedInvoice!;
        Assert.Equal(InvoiceStatus.Draft, draft.Status);
        Assert.Equal(3500m, draft.TotalAmount);

        // 2) Edit Draft and transition directly to Unpaid via Save
        using var editModal = new InvoiceEditorModal(
            invoiceService,
            clientService,
            projectService,
            palette,
            typography,
            ws.DateProvider,
            existingDraft: draft);
        editModal.SetHeaderInputsForTest(client.Id, project.Id, "2026-06-15", "2026-06-28", CreateInvoiceStatus.Unpaid);
        editModal.SetItemsForTest([new InvoiceItemInput { Description = "Full Package", Quantity = 1, UnitPrice = 4200m }]);
        Assert.True(editModal.TrySubmit());
        var issued = editModal.SavedInvoice!;
        Assert.Equal(InvoiceStatus.Unpaid, issued.Status);
        Assert.Equal(4200m, issued.TotalAmount);

        // 3) RecordPaymentModal blocks overpayment inline then accepts partial payment
        using var payModal = new RecordPaymentModal(invoiceService, issued, palette, typography, ws.DateProvider);
        payModal.SetInputsForTest("5000.00", "2026-06-15", PaymentMethod.EWallet, "BAD-OVERPAY");
        Assert.False(payModal.TrySubmit());
        Assert.False(string.IsNullOrWhiteSpace(payModal.GetFieldErrorForTest("amountPaid")));

        payModal.SetInputsForTest("1200.00", "2026-06-15", PaymentMethod.BankTransfer, "BDO-123");
        Assert.True(payModal.TrySubmit());
        Assert.Equal(InvoiceStatus.Partial, payModal.UpdatedInvoice!.Status);
        Assert.Equal(3000m, payModal.UpdatedInvoice.RemainingBalance);

        // 4) VoidInvoiceModal voids separate Unpaid invoice with reason
        var unpaid2 = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 29),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Extra Seat", Quantity = 1, UnitPrice = 900m }]
        }).Data!;

        using var voidModal = new VoidInvoiceModal(invoiceService, unpaid2, palette, typography);
        voidModal.SetReasonForTest("Entered on wrong client");
        Assert.True(voidModal.TrySubmit());
        Assert.Equal(InvoiceStatus.Void, voidModal.VoidedInvoice!.Status);
        Assert.Equal("Entered on wrong client", voidModal.VoidedInvoice.VoidReason);
    }

    [Fact]
    public void ClientsView_DetailDrawer_ComputesProjectsAndExcludesDraftVoidTotals()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var invoiceService = ws.CreateInvoiceService();

        var client1 = clientService.CreateClient(new CreateClientRequest { FullName = "Northwind Coffee", CompanyName = "NW Co" }).Data!;
        var client2 = clientService.CreateClient(new CreateClientRequest { FullName = "Quiet Press" }).Data!;

        var projActive = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client1.Id,
            Title = "Menu Redesign",
            Status = ProjectStatus.InProgress
        }).Data!;
        var projDone = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client1.Id,
            Title = "Launch Posters",
            Status = ProjectStatus.Completed
        }).Data!;

        // Draft excluded
        Assert.True(invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client1.Id,
            ProjectId = projActive.Id,
            IssueDate = new DateOnly(2026, 6, 10),
            DueDate = new DateOnly(2026, 6, 25),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Draft", Quantity = 1, UnitPrice = 5000m }]
        }).IsSuccess);

        // Issued + partial payment
        var billed = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client1.Id,
            ProjectId = projDone.Id,
            IssueDate = new DateOnly(2026, 6, 1),
            DueDate = new DateOnly(2026, 6, 25),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Print Suite", Quantity = 1, UnitPrice = 10000m }]
        }).Data!;
        Assert.True(invoiceService.RecordPayment(billed.Id, new RecordPaymentRequest
        {
            AmountPaid = 3000m,
            PaymentDate = new DateOnly(2026, 6, 12),
            PaymentMethod = PaymentMethod.Cash
        }).IsSuccess);

        // Void excluded
        var toVoid = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client1.Id,
            IssueDate = new DateOnly(2026, 6, 2),
            DueDate = new DateOnly(2026, 6, 20),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Voidable", Quantity = 1, UnitPrice = 8000m }]
        }).Data!;
        Assert.True(invoiceService.VoidInvoice(toVoid.Id, "Duplicate").IsSuccess);

        using var clientsView = new ClientsView(clientService, ws.EventBus, studioService);
        using var typography = new TypographyRegistry();
        clientsView.ApplyTheme(CodeAnastasyaPalette.CreateLight(), typography);

        Assert.True(clientsView.SelectClientByIdForTest(client1.Id));
        var s1 = clientsView.SelectedClientSummaryForTest!;
        Assert.Equal(2, s1.TotalProjectsCount);
        Assert.Equal(1, s1.ActiveProjectsCount);
        Assert.Equal(10000m, s1.TotalBilledAmount);
        Assert.Equal(3000m, s1.TotalPaidAmount);
        Assert.Equal(7000m, s1.TotalUnpaidBalance);

        Assert.True(clientsView.SelectClientByIdForTest(client2.Id));
        var s2 = clientsView.SelectedClientSummaryForTest!;
        Assert.Equal(0, s2.TotalProjectsCount);
        Assert.Equal(0m, s2.TotalBilledAmount);
        Assert.Equal(0m, s2.TotalUnpaidBalance);
    }

    [Fact]
    public void SettingsView_RestoreDatabaseBackup_ReloadsMainShellAndAllViews()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var invoiceService = ws.CreateInvoiceService();
        var pdfExportService = ws.CreatePdfExportService();
        var dashboardService = ws.CreateDashboardService();
        var bootstrapService = new AppBootstrapService(ws.RootDirectory, eventBus: ws.EventBus, isP2BBackendWired: true);

        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Original Studio",
            OwnerName = "Owner",
            CurrencySymbol = "₱"
        }).IsSuccess);
        Assert.True(clientService.CreateClient(new CreateClientRequest { FullName = "Baseline Client" }).IsSuccess);

        var backupPath = Path.Combine(ws.RootDirectory, "baseline.db");
        Assert.True(studioService.ExportBackup(backupPath).IsSuccess);

        // Mutate workspace after snapshot
        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Mutated Studio",
            OwnerName = "Owner",
            CurrencySymbol = "$"
        }).IsSuccess);
        Assert.True(clientService.CreateClient(new CreateClientRequest { FullName = "Transient Client" }).IsSuccess);

        var prefsPath = Path.Combine(ws.RootDirectory, "ui-prefs.json");
        using var themeManager = new ThemeManager(
            new UiPrefsStore(prefsPath, ws.Logger),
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

        Assert.Equal("mutated studio", shell.StudioHeaderTitle);
        Assert.Equal(2, shell.ClientsViewInstance.LoadedClients.Count);

        var restoreRes = shell.SettingsViewInstance.RestoreBackupForTest(backupPath);
        Assert.True(restoreRes.IsSuccess);
        Assert.Equal(SystemHealthStatus.Healthy, restoreRes.Data!.Status);
        Assert.True(restoreRes.Data.TableCount >= 8);

        Assert.Equal("original studio", shell.StudioHeaderTitle);
        Assert.Single(shell.ClientsViewInstance.LoadedClients);
        Assert.Equal("Baseline Client", shell.ClientsViewInstance.LoadedClients[0].FullName);
        Assert.False(shell.SettingsViewInstance.HasUnsavedChanges);
    }

    [Fact]
    public void AuditRegressions_EditorCurrencyOverflowArchivedDraft_AndDashboardMidnightSync()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var invoiceService = ws.CreateInvoiceService();
        var dashboardService = ws.CreateDashboardService();

        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Dollar Studio",
            OwnerName = "Owner",
            CurrencySymbol = "$"
        }).IsSuccess);

        var activeClient = clientService.CreateClient(new CreateClientRequest { FullName = "Active Co" }).Data!;
        var laterArchivedClient = clientService.CreateClient(new CreateClientRequest { FullName = "Soon Archived Co" }).Data!;

        var draftForSoonArchived = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = laterArchivedClient.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 30),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Draft Work", Quantity = 1, UnitPrice = 250m }]
        }).Data!;
        Assert.True(clientService.ArchiveClient(laterArchivedClient.Id).IsSuccess);

        using var typography = new TypographyRegistry();
        var palette = CodeAnastasyaPalette.CreateLight();

        // 1) Custom currency symbol + giant price overflow safety in live subtotal calculation
        using var newModal = new InvoiceEditorModal(
            invoiceService,
            clientService,
            projectService,
            palette,
            typography,
            ws.DateProvider,
            currencySymbol: "$");
        Assert.StartsWith("SUBTOTAL: $", newModal.SubtotalTextForTest, StringComparison.Ordinal);

        newModal.SetItemsForTest([new InvoiceItemInput { Description = "Massive", Quantity = 9999, UnitPrice = 999999999999999999m }]);
        Assert.StartsWith("SUBTOTAL: $", newModal.SubtotalTextForTest, StringComparison.Ordinal);

        // 2) Draft whose client was archived keeps its original archived client instead of silently switching to activeClient
        using var archivedDraftModal = new InvoiceEditorModal(
            invoiceService,
            clientService,
            projectService,
            palette,
            typography,
            ws.DateProvider,
            existingDraft: draftForSoonArchived);
        Assert.False(archivedDraftModal.TrySubmit());
        Assert.Contains("ARCHIVED", archivedDraftModal.BannerTextForTest, StringComparison.Ordinal);

        // 3) DashboardView demand sync promotes Unpaid -> Overdue across midnight without re-entrant loop
        var dueTomorrow = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = activeClient.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 15),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Retainer", Quantity = 1, UnitPrice = 100m }]
        }).Data!;

        using var dashboard = new DashboardView(dashboardService, studioService, ws.EventBus, invoiceService);
        ws.DateProvider.Today = new DateOnly(2026, 6, 16);
        ws.PublishedEvents.Clear();

        dashboard.RefreshData();

        var reloaded = invoiceService.GetInvoiceById(dueTomorrow.Id).Data!;
        Assert.Equal(InvoiceStatus.Overdue, reloaded.Status);
        Assert.True(dashboard.IsOverdueCriticalAlertActiveForTest);
        Assert.Equal(1, ws.PublishedEvents.Count(e => e.EventType == DomainEventTypes.InvoiceStatusOverdueDetected));
    }
}
