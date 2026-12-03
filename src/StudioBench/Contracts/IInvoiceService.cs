using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Stage 1 Invoice lifecycle, line-item calculation, and payment recording service contract.
/// </summary>
public interface IInvoiceService
{
    ServiceResult<IReadOnlyList<Invoice>> ListInvoices(InvoiceStatus? status = null, int? clientId = null);

    ServiceResult<Invoice> CreateInvoice(CreateInvoiceRequest request);

    ServiceResult<Invoice> UpdateDraftInvoice(int invoiceId, CreateInvoiceRequest request);

    ServiceResult<Invoice> IssueInvoice(int invoiceId);

    ServiceResult<IReadOnlyList<Payment>> ListInvoicePayments(int invoiceId);

    ServiceResult<Invoice> RecordPayment(int invoiceId, RecordPaymentRequest request);

    ServiceResult<int> RefreshOverdueStatuses();
}
