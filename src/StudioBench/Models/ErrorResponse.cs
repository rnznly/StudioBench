namespace StudioBench.Models;

/// <summary>
/// Standardized error payload returned across all StudioBench service boundaries.
/// </summary>
public sealed class ErrorResponse
{
    public string ErrorCode { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public IReadOnlyList<FieldError>? FieldErrors { get; set; }
}
