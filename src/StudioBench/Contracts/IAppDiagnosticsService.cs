using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Provides runtime metadata and sanitized local diagnostics exports.
/// </summary>
public interface IAppDiagnosticsService
{
    ServiceResult<AppVersionInfo> GetAppVersionInfo();

    ServiceResult<ExportResult> ExportDiagnosticsBundle(ExportDiagnosticsBundleRequest request);
}
