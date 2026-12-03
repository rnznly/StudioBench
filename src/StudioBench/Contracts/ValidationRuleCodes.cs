namespace StudioBench.Contracts;

/// <summary>
/// Canonical validation rule codes emitted in <c>FieldError.Rule</c>.
/// </summary>
public static class ValidationRuleCodes
{
    public const string Required = "REQUIRED";
    public const string MinLength = "MIN_LENGTH";
    public const string MaxLength = "MAX_LENGTH";
    public const string Range = "RANGE";
    public const string Pattern = "PATTERN";
    public const string DateOrder = "DATE_ORDER";
    public const string MinItems = "MIN_ITEMS";
    public const string RequiredTables = "REQUIRED_TABLES";
    public const string EmptyDataset = "EMPTY_DATASET";

    public static readonly IReadOnlyList<string> All =
    [
        Required,
        MinLength,
        MaxLength,
        Range,
        Pattern,
        DateOrder,
        MinItems,
        RequiredTables,
        EmptyDataset
    ];
}
