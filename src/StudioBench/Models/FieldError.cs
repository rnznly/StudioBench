namespace StudioBench.Models;

/// <summary>
/// Represents a field-level validation failure mapped to canonical validation rule codes.
/// </summary>
public sealed class FieldError
{
    public string Field { get; set; } = string.Empty;

    public string Rule { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
