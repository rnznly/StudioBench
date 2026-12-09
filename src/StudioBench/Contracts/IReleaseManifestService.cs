using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Loads and validates the install-time <c>release-manifest.json</c> artifact.
/// </summary>
public interface IReleaseManifestService
{
    ServiceResult<ReleaseManifest> GetReleaseManifest();
}
