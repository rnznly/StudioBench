using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// P2A runtime metadata and solution scaffold verification service contract.
/// </summary>
public interface IAppBootstrapService
{
    ServiceResult<BootstrapRuntimeInfo> GetRuntimeInfo();

    ServiceResult<ScaffoldCheckResult> VerifyScaffold();
}
