using System.Globalization;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Data.Repositories;

/// <summary>
/// Read-only parameterized repository aggregating <see cref="DashboardSummary"/> metrics
/// strictly using <see cref="IDateProvider.Today"/> and C# <see cref="decimal"/> minor-unit conversion.
/// </summary>
public sealed class DashboardRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IDateProvider _dateProvider;

    public DashboardRepository(SqliteConnectionFactory connectionFactory, IDateProvider dateProvider)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
    }

    public DashboardSummary GetSummary()
    {
        var today = _dateProvider.Today;
        var deadlineHorizon = today.AddDays(7);

        using var conn = _connectionFactory.OpenConnection();
        using var tx = conn.BeginTransaction();

        var activeProjectsCount = QueryScalarInt(
            conn,
            tx,
            "SELECT COUNT(*) FROM Projects WHERE Status IN ('InProgress', 'ForReview');");

        var pendingDeliverablesCount = QueryScalarInt(
            conn,
            tx,
            @"SELECT COUNT(*)
              FROM Deliverables d
              INNER JOIN Projects p ON p.Id = d.ProjectId
              WHERE d.IsCompleted = 0 AND p.Status IN ('InProgress', 'ForReview');");

        var upcomingDeadlines = ReadUpcomingDeadlines(conn, tx, today, deadlineHorizon);

        var (totalUnpaidAmount, overdueInvoices) = ReadUnpaidAndOverdueInvoices(conn, tx, today);

        tx.Commit();

        return new DashboardSummary
        {
            ActiveProjectsCount = activeProjectsCount,
            PendingDeliverablesCount = pendingDeliverablesCount,
            TotalUnpaidAmount = totalUnpaidAmount,
            OverdueInvoicesCount = overdueInvoices.Count,
            UpcomingDeadlines = upcomingDeadlines,
            OverdueInvoices = overdueInvoices
        };
    }

    private static int QueryScalarInt(SqliteConnection conn, SqliteTransaction tx, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static List<Project> ReadUpcomingDeadlines(
        SqliteConnection conn,
        SqliteTransaction tx,
        DateOnly today,
        DateOnly deadlineHorizon)
    {
        var projects = new List<Project>();
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            SELECT Id, ClientId, Title, Category, Status, AgreedRate, RevisionsUsed, MaxRevisions, DueDate, CreatedAt
            FROM Projects
            WHERE Status IN ('InProgress', 'ForReview')
              AND DueDate IS NOT NULL
            ORDER BY DueDate ASC, Id ASC;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var dueDateText = reader.GetString(8);
            var dueDate = DateOnly.ParseExact(dueDateText, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (dueDate < today || dueDate > deadlineHorizon)
            {
                continue;
            }

            var status = Enum.Parse<ProjectStatus>(reader.GetString(4), ignoreCase: false);
            var agreedRateCents = reader.GetInt64(5);
            var createdAt = DateTimeOffset.Parse(
                reader.GetString(9),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

            projects.Add(new Project
            {
                Id = reader.GetInt32(0),
                ClientId = reader.GetInt32(1),
                Title = reader.GetString(2),
                Category = string.IsNullOrEmpty(reader.GetString(3)) ? null : reader.GetString(3),
                Status = status,
                AgreedRate = MoneyConverter.FromCents(agreedRateCents),
                RevisionsUsed = reader.GetInt32(6),
                MaxRevisions = reader.GetInt32(7),
                DueDate = dueDate,
                CreatedAt = createdAt
            });
        }

        return projects;
    }

    private static (decimal TotalUnpaidAmount, List<Invoice> OverdueInvoices) ReadUnpaidAndOverdueInvoices(
        SqliteConnection conn,
        SqliteTransaction tx,
        DateOnly today)
    {
        var paymentsByInvoice = new Dictionary<int, decimal>();
        using (var payCmd = conn.CreateCommand())
        {
            payCmd.Transaction = tx;
            payCmd.CommandText = @"
                SELECT p.InvoiceId, p.AmountPaid
                FROM Payments p
                INNER JOIN Invoices i ON i.Id = p.InvoiceId
                WHERE i.Status IN ('Unpaid', 'Partial', 'Overdue');";

            using var pr = payCmd.ExecuteReader();
            while (pr.Read())
            {
                var invoiceId = pr.GetInt32(0);
                var amount = MoneyConverter.FromCents(pr.GetInt64(1));
                paymentsByInvoice[invoiceId] = MoneyConverter.RoundCurrency(
                    paymentsByInvoice.GetValueOrDefault(invoiceId) + amount);
            }
        }

        var itemsByInvoice = new Dictionary<int, List<InvoiceItem>>();
        using (var itemCmd = conn.CreateCommand())
        {
            itemCmd.Transaction = tx;
            itemCmd.CommandText = @"
                SELECT ii.Id, ii.InvoiceId, ii.Description, ii.Quantity, ii.UnitPrice
                FROM InvoiceItems ii
                INNER JOIN Invoices i ON i.Id = ii.InvoiceId
                WHERE i.Status IN ('Unpaid', 'Partial', 'Overdue')
                ORDER BY ii.Id ASC;";

            using var ir = itemCmd.ExecuteReader();
            while (ir.Read())
            {
                var invoiceId = ir.GetInt32(1);
                var qty = ir.GetInt32(3);
                var unitPrice = MoneyConverter.FromCents(ir.GetInt64(4));
                var lineTotal = MoneyConverter.RoundCurrency(qty * unitPrice);

                if (!itemsByInvoice.TryGetValue(invoiceId, out var list))
                {
                    list = [];
                    itemsByInvoice[invoiceId] = list;
                }

                list.Add(new InvoiceItem
                {
                    Id = ir.GetInt32(0),
                    Description = ir.GetString(2),
                    Quantity = qty,
                    UnitPrice = unitPrice,
                    LineTotal = lineTotal
                });
            }
        }

        var totalUnpaidAmount = 0m;
        var overdueInvoices = new List<Invoice>();

        using var invCmd = conn.CreateCommand();
        invCmd.Transaction = tx;
        invCmd.CommandText = @"
            SELECT Id, InvoiceNumber, ClientId, ProjectId, IssueDate, DueDate, Status, TotalAmount, CurrencySymbol
            FROM Invoices
            WHERE Status IN ('Unpaid', 'Partial', 'Overdue')
            ORDER BY DueDate ASC, Id ASC;";

        using var r = invCmd.ExecuteReader();
        while (r.Read())
        {
            var id = r.GetInt32(0);
            var issueDate = DateOnly.ParseExact(r.GetString(4), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var dueDate = DateOnly.ParseExact(r.GetString(5), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var status = Enum.Parse<InvoiceStatus>(r.GetString(6), ignoreCase: false);
            var totalAmount = MoneyConverter.FromCents(r.GetInt64(7));
            var amountPaid = paymentsByInvoice.GetValueOrDefault(id);
            var remainingBalance = MoneyConverter.RoundCurrency(Math.Max(0m, totalAmount - amountPaid));

            totalUnpaidAmount = MoneyConverter.RoundCurrency(totalUnpaidAmount + remainingBalance);

            var isOverdue = status == InvoiceStatus.Overdue || today > dueDate;
            if (isOverdue)
            {
                overdueInvoices.Add(new Invoice
                {
                    Id = id,
                    InvoiceNumber = r.GetString(1),
                    ClientId = r.GetInt32(2),
                    ProjectId = r.IsDBNull(3) ? null : r.GetInt32(3),
                    IssueDate = issueDate,
                    DueDate = dueDate,
                    Status = status,
                    CurrencySymbol = r.GetString(8),
                    TotalAmount = totalAmount,
                    AmountPaid = amountPaid,
                    RemainingBalance = remainingBalance,
                    IsOverdue = true,
                    Items = itemsByInvoice.TryGetValue(id, out var items)
                        ? items
                        : Array.Empty<InvoiceItem>()
                });
            }
        }

        return (totalUnpaidAmount, overdueInvoices);
    }
}
