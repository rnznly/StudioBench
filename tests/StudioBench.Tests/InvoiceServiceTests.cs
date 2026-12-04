using StudioBench.Contracts;
using StudioBench.Models;
using Xunit;

namespace StudioBench.Tests;

public sealed class InvoiceServiceTests
{
    [Fact]
    public void CreateDraftEditIssueNumbering_EnforcesMathOverflow_ArchivedClient_AndFifoEvents()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Stage 2 Studio",
            OwnerName = "Sam Hambunan",
            CurrencySymbol = "₱"
        }).IsSuccess);

        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var invoiceService = ws.CreateInvoiceService();

        var activeClient = clientService.CreateClient(new CreateClientRequest { FullName = "Client One" }).Data!;
        var otherClient = clientService.CreateClient(new CreateClientRequest { FullName = "Client Two" }).Data!;
        Assert.True(clientService.ArchiveClient(otherClient.Id).IsSuccess);

        var projectOwned = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = activeClient.Id,
            Title = "Editorial Brand"
        }).Data!;

        // Empty items, date inversion, and total > 99,999,999,999.99 reject BEFORE creating or allocating numbers.
        var overflow = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = activeClient.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 14),
            Status = CreateInvoiceStatus.Unpaid,
            Items =
            [
                new InvoiceItemInput { Description = "Huge Line 1", Quantity = 9999, UnitPrice = 9999999.99m },
                new InvoiceItemInput { Description = "Huge Line 2", Quantity = 2, UnitPrice = 9999999.99m }
            ]
        });
        Assert.Equal(ErrorCodes.ValidationFailed, overflow.Error!.ErrorCode);
        Assert.Contains(overflow.Error.FieldErrors!, e => e.Field == "dueDate" && e.Rule == ValidationRuleCodes.DateOrder);
        Assert.Contains(overflow.Error.FieldErrors!, e => e.Field == "items" && e.Rule == ValidationRuleCodes.Range);
        Assert.Empty(invoiceService.ListInvoices().Data!);

        // Archived client rejected with 409 ERR_INVALID_STATE_TRANSITION.
        var archivedAttempt = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = otherClient.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 20),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Retainer", Quantity = 1, UnitPrice = 1000m }]
        });
        Assert.Equal(ErrorCodes.InvalidStateTransition, archivedAttempt.Error!.ErrorCode);

        // Zero-total Draft is allowed, while issuing a zero-total invoice rejects with 422 ERR_INVOICE_EMPTY.
        ws.PublishedEvents.Clear();
        var zeroDraft = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = activeClient.Id,
            ProjectId = projectOwned.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 25),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Complimentary Mockup", Quantity = 1, UnitPrice = 0.00m }]
        });
        Assert.True(zeroDraft.IsSuccess);
        Assert.Equal("INV-2026-001", zeroDraft.Data!.InvoiceNumber);
        Assert.Equal("₱", zeroDraft.Data.CurrencySymbol);
        Assert.Equal(InvoiceStatus.Draft, zeroDraft.Data.Status);
        Assert.Single(ws.PublishedEvents);
        Assert.Equal(DomainEventTypes.InvoiceRecordCreated, ws.PublishedEvents[0].EventType);

        var emptyIssue = invoiceService.IssueInvoice(zeroDraft.Data.Id);
        Assert.Equal(ErrorCodes.InvoiceEmpty, emptyIssue.Error!.ErrorCode);

        // UpdateDraftInvoice recomputes C# decimal AwayFromZero totals and transitions Draft -> Unpaid with FIFO events.
        ws.PublishedEvents.Clear();
        var editedAndIssued = invoiceService.UpdateDraftInvoice(zeroDraft.Data.Id, new CreateInvoiceRequest
        {
            ClientId = activeClient.Id,
            ProjectId = projectOwned.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 25),
            Status = CreateInvoiceStatus.Unpaid,
            Items =
            [
                new InvoiceItemInput { Description = "Identity System", Quantity = 3, UnitPrice = 3333.33m },
                new InvoiceItemInput { Description = "Guidelines", Quantity = 1, UnitPrice = 500.50m }
            ]
        });
        Assert.True(editedAndIssued.IsSuccess);
        Assert.Equal("INV-2026-001", editedAndIssued.Data!.InvoiceNumber);
        Assert.Equal(10500.49m, editedAndIssued.Data.TotalAmount);
        Assert.Equal(InvoiceStatus.Unpaid, editedAndIssued.Data.Status);
        Assert.Equal(2, ws.PublishedEvents.Count);
        Assert.Equal(DomainEventTypes.InvoiceRecordUpdated, ws.PublishedEvents[0].EventType);
        Assert.Equal(DomainEventTypes.InvoiceStatusIssued, ws.PublishedEvents[1].EventType);

        // Editing a non-Draft invoice is blocked with 409.
        var editIssuedBlocked = invoiceService.UpdateDraftInvoice(zeroDraft.Data.Id, new CreateInvoiceRequest
        {
            ClientId = activeClient.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 25),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Changed", Quantity = 1, UnitPrice = 100m }]
        });
        Assert.Equal(ErrorCodes.InvalidStateTransition, editIssuedBlocked.Error!.ErrorCode);

        // Sequential numbering continues in 2026 and resets cleanly to 001 in 2027.
        var second2026 = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = activeClient.Id,
            IssueDate = new DateOnly(2026, 12, 31),
            DueDate = new DateOnly(2027, 1, 15),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Year-End Work", Quantity = 1, UnitPrice = 1000m }]
        });
        var first2027 = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = activeClient.Id,
            IssueDate = new DateOnly(2027, 1, 5),
            DueDate = new DateOnly(2027, 1, 20),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "New Year Retainer", Quantity = 1, UnitPrice = 2000m }]
        });
        Assert.Equal("INV-2026-002", second2026.Data!.InvoiceNumber);
        Assert.Equal("INV-2027-001", first2027.Data!.InvoiceNumber);
    }

    [Fact]
    public void Payments_OverdueDeduplication_Voiding_AndClientFinancialSummary_EnforceStage2Rules()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var invoiceService = ws.CreateInvoiceService();
        var dashboardService = ws.CreateDashboardService();

        var client = clientService.CreateClient(new CreateClientRequest { FullName = "Billing Client" }).Data!;
        projectService.CreateProject(new CreateProjectRequest { ClientId = client.Id, Title = "Project One", Status = ProjectStatus.InProgress });

        // Issued invoice due tomorrow (2026-06-16): receives partial payment then crosses midnight into past-due Partial.
        var inv1 = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            IssueDate = new DateOnly(2026, 6, 10),
            DueDate = new DateOnly(2026, 6, 16),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Sprint 1", Quantity = 1, UnitPrice = 1000m }]
        }).Data!;

        // Second Unpaid invoice due 2026-06-16 (will promote Unpaid -> Overdue cleanly).
        var inv2 = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            IssueDate = new DateOnly(2026, 6, 10),
            DueDate = new DateOnly(2026, 6, 16),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Sprint 2", Quantity = 1, UnitPrice = 500m }]
        }).Data!;

        // Draft invoice (excluded from ClientFinancialSummary and Dashboard).
        var draftInv = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 30),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Future Draft", Quantity = 1, UnitPrice = 9000m }]
        }).Data!;

        // Partial payment on inv1 -> remaining 600.00; voiding Partial invoice must return 409.
        var pay1 = invoiceService.RecordPayment(inv1.Id, new RecordPaymentRequest
        {
            AmountPaid = 400m,
            PaymentDate = new DateOnly(2026, 6, 15),
            PaymentMethod = PaymentMethod.BankTransfer,
            ReferenceNo = "TXN-1"
        });
        Assert.True(pay1.IsSuccess);
        Assert.Equal(InvoiceStatus.Partial, pay1.Data!.Status);
        Assert.Equal(600m, pay1.Data.RemainingBalance);
        Assert.False(pay1.Data.IsOverdue);

        var voidPartialBlocked = invoiceService.VoidInvoice(inv1.Id, "Should fail");
        Assert.Equal(ErrorCodes.InvalidStateTransition, voidPartialBlocked.Error!.ErrorCode);

        // Overpayment rejected cleanly.
        var overpay = invoiceService.RecordPayment(inv1.Id, new RecordPaymentRequest
        {
            AmountPaid = 600.01m,
            PaymentDate = new DateOnly(2026, 6, 15),
            PaymentMethod = PaymentMethod.Cash
        });
        Assert.Equal(ErrorCodes.OverpaymentNotAllowed, overpay.Error!.ErrorCode);

        // Void inv2 cleanly (Unpaid with 0 paid) -> Void with trimmed reason; excluded from Dashboard and Client summary.
        var voidedInv2 = invoiceService.VoidInvoice(inv2.Id, "  Canceled scope  ");
        Assert.True(voidedInv2.IsSuccess);
        Assert.Equal(InvoiceStatus.Void, voidedInv2.Data!.Status);
        Assert.Equal("Canceled scope", voidedInv2.Data.VoidReason);
        Assert.False(voidedInv2.Data.IsOverdue);

        // Advance calendar past 2026-06-16 and add another unpaid past-due invoice to verify RefreshOverdueStatuses & daily deduplication.
        var inv3 = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            IssueDate = new DateOnly(2026, 6, 10),
            DueDate = new DateOnly(2026, 6, 16),
            Status = CreateInvoiceStatus.Unpaid,
            Items = [new InvoiceItemInput { Description = "Sprint 3", Quantity = 1, UnitPrice = 750m }]
        }).Data!;

        ws.DateProvider.Today = new DateOnly(2026, 6, 17);
        ws.PublishedEvents.Clear();

        var refreshed = invoiceService.RefreshOverdueStatuses();
        Assert.True(refreshed.IsSuccess);
        Assert.Equal(2, refreshed.Data); // inv1 (Partial + isOverdue=true) & inv3 (Unpaid -> Overdue)
        Assert.Equal(2, ws.PublishedEvents.Count(e => e.EventType == DomainEventTypes.InvoiceStatusOverdueDetected));

        // Same local day second call must emit ZERO duplicate overdue events.
        ws.PublishedEvents.Clear();
        var secondRefreshSameDay = invoiceService.RefreshOverdueStatuses();
        Assert.Equal(0, secondRefreshSameDay.Data);
        Assert.Empty(ws.PublishedEvents);

        var reloadedInv1 = invoiceService.GetInvoiceById(inv1.Id).Data!;
        Assert.Equal(InvoiceStatus.Partial, reloadedInv1.Status);
        Assert.True(reloadedInv1.IsOverdue);

        var reloadedInv3 = invoiceService.GetInvoiceById(inv3.Id).Data!;
        Assert.Equal(InvoiceStatus.Overdue, reloadedInv3.Status);

        // ClientFinancialSummary excludes Draft (9000) and Void (500): billed = 1000 + 750 = 1750, paid = 400, unpaid = 1350.
        var clientSummary = clientService.GetClientSummary(client.Id).Data!;
        Assert.Equal(1, clientSummary.TotalProjectsCount);
        Assert.Equal(1, clientSummary.ActiveProjectsCount);
        Assert.Equal(1750m, clientSummary.TotalBilledAmount);
        Assert.Equal(400m, clientSummary.TotalPaidAmount);
        Assert.Equal(1350m, clientSummary.TotalUnpaidBalance);

        // Dashboard reflects exact active overdue totals (excluding Draft & Void).
        var dash = dashboardService.GetSummary().Data!;
        Assert.Equal(1350m, dash.TotalUnpaidAmount);
        Assert.Equal(2, dash.OverdueInvoicesCount);

        // Paying remaining 600 on inv1 transitions Partial -> Paid in FIFO order and clears overdue.
        ws.PublishedEvents.Clear();
        var finalPay = invoiceService.RecordPayment(inv1.Id, new RecordPaymentRequest
        {
            AmountPaid = 600m,
            PaymentDate = new DateOnly(2026, 6, 17),
            PaymentMethod = PaymentMethod.EWallet
        });
        Assert.Equal(InvoiceStatus.Paid, finalPay.Data!.Status);
        Assert.False(finalPay.Data.IsOverdue);
        Assert.Equal(0m, finalPay.Data.RemainingBalance);
        Assert.Equal(2, ws.PublishedEvents.Count);
        Assert.Equal(DomainEventTypes.InvoicePaymentRecorded, ws.PublishedEvents[0].EventType);
        Assert.Equal(DomainEventTypes.InvoiceStatusPaidInFull, ws.PublishedEvents[1].EventType);
        Assert.Equal(2, invoiceService.ListInvoicePayments(inv1.Id).Data!.Count);

        // Paid invoice cannot be voided or paid again.
        Assert.Equal(ErrorCodes.InvalidStateTransition, invoiceService.VoidInvoice(inv1.Id).Error!.ErrorCode);
        Assert.Equal(ErrorCodes.InvalidStateTransition, invoiceService.RecordPayment(inv1.Id, new RecordPaymentRequest
        {
            AmountPaid = 1m,
            PaymentDate = new DateOnly(2026, 6, 17),
            PaymentMethod = PaymentMethod.Cash
        }).Error!.ErrorCode);
    }
}
