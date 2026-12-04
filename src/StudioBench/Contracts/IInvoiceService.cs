using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Stage 1 + Stage 2 Invoice lifecycle, line-item calculation, safe voiding, overdue sync, and payment service contract.
/// </summary>
public interface IInvoiceService
{
    ServiceResult<IReadOnlyList<Invoice>> ListInvoices(InvoiceStatus? status = null, int? clientId = null);

    ServiceResult<Invoice> CreateInvoice(CreateInvoiceRequest request);

    ServiceResult<Invoice> GetInvoiceById(int invoiceId);

    ServiceResult<Invoice> UpdateDraftInvoice(int invoiceId, CreateInvoiceRequest request);

    ServiceResult<Invoice> IssueInvoice(int invoiceId);

    ServiceResult<Invoice> VoidInvoice(int invoiceId, string? reason = null);

    ServiceResult<IReadOnlyList<Payment>> ListInvoicePayments(int invoiceId);

    ServiceResult<Invoice> RecordPayment(int invoiceId, RecordPaymentRequest request);

    ServiceResult<int> RefreshOverdueStatuses();
}
