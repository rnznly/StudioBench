namespace StudioBench.Models;

/// <summary>
/// Canonical Stage 1 project lifecycle statuses.
/// </summary>
public enum ProjectStatus
{
    Lead = 0,
    InProgress = 1,
    ForReview = 2,
    Completed = 3,
    Archived = 4
}

/// <summary>
/// Allowed initial statuses when creating or updating a draft invoice.
/// </summary>
public enum CreateInvoiceStatus
{
    Draft = 0,
    Unpaid = 1
}

/// <summary>
/// Canonical Stage 1 invoice lifecycle statuses (<c>Void</c> is added in Stage 2 / Phase 3).
/// </summary>
public enum InvoiceStatus
{
    Draft = 0,
    Unpaid = 1,
    Partial = 2,
    Paid = 3,
    Overdue = 4
}

/// <summary>
/// Supported Stage 1 offline payment recording methods.
/// </summary>
public enum PaymentMethod
{
    Cash = 0,
    BankTransfer = 1,
    EWallet = 2,
    Check = 3,
    Other = 4
}
