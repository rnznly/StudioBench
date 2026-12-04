namespace StudioBench.Models;

/// <summary>
/// Input payload for creating or updating a client record.
/// </summary>
public sealed class CreateClientRequest
{
    public string FullName { get; set; } = string.Empty;

    public string? CompanyName { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Notes { get; set; }
}

/// <summary>
/// Persisted Stage 1 client entity DTO.
/// </summary>
public sealed class Client
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string? CompanyName { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Notes { get; set; }

    public bool IsArchived { get; set; }

    public int ActiveProjectsCount { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>
/// Stage 2 client project counts and invoice totals computed strictly in C# <see cref="decimal"/>
/// (excluding <c>Draft</c> and <c>Void</c> invoices across all monetary metrics).
/// </summary>
public sealed class ClientFinancialSummary
{
    public int ClientId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string? CompanyName { get; set; }

    public int TotalProjectsCount { get; set; }

    public int ActiveProjectsCount { get; set; }

    public decimal TotalBilledAmount { get; set; }

    public decimal TotalPaidAmount { get; set; }

    public decimal TotalUnpaidBalance { get; set; }
}
