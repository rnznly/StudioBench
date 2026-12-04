using StudioBench.Models;

namespace StudioBench.Data.Repositories;

/// <summary>
/// Parameterized SQLite repository for singleton <c>StudioProfile (Id = 1)</c> persistence.
/// </summary>
public sealed class StudioProfileRepository
{
    internal sealed record ProfileUpdateOutcome(bool Success, bool CurrencyLockedConflict, StudioProfile? Profile);

    private readonly SqliteConnectionFactory _connectionFactory;

    public StudioProfileRepository(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    public StudioProfile? GetProfile()
    {
        using var conn = _connectionFactory.OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, StudioName, OwnerName, Email, Phone, LogoPath, PaymentInstructions, CurrencySymbol
            FROM StudioProfile
            WHERE Id = 1;";

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new StudioProfile
        {
            Id = reader.GetInt32(0),
            StudioName = reader.GetString(1),
            OwnerName = reader.GetString(2),
            Email = NullIfEmpty(reader.GetString(3)),
            Phone = NullIfEmpty(reader.GetString(4)),
            LogoPath = NullIfEmpty(reader.GetString(5)),
            PaymentInstructions = NullIfEmpty(reader.GetString(6)),
            CurrencySymbol = reader.GetString(7)
        };
    }

    internal ProfileUpdateOutcome UpdateProfile(UpdateStudioProfileRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        using var conn = _connectionFactory.OpenConnection();
        using var beginCmd = conn.CreateCommand();
        beginCmd.CommandText = "BEGIN IMMEDIATE;";
        beginCmd.ExecuteNonQuery();

        try
        {
            string currentCurrency;
            bool isLocked;

            using (var checkCmd = conn.CreateCommand())
            {
                checkCmd.CommandText = @"
                    SELECT CurrencySymbol,
                           CASE WHEN CurrencyLocked = 1 OR EXISTS(SELECT 1 FROM Projects) OR EXISTS(SELECT 1 FROM Invoices)
                                THEN 1 ELSE 0 END AS IsLocked
                    FROM StudioProfile
                    WHERE Id = 1;";
                using var reader = checkCmd.ExecuteReader();
                if (!reader.Read())
                {
                    RollbackQuietly(conn);
                    return new ProfileUpdateOutcome(false, false, null);
                }

                currentCurrency = reader.GetString(0);
                isLocked = reader.GetInt32(1) == 1;
            }

            if (isLocked && !string.Equals(request.CurrencySymbol, currentCurrency, StringComparison.Ordinal))
            {
                RollbackQuietly(conn);
                return new ProfileUpdateOutcome(false, true, null);
            }

            using (var updateCmd = conn.CreateCommand())
            {
                updateCmd.CommandText = @"
                    UPDATE StudioProfile
                    SET StudioName = @studioName,
                        OwnerName = @ownerName,
                        Email = @email,
                        Phone = @phone,
                        LogoPath = @logoPath,
                        PaymentInstructions = @paymentInstructions,
                        CurrencySymbol = @currencySymbol
                    WHERE Id = 1;";
                updateCmd.Parameters.AddWithValue("@studioName", request.StudioName);
                updateCmd.Parameters.AddWithValue("@ownerName", request.OwnerName);
                updateCmd.Parameters.AddWithValue("@email", request.Email ?? string.Empty);
                updateCmd.Parameters.AddWithValue("@phone", request.Phone ?? string.Empty);
                updateCmd.Parameters.AddWithValue("@logoPath", request.LogoPath ?? string.Empty);
                updateCmd.Parameters.AddWithValue("@paymentInstructions", request.PaymentInstructions ?? string.Empty);
                updateCmd.Parameters.AddWithValue("@currencySymbol", request.CurrencySymbol);
                updateCmd.ExecuteNonQuery();
            }

            using (var commitCmd = conn.CreateCommand())
            {
                commitCmd.CommandText = "COMMIT;";
                commitCmd.ExecuteNonQuery();
            }

            return new ProfileUpdateOutcome(
                true,
                false,
                new StudioProfile
                {
                    Id = 1,
                    StudioName = request.StudioName,
                    OwnerName = request.OwnerName,
                    Email = request.Email,
                    Phone = request.Phone,
                    LogoPath = request.LogoPath,
                    PaymentInstructions = request.PaymentInstructions,
                    CurrencySymbol = request.CurrencySymbol
                });
        }
        catch
        {
            RollbackQuietly(conn);
            throw;
        }
    }

    private static string? NullIfEmpty(string value) =>
        string.IsNullOrEmpty(value) ? null : value;

    private static void RollbackQuietly(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "ROLLBACK;";
            cmd.ExecuteNonQuery();
        }
        catch
        {
            // Ignore rollback error if transaction is already closed.
        }
    }
}
