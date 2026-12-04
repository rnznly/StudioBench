using System.Globalization;
using Microsoft.Data.Sqlite;
using StudioBench.Models;

namespace StudioBench.Data.Repositories;

/// <summary>
/// Parameterized SQLite repository for reading persisted <c>Payments</c> history.
/// </summary>
public sealed class PaymentRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;

    public PaymentRepository(SqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    public IReadOnlyList<Payment>? ListInvoicePayments(int invoiceId)
    {
        using var conn = _connectionFactory.OpenConnection();
        using (var existsCmd = conn.CreateCommand())
        {
            existsCmd.CommandText = "SELECT 1 FROM Invoices WHERE Id = @invoiceId;";
            existsCmd.Parameters.AddWithValue("@invoiceId", invoiceId);
            var exists = existsCmd.ExecuteScalar();
            if (exists is null || exists is DBNull)
            {
                return null;
            }
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, InvoiceId, AmountPaid, PaymentDate, PaymentMethod, ReferenceNo
            FROM Payments
            WHERE InvoiceId = @invoiceId
            ORDER BY PaymentDate ASC, Id ASC;";
        cmd.Parameters.AddWithValue("@invoiceId", invoiceId);

        var payments = new List<Payment>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var refNo = reader.GetString(5);
            payments.Add(new Payment
            {
                Id = reader.GetInt32(0),
                InvoiceId = reader.GetInt32(1),
                AmountPaid = MoneyConverter.FromCents(reader.GetInt64(2)),
                PaymentDate = DateOnly.ParseExact(reader.GetString(3), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                PaymentMethod = Enum.Parse<PaymentMethod>(reader.GetString(4), ignoreCase: false),
                ReferenceNo = string.IsNullOrEmpty(refNo) ? null : refNo
            });
        }

        return payments;
    }
}
