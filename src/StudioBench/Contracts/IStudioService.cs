using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Stage 1 Studio Profile and local SQLite backup service contract.
/// </summary>
public interface IStudioService
{
    ServiceResult<StudioProfile> GetProfile();

    ServiceResult<StudioProfile> UpdateProfile(StudioProfile profile);

    ServiceResult ExportBackup(string destinationPath);
}
