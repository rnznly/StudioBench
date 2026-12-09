using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Seeds and clears isolated defense demonstration data inside <c>demo.db</c>.
/// </summary>
public interface IDemoSeedService
{
    ServiceResult<SeedDemoResult> SeedDemoWorkspace(SeedDemoRequest request);

    ServiceResult<ClearDemoResult> ClearDemoWorkspace();
}
