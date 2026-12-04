namespace StudioBench.Data;

/// <summary>
/// Converts between API/C# <see cref="decimal"/> major units and SQLite <c>INTEGER</c> minor-unit cents.
/// </summary>
internal static class MoneyConverter
{
    internal const decimal MaxInvoiceTotalMajor = 99999999999.99m;
    internal const decimal MaxItemOrRateMajor = 9999999.99m;
    internal const long MaxInvoiceTotalCents = 9999999999999L;
    internal const long MaxItemOrRateCents = 999999999L;

    public static decimal RoundCurrency(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static bool HasValidCentPrecision(decimal value) =>
        decimal.Truncate(value * 100m) == value * 100m;

    public static long ToCents(decimal value, long maxCents = MaxInvoiceTotalCents, long minCents = 0L)
    {
        if (!HasValidCentPrecision(value))
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                "Monetary values cannot have more than 2 decimal places.");
        }

        decimal scaled = value * 100m;
        if (scaled < minCents || scaled > maxCents)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                $"Monetary minor-unit value must fall within [{minCents}, {maxCents}].");
        }

        return checked((long)scaled);
    }

    public static decimal FromCents(long cents) => cents / 100m;
}
