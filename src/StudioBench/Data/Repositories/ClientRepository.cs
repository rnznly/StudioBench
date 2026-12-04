using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Data.Repositories;

/// <summary>
/// Parameterized SQLite repository for <c>Clients</c> queries, CRUD, and soft-archive state transitions.
/// </summary>
public sealed class ClientRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IDateProvider _dateProvider;

    public ClientRepository(SqliteConnectionFactory connectionFactory, IDateProvider dateProvider)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
    }

    public IReadOnlyList<Client> ListClients(string? search = null, bool includeArchived = false)
    {
        using var conn = _connectionFactory.OpenConnection();
        using var cmd = conn.CreateCommand();

        var sql = new StringBuilder(@"
            SELECT c.Id, c.FullName, c.CompanyName, c.Email, c.Phone, c.Notes, c.IsArchived, c.CreatedAt,
                   COUNT(p.Id) AS ActiveProjectsCount
            FROM Clients c
            LEFT JOIN Projects p ON p.ClientId = c.Id AND p.Status IN ('InProgress', 'ForReview')
            WHERE 1 = 1");

        if (!includeArchived)
        {
            sql.Append(" AND c.IsArchived = 0");
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var escaped = EscapeLikePattern(search.Trim().ToLowerInvariant());
            sql.Append(@"
                AND (LOWER(c.FullName) LIKE @search ESCAPE '\'
                  OR LOWER(c.CompanyName) LIKE @search ESCAPE '\'
                  OR LOWER(c.Email) LIKE @search ESCAPE '\')");
            cmd.Parameters.AddWithValue("@search", $"%{escaped}%");
        }

        sql.Append(@"
            GROUP BY c.Id, c.FullName, c.CompanyName, c.Email, c.Phone, c.Notes, c.IsArchived, c.CreatedAt
            ORDER BY c.FullName COLLATE NOCASE ASC, c.Id ASC;");

        cmd.CommandText = sql.ToString();

        var clients = new List<Client>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            clients.Add(ReadClient(reader));
        }

        return clients;
    }

    public Client? GetById(int clientId)
    {
        using var conn = _connectionFactory.OpenConnection();
        return GetByIdCore(conn, null, clientId);
    }

    public ClientFinancialSummary? GetSummary(int clientId)
    {
        using var conn = _connectionFactory.OpenConnection();
        var client = GetByIdCore(conn, null, clientId);
        if (client is null)
        {
            return null;
        }

        int totalProjects;
        using (var projCmd = conn.CreateCommand())
        {
            projCmd.CommandText = "SELECT COUNT(*) FROM Projects WHERE ClientId = @id;";
            projCmd.Parameters.AddWithValue("@id", clientId);
            totalProjects = Convert.ToInt32(projCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        var paymentsByInvoice = new Dictionary<int, decimal>();
        using (var payCmd = conn.CreateCommand())
        {
            payCmd.CommandText = @"
                SELECT p.InvoiceId, p.AmountPaid
                FROM Payments p
                INNER JOIN Invoices i ON i.Id = p.InvoiceId
                WHERE i.ClientId = @id
                  AND i.Status NOT IN ('Draft', 'Void');";
            payCmd.Parameters.AddWithValue("@id", clientId);
            using var pr = payCmd.ExecuteReader();
            while (pr.Read())
            {
                var invId = pr.GetInt32(0);
                var amount = MoneyConverter.FromCents(pr.GetInt64(1));
                paymentsByInvoice[invId] = MoneyConverter.RoundCurrency(
                    paymentsByInvoice.GetValueOrDefault(invId) + amount);
            }
        }

        var totalBilled = 0m;
        var totalPaid = 0m;
        var totalUnpaid = 0m;
        using (var invCmd = conn.CreateCommand())
        {
            invCmd.CommandText = @"
                SELECT Id, TotalAmount
                FROM Invoices
                WHERE ClientId = @id
                  AND Status NOT IN ('Draft', 'Void');";
            invCmd.Parameters.AddWithValue("@id", clientId);
            using var ir = invCmd.ExecuteReader();
            while (ir.Read())
            {
                var invId = ir.GetInt32(0);
                var invTotal = MoneyConverter.FromCents(ir.GetInt64(1));
                var invPaid = paymentsByInvoice.GetValueOrDefault(invId);
                var invRemaining = MoneyConverter.RoundCurrency(Math.Max(0m, invTotal - invPaid));

                totalBilled = MoneyConverter.RoundCurrency(totalBilled + invTotal);
                totalPaid = MoneyConverter.RoundCurrency(totalPaid + invPaid);
                totalUnpaid = MoneyConverter.RoundCurrency(totalUnpaid + invRemaining);
            }
        }

        return new ClientFinancialSummary
        {
            ClientId = client.Id,
            FullName = client.FullName,
            CompanyName = client.CompanyName,
            TotalProjectsCount = totalProjects,
            ActiveProjectsCount = client.ActiveProjectsCount,
            TotalBilledAmount = totalBilled,
            TotalPaidAmount = totalPaid,
            TotalUnpaidBalance = totalUnpaid
        };
    }

    public Client CreateClient(CreateClientRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var createdAt = _dateProvider.UtcNow.ToUniversalTime();
        var createdAtText = createdAt.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        using var insertCmd = conn.CreateCommand();
        insertCmd.Transaction = tx;
        insertCmd.CommandText = @"
            INSERT INTO Clients (FullName, CompanyName, Email, Phone, Notes, IsArchived, CreatedAt)
            VALUES (@fullName, @companyName, @email, @phone, @notes, 0, @createdAt);
            SELECT last_insert_rowid();";
        insertCmd.Parameters.AddWithValue("@fullName", request.FullName);
        insertCmd.Parameters.AddWithValue("@companyName", request.CompanyName ?? string.Empty);
        insertCmd.Parameters.AddWithValue("@email", request.Email ?? string.Empty);
        insertCmd.Parameters.AddWithValue("@phone", request.Phone ?? string.Empty);
        insertCmd.Parameters.AddWithValue("@notes", request.Notes ?? string.Empty);
        insertCmd.Parameters.AddWithValue("@createdAt", createdAtText);

        var newId = Convert.ToInt32(insertCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        tx.Commit();

        return new Client
        {
            Id = newId,
            FullName = request.FullName,
            CompanyName = request.CompanyName,
            Email = request.Email,
            Phone = request.Phone,
            Notes = request.Notes,
            IsArchived = false,
            ActiveProjectsCount = 0,
            CreatedAt = createdAt
        };
    }

    public Client? UpdateClient(int clientId, CreateClientRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        using (var updateCmd = conn.CreateCommand())
        {
            updateCmd.Transaction = tx;
            updateCmd.CommandText = @"
                UPDATE Clients
                SET FullName = @fullName,
                    CompanyName = @companyName,
                    Email = @email,
                    Phone = @phone,
                    Notes = @notes
                WHERE Id = @id;";
            updateCmd.Parameters.AddWithValue("@fullName", request.FullName);
            updateCmd.Parameters.AddWithValue("@companyName", request.CompanyName ?? string.Empty);
            updateCmd.Parameters.AddWithValue("@email", request.Email ?? string.Empty);
            updateCmd.Parameters.AddWithValue("@phone", request.Phone ?? string.Empty);
            updateCmd.Parameters.AddWithValue("@notes", request.Notes ?? string.Empty);
            updateCmd.Parameters.AddWithValue("@id", clientId);

            if (updateCmd.ExecuteNonQuery() == 0)
            {
                return null;
            }
        }

        var updated = GetByIdCore(conn, tx, clientId);
        tx.Commit();
        return updated;
    }

    public Client? SetArchiveState(int clientId, bool isArchived)
    {
        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
                UPDATE Clients
                SET IsArchived = @isArchived
                WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@isArchived", isArchived ? 1 : 0);
            cmd.Parameters.AddWithValue("@id", clientId);

            if (cmd.ExecuteNonQuery() == 0)
            {
                return null;
            }
        }

        var updated = GetByIdCore(conn, tx, clientId);
        tx.Commit();
        return updated;
    }

    private static Client? GetByIdCore(SqliteConnection conn, SqliteTransaction? tx, int clientId)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            SELECT c.Id, c.FullName, c.CompanyName, c.Email, c.Phone, c.Notes, c.IsArchived, c.CreatedAt,
                   COUNT(p.Id) AS ActiveProjectsCount
            FROM Clients c
            LEFT JOIN Projects p ON p.ClientId = c.Id AND p.Status IN ('InProgress', 'ForReview')
            WHERE c.Id = @id
            GROUP BY c.Id, c.FullName, c.CompanyName, c.Email, c.Phone, c.Notes, c.IsArchived, c.CreatedAt;";
        cmd.Parameters.AddWithValue("@id", clientId);

        using var reader = cmd.ExecuteReader();
        return reader.Read() ? ReadClient(reader) : null;
    }

    private static Client ReadClient(SqliteDataReader reader)
    {
        var createdAtText = reader.GetString(7);
        var createdAt = DateTimeOffset.Parse(
            createdAtText,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

        return new Client
        {
            Id = reader.GetInt32(0),
            FullName = reader.GetString(1),
            CompanyName = NullIfEmpty(reader.GetString(2)),
            Email = NullIfEmpty(reader.GetString(3)),
            Phone = NullIfEmpty(reader.GetString(4)),
            Notes = NullIfEmpty(reader.GetString(5)),
            IsArchived = reader.GetInt32(6) == 1,
            ActiveProjectsCount = reader.GetInt32(8),
            CreatedAt = createdAt
        };
    }

    private static string? NullIfEmpty(string value) =>
        string.IsNullOrEmpty(value) ? null : value;

    private static string EscapeLikePattern(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
