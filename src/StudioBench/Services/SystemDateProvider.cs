using StudioBench.Contracts;

namespace StudioBench.Services;

/// <summary>
/// Production <see cref="IDateProvider"/> backed by local calendar date and system UTC clock.
/// </summary>
public sealed class SystemDateProvider : IDateProvider
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
