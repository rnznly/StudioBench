using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Stage 2 SQLite database health check contract.
/// </summary>
public interface IDatabaseHealthService
{
    ServiceResult<SystemHealth> GetSystemHealth();

    ServiceResult<FirstLaunchVerificationResult> VerifyFirstLaunchSetup();
}
