namespace StudioBench.Models;

/// <summary>
/// Persisted deliverable checklist item belonging to a project.
/// </summary>
public sealed class Deliverable
{
    public int Id { get; set; }

    public int ProjectId { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsCompleted { get; set; }
}
