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
