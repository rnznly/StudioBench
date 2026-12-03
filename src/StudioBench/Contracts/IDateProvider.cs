namespace StudioBench.Contracts;

/// <summary>
/// Clock abstraction providing deterministic local dates and UTC timestamps for overdue and deadline checks.
/// </summary>
public interface IDateProvider
{
    DateOnly Today { get; }

    DateTimeOffset UtcNow { get; }
}
