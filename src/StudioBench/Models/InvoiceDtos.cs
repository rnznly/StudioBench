namespace StudioBench.Models;

/// <summary>
/// Line item input when creating an invoice.
/// </summary>
public sealed class InvoiceItemInput
{
    public string Description { get; set; } = string.Empty;

    public int Quantity { get; set; } = 1;

    public decimal UnitPrice { get; set; }
}

/// <summary>
/// Persisted invoice line item with derived <see cref="LineTotal"/>.
/// </summary>
public sealed class InvoiceItem
{
    public int Id { get; set; }

    public string Description { get; set; } = string.Empty;

    public int Quantity { get; set; } = 1;

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}

/// <summary>
/// Input payload for creating a Stage 1 Draft or Unpaid invoice.
/// </summary>
public sealed class CreateInvoiceRequest
{
    public int ClientId { get; set; }

    public int? ProjectId { get; set; }

    public DateOnly IssueDate { get; set; }

    public DateOnly DueDate { get; set; }

    public CreateInvoiceStatus Status { get; set; } = CreateInvoiceStatus.Draft;

    public IReadOnlyList<InvoiceItemInput> Items { get; set; } = Array.Empty<InvoiceItemInput>();
}

/// <summary>
/// Persisted Stage 1 invoice DTO with computed balances and overdue state.
/// </summary>
public sealed class Invoice
{
    public int Id { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;

    public int ClientId { get; set; }

    public int? ProjectId { get; set; }

    public DateOnly IssueDate { get; set; }

    public DateOnly DueDate { get; set; }

    public InvoiceStatus Status { get; set; }

    public string? VoidReason { get; set; }

    public string CurrencySymbol { get; set; } = "₱";

    public decimal TotalAmount { get; set; }

    public decimal AmountPaid { get; set; }

    public decimal RemainingBalance { get; set; }

    public bool IsOverdue { get; set; }

    public IReadOnlyList<InvoiceItem> Items { get; set; } = Array.Empty<InvoiceItem>();
}

/// <summary>
/// Optional payload for voiding a Draft, Unpaid, or Overdue invoice with zero payments.
/// </summary>
public sealed class VoidInvoiceRequest
{
    public string? Reason { get; set; }
}
