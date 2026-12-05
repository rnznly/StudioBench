using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.Services.Pdf;

namespace StudioBench.Data.Repositories;

internal readonly record struct InvoiceWriteOutcome(
    bool InvoiceNotFound,
    bool ClientNotFound,
    bool ClientArchived,
    bool InvalidProjectReference,
    bool EmptyTotalForIssuance,
    bool InvalidStateTransition,
    bool DuplicateInvoiceNumber,
    bool OverpaymentNotAllowed,
    InvoiceStatus? PreviousStatus,
    Invoice? Invoice,
    Payment? RecordedPayment);

internal readonly record struct OverdueAlertCandidate(
    int InvoiceId,
    string InvoiceNumber,
    int ClientId,
    DateOnly DueDate,
    decimal RemainingBalance,
    InvoiceStatus Status,
    DateOnly DetectedOnDate);

internal sealed record InvoicePdfSnapshot(
    Invoice Invoice,
    IssuedInvoicePresentation Presentation);

/// <summary>
/// Parameterized SQLite repository for <c>Invoices</c> and <c>InvoiceItems</c>
/// enforcing immediate-write sequential numbering, C#-decimal calculations, immutable snapshots, and safe voiding.
/// </summary>
public sealed class InvoiceRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IDateProvider _dateProvider;

    public InvoiceRepository(SqliteConnectionFactory connectionFactory, IDateProvider dateProvider)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
    }

    public IReadOnlyList<Invoice> ListInvoices(InvoiceStatus? status = null, int? clientId = null)
    {
        using var conn = _connectionFactory.OpenConnection();
        return ReadInvoices(conn, null, status: status, clientId: clientId, invoiceId: null);
    }

    public Invoice? GetById(int invoiceId)
    {
        using var conn = _connectionFactory.OpenConnection();
        var list = ReadInvoices(conn, null, status: null, clientId: null, invoiceId: invoiceId);
        return list.Count > 0 ? list[0] : null;
    }

    internal InvoicePdfSnapshot? GetPdfSnapshot(int invoiceId)
    {
        using var conn = _connectionFactory.OpenConnection();
        var list = ReadInvoices(conn, null, status: null, clientId: null, invoiceId: invoiceId);
        if (list.Count == 0)
        {
            return null;
        }

        var invoice = list[0];
        string? presentationJson;
        string clientName;
        string studioName;

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                SELECT i.IssuedPresentationJson, c.FullName, sp.StudioName
                FROM Invoices i
                INNER JOIN Clients c ON c.Id = i.ClientId
                INNER JOIN StudioProfile sp ON sp.Id = 1
                WHERE i.Id = @id;";
            cmd.Parameters.AddWithValue("@id", invoiceId);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
            {
                return null;
            }

            presentationJson = reader.IsDBNull(0) ? null : reader.GetString(0);
            clientName = reader.GetString(1);
            studioName = reader.GetString(2);
        }

        var presentation = IssuedInvoicePresentation.FromJsonOrFallback(presentationJson, studioName, clientName);
        return new InvoicePdfSnapshot(invoice, presentation);
    }

    internal InvoiceWriteOutcome CreateInvoice(CreateInvoiceRequest request, decimal computedTotal)
    {
        ArgumentNullException.ThrowIfNull(request);

        var isIssuing = request.Status == CreateInvoiceStatus.Unpaid;
        if (isIssuing && computedTotal <= 0m)
        {
            return FailOutcome(emptyTotal: true);
        }

        var totalCents = MoneyConverter.ToCents(computedTotal, MoneyConverter.MaxInvoiceTotalCents);
        var today = _dateProvider.Today;

        using var conn = _connectionFactory.OpenConnection();
        using var tx = SqliteConnectionFactory.BeginImmediateTransaction(conn);

        var clientInfo = ReadClientInfo(conn, tx, request.ClientId);
        if (clientInfo is null)
        {
            return FailOutcome(clientNotFound: true);
        }

        if (clientInfo.Value.IsArchived)
        {
            return FailOutcome(clientArchived: true);
        }

        string? projectTitle = null;
        if (request.ProjectId.HasValue)
        {
            var projectClient = ReadProjectInfo(conn, tx, request.ProjectId.Value);
            if (projectClient is null || projectClient.Value.ClientId != request.ClientId)
            {
                return FailOutcome(invalidProject: true);
            }

            projectTitle = projectClient.Value.Title;
        }

        var studio = ReadStudioInfo(conn, tx);
        var invoiceNumber = GenerateNextInvoiceNumber(conn, tx, request.IssueDate.Year);
        var persistedStatus = isIssuing
            ? (today > request.DueDate ? InvoiceStatus.Overdue : InvoiceStatus.Unpaid)
            : InvoiceStatus.Draft;

        var presentationJson = isIssuing
            ? BuildValidatedPresentationJson(studio, clientInfo.Value, projectTitle)
            : null;

        int newId;
        try
        {
            using var insertCmd = conn.CreateCommand();
            insertCmd.Transaction = tx;
            insertCmd.CommandText = @"
                INSERT INTO Invoices (
                    ClientId, ProjectId, InvoiceNumber, IssueDate, DueDate, Status,
                    TotalAmount, CurrencySymbol, IssuedPresentationJson, VoidReason, LastOverdueAlertDate
                ) VALUES (
                    @clientId, @projectId, @invoiceNumber, @issueDate, @dueDate, @status,
                    @totalAmount, @currencySymbol, @presentationJson, NULL, NULL
                );
                SELECT last_insert_rowid();";
            insertCmd.Parameters.AddWithValue("@clientId", request.ClientId);
            insertCmd.Parameters.AddWithValue("@projectId", request.ProjectId.HasValue ? request.ProjectId.Value : DBNull.Value);
            insertCmd.Parameters.AddWithValue("@invoiceNumber", invoiceNumber);
            insertCmd.Parameters.AddWithValue("@issueDate", request.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            insertCmd.Parameters.AddWithValue("@dueDate", request.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            insertCmd.Parameters.AddWithValue("@status", persistedStatus.ToString());
            insertCmd.Parameters.AddWithValue("@totalAmount", totalCents);
            insertCmd.Parameters.AddWithValue("@currencySymbol", studio.CurrencySymbol);
            insertCmd.Parameters.AddWithValue("@presentationJson", presentationJson is null ? DBNull.Value : presentationJson);

            newId = Convert.ToInt32(insertCmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19 && ex.Message.Contains("InvoiceNumber", StringComparison.OrdinalIgnoreCase))
        {
            return FailOutcome(duplicateNumber: true);
        }

        InsertInvoiceItems(conn, tx, newId, request.Items);
        var created = ReadInvoices(conn, tx, null, null, newId)[0];
        tx.Commit();

        return new InvoiceWriteOutcome(
            false, false, false, false, false, false, false, false,
            null, created, null);
    }

    internal InvoiceWriteOutcome UpdateDraftInvoice(
        int invoiceId,
        CreateInvoiceRequest request,
        decimal computedTotal)
    {
        ArgumentNullException.ThrowIfNull(request);

        var isIssuing = request.Status == CreateInvoiceStatus.Unpaid;
        if (isIssuing && computedTotal <= 0m)
        {
            return FailOutcome(emptyTotal: true);
        }

        var totalCents = MoneyConverter.ToCents(computedTotal, MoneyConverter.MaxInvoiceTotalCents);
        var today = _dateProvider.Today;

        using var conn = _connectionFactory.OpenConnection();
        using var tx = SqliteConnectionFactory.BeginImmediateTransaction(conn);

        var existingList = ReadInvoices(conn, tx, null, null, invoiceId);
        if (existingList.Count == 0)
        {
            return FailOutcome(invoiceNotFound: true);
        }

        var existing = existingList[0];
        if (existing.Status != InvoiceStatus.Draft)
        {
            return FailOutcome(invalidTransition: true, previousStatus: existing.Status);
        }

        var clientInfo = ReadClientInfo(conn, tx, request.ClientId);
        if (clientInfo is null)
        {
            return FailOutcome(clientNotFound: true);
        }

        if (clientInfo.Value.IsArchived)
        {
            return FailOutcome(clientArchived: true);
        }

        string? projectTitle = null;
        if (request.ProjectId.HasValue)
        {
            var projectClient = ReadProjectInfo(conn, tx, request.ProjectId.Value);
            if (projectClient is null || projectClient.Value.ClientId != request.ClientId)
            {
                return FailOutcome(invalidProject: true);
            }

            projectTitle = projectClient.Value.Title;
        }

        var studio = ReadStudioInfo(conn, tx);
        var persistedStatus = isIssuing
            ? (today > request.DueDate ? InvoiceStatus.Overdue : InvoiceStatus.Unpaid)
            : InvoiceStatus.Draft;

        var presentationJson = isIssuing
            ? BuildValidatedPresentationJson(studio, clientInfo.Value, projectTitle)
            : null;

        using (var updateCmd = conn.CreateCommand())
        {
            updateCmd.Transaction = tx;
            updateCmd.CommandText = isIssuing
                ? @"
                    UPDATE Invoices
                    SET ClientId = @clientId,
                        ProjectId = @projectId,
                        IssueDate = @issueDate,
                        DueDate = @dueDate,
                        Status = @status,
                        TotalAmount = @totalAmount,
                        IssuedPresentationJson = @presentationJson
                    WHERE Id = @id;"
                : @"
                    UPDATE Invoices
                    SET ClientId = @clientId,
                        ProjectId = @projectId,
                        IssueDate = @issueDate,
                        DueDate = @dueDate,
                        Status = @status,
                        TotalAmount = @totalAmount
                    WHERE Id = @id;";
            updateCmd.Parameters.AddWithValue("@clientId", request.ClientId);
            updateCmd.Parameters.AddWithValue("@projectId", request.ProjectId.HasValue ? request.ProjectId.Value : DBNull.Value);
            updateCmd.Parameters.AddWithValue("@issueDate", request.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            updateCmd.Parameters.AddWithValue("@dueDate", request.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            updateCmd.Parameters.AddWithValue("@status", persistedStatus.ToString());
            updateCmd.Parameters.AddWithValue("@totalAmount", totalCents);
            if (isIssuing)
            {
                updateCmd.Parameters.AddWithValue("@presentationJson", presentationJson!);
            }
            updateCmd.Parameters.AddWithValue("@id", invoiceId);
            updateCmd.ExecuteNonQuery();
        }

        using (var delItems = conn.CreateCommand())
        {
            delItems.Transaction = tx;
            delItems.CommandText = "DELETE FROM InvoiceItems WHERE InvoiceId = @id;";
            delItems.Parameters.AddWithValue("@id", invoiceId);
            delItems.ExecuteNonQuery();
        }

        InsertInvoiceItems(conn, tx, invoiceId, request.Items);
        var updated = ReadInvoices(conn, tx, null, null, invoiceId)[0];
        tx.Commit();

        return new InvoiceWriteOutcome(
            false, false, false, false, false, false, false, false,
            existing.Status, updated, null);
    }

    internal InvoiceWriteOutcome IssueInvoice(int invoiceId)
    {
        var today = _dateProvider.Today;

        using var conn = _connectionFactory.OpenConnection();
        using var tx = SqliteConnectionFactory.BeginImmediateTransaction(conn);

        var existingList = ReadInvoices(conn, tx, null, null, invoiceId);
        if (existingList.Count == 0)
        {
            return FailOutcome(invoiceNotFound: true);
        }

        var existing = existingList[0];
        if (existing.Status != InvoiceStatus.Draft)
        {
            return FailOutcome(invalidTransition: true, previousStatus: existing.Status);
        }

        if (existing.TotalAmount <= 0m)
        {
            return FailOutcome(emptyTotal: true, previousStatus: existing.Status);
        }

        var clientInfo = ReadClientInfo(conn, tx, existing.ClientId);
        if (clientInfo is null)
        {
            return FailOutcome(clientNotFound: true);
        }

        string? projectTitle = null;
        if (existing.ProjectId.HasValue)
        {
            projectTitle = ReadProjectInfo(conn, tx, existing.ProjectId.Value)?.Title;
        }

        var studio = ReadStudioInfo(conn, tx);
        var presentationJson = BuildValidatedPresentationJson(studio, clientInfo.Value, projectTitle);
        var nextStatus = today > existing.DueDate ? InvoiceStatus.Overdue : InvoiceStatus.Unpaid;

        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
                UPDATE Invoices
                SET Status = @status,
                    IssuedPresentationJson = @presentationJson
                WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@status", nextStatus.ToString());
            cmd.Parameters.AddWithValue("@presentationJson", presentationJson);
            cmd.Parameters.AddWithValue("@id", invoiceId);
            cmd.ExecuteNonQuery();
        }

        var updated = ReadInvoices(conn, tx, null, null, invoiceId)[0];
        tx.Commit();

        return new InvoiceWriteOutcome(
            false, false, false, false, false, false, false, false,
            existing.Status, updated, null);
    }

    internal InvoiceWriteOutcome VoidInvoice(int invoiceId, string? reason)
    {
        using var conn = _connectionFactory.OpenConnection();
        using var tx = SqliteConnectionFactory.BeginImmediateTransaction(conn);

        var existingList = ReadInvoices(conn, tx, null, null, invoiceId);
        if (existingList.Count == 0)
        {
            return FailOutcome(invoiceNotFound: true);
        }

        var existing = existingList[0];
        if (existing.Status is not (InvoiceStatus.Draft or InvoiceStatus.Unpaid or InvoiceStatus.Overdue) ||
            existing.AmountPaid > 0m)
        {
            return FailOutcome(invalidTransition: true, previousStatus: existing.Status);
        }

        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
                UPDATE Invoices
                SET Status = 'Void',
                    VoidReason = @reason
                WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@reason", reason is null ? DBNull.Value : reason);
            cmd.Parameters.AddWithValue("@id", invoiceId);
            cmd.ExecuteNonQuery();
        }

        var updated = ReadInvoices(conn, tx, null, null, invoiceId)[0];
        tx.Commit();

        return new InvoiceWriteOutcome(
            false, false, false, false, false, false, false, false,
            existing.Status, updated, null);
    }

    internal InvoiceWriteOutcome RecordPayment(int invoiceId, RecordPaymentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var paymentCents = MoneyConverter.ToCents(request.AmountPaid, MoneyConverter.MaxInvoiceTotalCents, minCents: 1L);

        using var conn = _connectionFactory.OpenConnection();
        using var tx = SqliteConnectionFactory.BeginImmediateTransaction(conn);

        var existingList = ReadInvoices(conn, tx, null, null, invoiceId);
        if (existingList.Count == 0)
        {
            return FailOutcome(invoiceNotFound: true);
        }

        var existing = existingList[0];
        if (existing.Status is not (InvoiceStatus.Unpaid or InvoiceStatus.Partial or InvoiceStatus.Overdue))
        {
            return FailOutcome(invalidTransition: true, previousStatus: existing.Status);
        }

        var remaining = existing.RemainingBalance;
        if (request.AmountPaid > remaining)
        {
            return FailOutcome(overpayment: true, previousStatus: existing.Status);
        }

        int paymentId;
        using (var insertPay = conn.CreateCommand())
        {
            insertPay.Transaction = tx;
            insertPay.CommandText = @"
                INSERT INTO Payments (InvoiceId, AmountPaid, PaymentDate, PaymentMethod, ReferenceNo)
                VALUES (@invoiceId, @amountPaid, @paymentDate, @paymentMethod, @referenceNo);
                SELECT last_insert_rowid();";
            insertPay.Parameters.AddWithValue("@invoiceId", invoiceId);
            insertPay.Parameters.AddWithValue("@amountPaid", paymentCents);
            insertPay.Parameters.AddWithValue("@paymentDate", request.PaymentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            insertPay.Parameters.AddWithValue("@paymentMethod", request.PaymentMethod.ToString());
            insertPay.Parameters.AddWithValue("@referenceNo", request.ReferenceNo ?? string.Empty);
            paymentId = Convert.ToInt32(insertPay.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        var newPaid = MoneyConverter.RoundCurrency(existing.AmountPaid + request.AmountPaid);
        var newRemaining = MoneyConverter.RoundCurrency(Math.Max(0m, existing.TotalAmount - newPaid));
        var nextStatus = newRemaining == 0.00m ? InvoiceStatus.Paid : InvoiceStatus.Partial;

        using (var updateInv = conn.CreateCommand())
        {
            updateInv.Transaction = tx;
            updateInv.CommandText = "UPDATE Invoices SET Status = @status WHERE Id = @id;";
            updateInv.Parameters.AddWithValue("@status", nextStatus.ToString());
            updateInv.Parameters.AddWithValue("@id", invoiceId);
            updateInv.ExecuteNonQuery();
        }

        var updated = ReadInvoices(conn, tx, null, null, invoiceId)[0];
        tx.Commit();

        var payment = new Payment
        {
            Id = paymentId,
            InvoiceId = invoiceId,
            AmountPaid = MoneyConverter.FromCents(paymentCents),
            PaymentDate = request.PaymentDate,
            PaymentMethod = request.PaymentMethod,
            ReferenceNo = request.ReferenceNo
        };

        return new InvoiceWriteOutcome(
            false, false, false, false, false, false, false, false,
            existing.Status, updated, payment);
    }

    internal (int UpdatedCount, IReadOnlyList<OverdueAlertCandidate> Alerts) RefreshOverdueStatuses()
    {
        var today = _dateProvider.Today;
        var todayText = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        using var conn = _connectionFactory.OpenConnection();
        using var tx = SqliteConnectionFactory.BeginImmediateTransaction(conn);

        var paymentsByInvoice = ReadPaymentsByInvoice(conn, tx, invoiceId: null);
        var candidates = new List<(
            int Id,
            string Number,
            int ClientId,
            DateOnly DueDate,
            InvoiceStatus Status,
            decimal Remaining,
            string? LastAlertDate)>();

        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
                SELECT Id, InvoiceNumber, ClientId, DueDate, Status, TotalAmount, LastOverdueAlertDate
                FROM Invoices
                WHERE Status IN ('Unpaid', 'Partial', 'Overdue')
                  AND DueDate < @todayText
                ORDER BY DueDate ASC, Id ASC;";
            cmd.Parameters.AddWithValue("@todayText", todayText);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var id = reader.GetInt32(0);
                var dueDate = DateOnly.ParseExact(reader.GetString(3), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (today <= dueDate)
                {
                    continue;
                }

                var status = Enum.Parse<InvoiceStatus>(reader.GetString(4), ignoreCase: false);
                var total = MoneyConverter.FromCents(reader.GetInt64(5));
                var paid = paymentsByInvoice.GetValueOrDefault(id);
                var remaining = MoneyConverter.RoundCurrency(Math.Max(0m, total - paid));
                if (remaining <= 0m)
                {
                    continue;
                }

                candidates.Add((
                    id,
                    reader.GetString(1),
                    reader.GetInt32(2),
                    dueDate,
                    status,
                    remaining,
                    reader.IsDBNull(6) ? null : reader.GetString(6)));
            }
        }

        var updatedCount = 0;
        var alerts = new List<OverdueAlertCandidate>();

        foreach (var c in candidates)
        {
            var nextStatus = c.Status == InvoiceStatus.Unpaid ? InvoiceStatus.Overdue : c.Status;
            var statusChanged = nextStatus != c.Status;
            var alertDueToday = !string.Equals(c.LastAlertDate, todayText, StringComparison.Ordinal);

            if (!statusChanged && !alertDueToday)
            {
                continue;
            }

            using (var updateCmd = conn.CreateCommand())
            {
                updateCmd.Transaction = tx;
                updateCmd.CommandText = @"
                    UPDATE Invoices
                    SET Status = @status,
                        LastOverdueAlertDate = @alertDate
                    WHERE Id = @id;";
                updateCmd.Parameters.AddWithValue("@status", nextStatus.ToString());
                updateCmd.Parameters.AddWithValue("@alertDate", todayText);
                updateCmd.Parameters.AddWithValue("@id", c.Id);
                updateCmd.ExecuteNonQuery();
            }

            updatedCount++;
            if (alertDueToday)
            {
                alerts.Add(new OverdueAlertCandidate(
                    c.Id,
                    c.Number,
                    c.ClientId,
                    c.DueDate,
                    c.Remaining,
                    nextStatus,
                    today));
            }
        }

        tx.Commit();
        return (updatedCount, alerts);
    }

    private List<Invoice> ReadInvoices(
        SqliteConnection conn,
        SqliteTransaction? tx,
        InvoiceStatus? status,
        int? clientId,
        int? invoiceId)
    {
        var today = _dateProvider.Today;
        var paymentsByInvoice = ReadPaymentsByInvoice(conn, tx, invoiceId);
        var itemsByInvoice = ReadItemsByInvoice(conn, tx, invoiceId);

        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;

        var sql = new StringBuilder(@"
            SELECT Id, InvoiceNumber, ClientId, ProjectId, IssueDate, DueDate, Status, VoidReason, CurrencySymbol, TotalAmount
            FROM Invoices
            WHERE 1 = 1");

        if (status.HasValue)
        {
            sql.Append(" AND Status = @status");
            cmd.Parameters.AddWithValue("@status", status.Value.ToString());
        }

        if (clientId.HasValue)
        {
            sql.Append(" AND ClientId = @clientId");
            cmd.Parameters.AddWithValue("@clientId", clientId.Value);
        }

        if (invoiceId.HasValue)
        {
            sql.Append(" AND Id = @invoiceId");
            cmd.Parameters.AddWithValue("@invoiceId", invoiceId.Value);
        }

        sql.Append(" ORDER BY IssueDate DESC, Id DESC;");
        cmd.CommandText = sql.ToString();

        var list = new List<Invoice>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.GetInt32(0);
            var issueDate = DateOnly.ParseExact(reader.GetString(4), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var dueDate = DateOnly.ParseExact(reader.GetString(5), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var rowStatus = Enum.Parse<InvoiceStatus>(reader.GetString(6), ignoreCase: false);
            var voidReason = reader.IsDBNull(7) ? null : reader.GetString(7);
            var totalAmount = MoneyConverter.FromCents(reader.GetInt64(9));
            var amountPaid = paymentsByInvoice.GetValueOrDefault(id);
            var remainingBalance = MoneyConverter.RoundCurrency(Math.Max(0m, totalAmount - amountPaid));
            var isOverdue = rowStatus == InvoiceStatus.Overdue ||
                            ((rowStatus is InvoiceStatus.Unpaid or InvoiceStatus.Partial) && today > dueDate);

            list.Add(new Invoice
            {
                Id = id,
                InvoiceNumber = reader.GetString(1),
                ClientId = reader.GetInt32(2),
                ProjectId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                IssueDate = issueDate,
                DueDate = dueDate,
                Status = rowStatus,
                VoidReason = string.IsNullOrEmpty(voidReason) ? null : voidReason,
                CurrencySymbol = reader.GetString(8),
                TotalAmount = totalAmount,
                AmountPaid = amountPaid,
                RemainingBalance = remainingBalance,
                IsOverdue = isOverdue,
                Items = itemsByInvoice.TryGetValue(id, out var items)
                    ? items
                    : Array.Empty<InvoiceItem>()
            });
        }

        return list;
    }

    private static Dictionary<int, decimal> ReadPaymentsByInvoice(
        SqliteConnection conn,
        SqliteTransaction? tx,
        int? invoiceId)
    {
        var map = new Dictionary<int, decimal>();
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = invoiceId.HasValue
            ? "SELECT InvoiceId, AmountPaid FROM Payments WHERE InvoiceId = @invoiceId;"
            : "SELECT InvoiceId, AmountPaid FROM Payments;";
        if (invoiceId.HasValue)
        {
            cmd.Parameters.AddWithValue("@invoiceId", invoiceId.Value);
        }

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.GetInt32(0);
            var amt = MoneyConverter.FromCents(reader.GetInt64(1));
            map[id] = MoneyConverter.RoundCurrency(map.GetValueOrDefault(id) + amt);
        }

        return map;
    }

    private static Dictionary<int, List<InvoiceItem>> ReadItemsByInvoice(
        SqliteConnection conn,
        SqliteTransaction? tx,
        int? invoiceId)
    {
        var map = new Dictionary<int, List<InvoiceItem>>();
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = invoiceId.HasValue
            ? "SELECT Id, InvoiceId, Description, Quantity, UnitPrice FROM InvoiceItems WHERE InvoiceId = @invoiceId ORDER BY Id ASC;"
            : "SELECT Id, InvoiceId, Description, Quantity, UnitPrice FROM InvoiceItems ORDER BY Id ASC;";
        if (invoiceId.HasValue)
        {
            cmd.Parameters.AddWithValue("@invoiceId", invoiceId.Value);
        }

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var invId = reader.GetInt32(1);
            var qty = reader.GetInt32(3);
            var unitPrice = MoneyConverter.FromCents(reader.GetInt64(4));
            var lineTotal = MoneyConverter.RoundCurrency(qty * unitPrice);

            if (!map.TryGetValue(invId, out var items))
            {
                items = [];
                map[invId] = items;
            }

            items.Add(new InvoiceItem
            {
                Id = reader.GetInt32(0),
                Description = reader.GetString(2),
                Quantity = qty,
                UnitPrice = unitPrice,
                LineTotal = lineTotal
            });
        }

        return map;
    }

    private static void InsertInvoiceItems(
        SqliteConnection conn,
        SqliteTransaction tx,
        int invoiceId,
        IReadOnlyList<InvoiceItemInput> items)
    {
        foreach (var item in items)
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"
                INSERT INTO InvoiceItems (InvoiceId, Description, Quantity, UnitPrice)
                VALUES (@invoiceId, @description, @quantity, @unitPrice);";
            cmd.Parameters.AddWithValue("@invoiceId", invoiceId);
            cmd.Parameters.AddWithValue("@description", item.Description);
            cmd.Parameters.AddWithValue("@quantity", item.Quantity);
            cmd.Parameters.AddWithValue("@unitPrice", MoneyConverter.ToCents(item.UnitPrice, MoneyConverter.MaxItemOrRateCents));
            cmd.ExecuteNonQuery();
        }
    }

    private static string GenerateNextInvoiceNumber(SqliteConnection conn, SqliteTransaction tx, int year)
    {
        var prefix = $"INV-{year:0000}-";
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT InvoiceNumber FROM Invoices WHERE InvoiceNumber LIKE @pattern;";
        cmd.Parameters.AddWithValue("@pattern", $"{prefix}%");

        var maxSequence = 0;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var number = reader.GetString(0);
            if (number.StartsWith(prefix, StringComparison.Ordinal) &&
                int.TryParse(number.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var seq) &&
                seq > maxSequence)
            {
                maxSequence = seq;
            }
        }

        return $"{prefix}{(maxSequence + 1):D3}";
    }

    private static ClientSnapshot? ReadClientInfo(SqliteConnection conn, SqliteTransaction tx, int clientId)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT FullName, CompanyName, Email, Phone, IsArchived FROM Clients WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", clientId);
        using var r = cmd.ExecuteReader();
        if (!r.Read())
        {
            return null;
        }

        var comp = r.GetString(1);
        var email = r.GetString(2);
        var phone = r.GetString(3);
        return new ClientSnapshot(
            r.GetString(0),
            string.IsNullOrEmpty(comp) ? null : comp,
            string.IsNullOrEmpty(email) ? null : email,
            string.IsNullOrEmpty(phone) ? null : phone,
            r.GetInt32(4) == 1);
    }

    private static (int ClientId, string Title)? ReadProjectInfo(SqliteConnection conn, SqliteTransaction tx, int projectId)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT ClientId, Title FROM Projects WHERE Id = @id;";
        cmd.Parameters.AddWithValue("@id", projectId);
        using var r = cmd.ExecuteReader();
        return r.Read() ? (r.GetInt32(0), r.GetString(1)) : null;
    }

    private static StudioSnapshot ReadStudioInfo(SqliteConnection conn, SqliteTransaction tx)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            SELECT StudioName, OwnerName, Email, Phone, LogoPath, PaymentInstructions, CurrencySymbol
            FROM StudioProfile
            WHERE Id = 1;";
        using var r = cmd.ExecuteReader();
        if (!r.Read())
        {
            return new StudioSnapshot("My Creative Studio", string.Empty, null, null, null, null, "₱");
        }

        var email = r.GetString(2);
        var phone = r.GetString(3);
        var logo = r.GetString(4);
        var instructions = r.GetString(5);
        return new StudioSnapshot(
            r.GetString(0),
            r.GetString(1),
            string.IsNullOrEmpty(email) ? null : email,
            string.IsNullOrEmpty(phone) ? null : phone,
            string.IsNullOrEmpty(logo) ? null : logo,
            string.IsNullOrEmpty(instructions) ? null : instructions,
            r.GetString(6));
    }

    private static string BuildValidatedPresentationJson(
        StudioSnapshot studio,
        ClientSnapshot client,
        string? projectTitle)
    {
        var json = BuildPresentation(studio, client, projectTitle).ToJson();
        if (!IssuedInvoicePresentation.IsValidSnapshotJson(json, requireVersionAndClient: true))
        {
            throw new InvalidOperationException("Generated issued invoice presentation snapshot failed validation.");
        }

        return json;
    }

    private static IssuedInvoicePresentation BuildPresentation(
        StudioSnapshot studio,
        ClientSnapshot client,
        string? projectTitle) =>
        new()
        {
            SchemaVersion = 1,
            StudioName = studio.StudioName,
            OwnerName = studio.OwnerName,
            StudioEmail = studio.Email,
            StudioPhone = studio.Phone,
            LogoPath = studio.LogoPath,
            LogoBytesBase64 = TryEncodeLogoBase64(studio.LogoPath),
            PaymentInstructions = studio.PaymentInstructions,
            ClientName = client.FullName,
            ClientCompany = client.CompanyName,
            ClientEmail = client.Email,
            ClientPhone = client.Phone,
            ProjectTitle = projectTitle
        };

    private static string? TryEncodeLogoBase64(string? logoPath)
    {
        if (string.IsNullOrWhiteSpace(logoPath))
        {
            return null;
        }

        try
        {
            if (!File.Exists(logoPath))
            {
                return null;
            }

            var bytes = File.ReadAllBytes(logoPath);
            if (bytes.Length == 0)
            {
                return null;
            }

            using var ms = new MemoryStream(bytes);
            using var _ = System.Drawing.Image.FromStream(ms);
            return Convert.ToBase64String(bytes);
        }
        catch
        {
            // Missing or corrupt logo files must never block invoice issuance.
            return null;
        }
    }

    private static InvoiceWriteOutcome FailOutcome(
        bool invoiceNotFound = false,
        bool clientNotFound = false,
        bool clientArchived = false,
        bool invalidProject = false,
        bool emptyTotal = false,
        bool invalidTransition = false,
        bool duplicateNumber = false,
        bool overpayment = false,
        InvoiceStatus? previousStatus = null) =>
        new(
            invoiceNotFound,
            clientNotFound,
            clientArchived,
            invalidProject,
            emptyTotal,
            invalidTransition,
            duplicateNumber,
            overpayment,
            previousStatus,
            null,
            null);

    private readonly record struct ClientSnapshot(
        string FullName,
        string? CompanyName,
        string? Email,
        string? Phone,
        bool IsArchived);

    private readonly record struct StudioSnapshot(
        string StudioName,
        string OwnerName,
        string? Email,
        string? Phone,
        string? LogoPath,
        string? PaymentInstructions,
        string CurrencySymbol);
}
