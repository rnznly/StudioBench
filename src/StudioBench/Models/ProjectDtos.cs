namespace StudioBench.Models;

/// <summary>
/// Input payload for creating or updating a project record.
/// </summary>
public sealed class CreateProjectRequest
{
    public int ClientId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Category { get; set; }

    public ProjectStatus Status { get; set; } = ProjectStatus.Lead;

    public decimal AgreedRate { get; set; }

    public int MaxRevisions { get; set; } = 3;

    public DateOnly? DueDate { get; set; }
}

/// <summary>
/// Persisted Stage 1 project entity DTO.
/// </summary>
public sealed class Project
{
    public int Id { get; set; }

    public int ClientId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Category { get; set; }

    public ProjectStatus Status { get; set; } = ProjectStatus.Lead;

    public decimal AgreedRate { get; set; }

    public int RevisionsUsed { get; set; }

    public int MaxRevisions { get; set; } = 3;

    public DateOnly? DueDate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
