using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Stage 1 + Stage 2 Studio Profile, online SQLite backup, and staged restore service contract.
/// </summary>
public interface IStudioService
{
    ServiceResult<StudioProfile> GetProfile();

    ServiceResult<StudioProfile> UpdateProfile(UpdateStudioProfileRequest request);

    ServiceResult<ExportResult> ExportBackup(string destinationPath);

    ServiceResult<SystemHealth> RestoreDatabaseBackup(string sourceBackupPath);
}
