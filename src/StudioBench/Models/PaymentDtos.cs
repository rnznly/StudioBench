namespace StudioBench.Models;

/// <summary>
/// Input payload for logging a partial or full payment against an invoice.
/// </summary>
public sealed class RecordPaymentRequest
{
    public decimal AmountPaid { get; set; }

    public DateOnly PaymentDate { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public string? ReferenceNo { get; set; }
}

/// <summary>
/// Persisted payment record associated with an invoice.
/// </summary>
public sealed class Payment
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }

    public decimal AmountPaid { get; set; }

    public DateOnly PaymentDate { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public string? ReferenceNo { get; set; }
}
