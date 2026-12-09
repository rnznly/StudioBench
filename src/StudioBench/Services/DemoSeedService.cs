using System.Globalization;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;
using StudioBench.Services.Pdf;

namespace StudioBench.Services;

/// <summary>
/// Seeds and clears realistic demonstration records strictly inside the isolated <c>demo.db</c>
/// SQLite database without touching the freelancer's live <c>studio.db</c>.
/// </summary>
public sealed class DemoSeedService : IDemoSeedService
{
    private readonly SqliteConnectionFactory _demoConnectionFactory;
    private readonly SqliteConnectionFactory _liveConnectionFactory;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;
    private readonly string? _schemaSqlPath;

    public DemoSeedService(
        SqliteConnectionFactory demoConnectionFactory,
        SqliteConnectionFactory liveConnectionFactory,
        IEventBus eventBus,
        IDateProvider? dateProvider = null,
        IAppLogger? logger = null,
        string? schemaSqlPath = null)
    {
        _demoConnectionFactory = demoConnectionFactory ??
            throw new ArgumentNullException(nameof(demoConnectionFactory));
        _liveConnectionFactory = liveConnectionFactory ??
            throw new ArgumentNullException(nameof(liveConnectionFactory));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? new SystemDateProvider();
        _logger = logger;
        _schemaSqlPath = schemaSqlPath;
    }

    public ServiceResult<SeedDemoResult> SeedDemoWorkspace(SeedDemoRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (HasLivePathConflict())
        {
            return ServiceResult<SeedDemoResult>.Fail(
                ErrorCodes.StorageIo,
                "Demo database path conflicts with the live studio database.");
        }

        var initResult = new DatabaseInitializer(
            _demoConnectionFactory,
            WorkspaceSession.NullEventBus.Instance,
            _dateProvider,
            _logger,
            _schemaSqlPath).Initialize();
        if (!initResult.IsSuccess)
        {
            return ServiceResult<SeedDemoResult>.Fail(initResult.Error!);
        }

        IDisposable? workspaceLock = null;
        try
        {
            workspaceLock = _demoConnectionFactory.AcquireWorkspaceLock();

            using var conn = _demoConnectionFactory.OpenConnection();
            using var tx = SqliteConnectionFactory.BeginImmediateTransaction(conn);

            var existingClients = CountRows(conn, tx, "Clients");
            var existingProjects = CountRows(conn, tx, "Projects");
            var existingInvoices = CountRows(conn, tx, "Invoices");
            var existingDeliverables = CountRows(conn, tx, "Deliverables");
            var existingPayments = CountRows(conn, tx, "Payments");
            var hasExistingData = existingClients > 0 || existingProjects > 0 || existingInvoices > 0 ||
                                  existingDeliverables > 0 || existingPayments > 0;

            if (hasExistingData && !request.ForceReset)
            {
                tx.Rollback();
                return ServiceResult<SeedDemoResult>.Fail(
                    ErrorCodes.WorkspaceNotEmpty,
                    "The demo workspace already contains records. Confirm reset to replace its sample data.");
            }

            if (hasExistingData)
            {
                DeleteOperationalRows(conn, tx);
            }

            var profile = ReadDemoStudioProfile(conn, tx);
            var result = InsertSampleWorkspace(conn, tx, profile, request.IncludeOverdueSample);
            tx.Commit();

            workspaceLock.Dispose();
            workspaceLock = null;

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.SystemDemoDataSeeded,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.DemoSeedService,
                Payload = new Dictionary<string, object?>
                {
                    ["clientsSeeded"] = result.ClientsSeeded,
                    ["projectsSeeded"] = result.ProjectsSeeded,
                    ["invoicesSeeded"] = result.InvoicesSeeded,
                    ["paymentsSeeded"] = result.PaymentsSeeded
                }
            });

            return ServiceResult<SeedDemoResult>.Ok(result);
        }
        catch (TimeoutException ex)
        {
            _logger?.LogError("Timed out acquiring demo workspace lock for seed.", ex);
            return ServiceResult<SeedDemoResult>.Fail(
                ErrorCodes.DatabaseLocked,
                "The demo workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("Demo SQLite database locked during seed.", ex);
            return ServiceResult<SeedDemoResult>.Fail(
                ErrorCodes.DatabaseLocked,
                "The demo workspace database is currently locked. Please try again.");
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            _logger?.LogError("Failed seeding demo workspace.", ex);
            return ServiceResult<SeedDemoResult>.Fail(
                ErrorCodes.StorageIo,
                "Unable to seed demo workspace database.");
        }
        finally
        {
            workspaceLock?.Dispose();
        }
    }

    public ServiceResult<ClearDemoResult> ClearDemoWorkspace()
    {
        if (HasLivePathConflict())
        {
            return ServiceResult<ClearDemoResult>.Fail(
                ErrorCodes.StorageIo,
                "Demo database path conflicts with the live studio database.");
        }

        if (!File.Exists(_demoConnectionFactory.DatabasePath))
        {
            var empty = new ClearDemoResult();
            PublishClearedEvent(empty);
            return ServiceResult<ClearDemoResult>.Ok(empty);
        }

        IDisposable? workspaceLock = null;
        try
        {
            workspaceLock = _demoConnectionFactory.AcquireWorkspaceLock();

            using var conn = _demoConnectionFactory.OpenConnection();
            using var tx = SqliteConnectionFactory.BeginImmediateTransaction(conn);

            var deleted = new ClearDemoResult
            {
                ClientsDeleted = CountRows(conn, tx, "Clients"),
                ProjectsDeleted = CountRows(conn, tx, "Projects"),
                InvoicesDeleted = CountRows(conn, tx, "Invoices"),
                PaymentsDeleted = CountRows(conn, tx, "Payments")
            };

            DeleteOperationalRows(conn, tx);
            tx.Commit();

            workspaceLock.Dispose();
            workspaceLock = null;

            PublishClearedEvent(deleted);
            return ServiceResult<ClearDemoResult>.Ok(deleted);
        }
        catch (TimeoutException ex)
        {
            _logger?.LogError("Timed out acquiring demo workspace lock for clear.", ex);
            return ServiceResult<ClearDemoResult>.Fail(
                ErrorCodes.DatabaseLocked,
                "The demo workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError("Demo SQLite database locked during clear.", ex);
            return ServiceResult<ClearDemoResult>.Fail(
                ErrorCodes.DatabaseLocked,
                "The demo workspace database is currently locked. Please try again.");
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            _logger?.LogError("Failed clearing demo workspace.", ex);
            return ServiceResult<ClearDemoResult>.Fail(
                ErrorCodes.StorageIo,
                "Unable to clear demo workspace database.");
        }
        finally
        {
            workspaceLock?.Dispose();
        }
    }

    private bool HasLivePathConflict() =>
        _liveConnectionFactory.ConflictsWithLiveDatabasePath(_demoConnectionFactory.DatabasePath) ||
        _demoConnectionFactory.ConflictsWithLiveDatabasePath(_liveConnectionFactory.DatabasePath);

    private void PublishClearedEvent(ClearDemoResult cleared) =>
        _eventBus.Publish(new DomainEventEnvelope
        {
            EventId = Guid.NewGuid(),
            EventType = DomainEventTypes.SystemDemoDataCleared,
            OccurredAt = _dateProvider.UtcNow,
            Source = DomainEventSources.DemoSeedService,
            Payload = new Dictionary<string, object?>
            {
                ["clientsDeleted"] = cleared.ClientsDeleted,
                ["projectsDeleted"] = cleared.ProjectsDeleted,
                ["invoicesDeleted"] = cleared.InvoicesDeleted,
                ["paymentsDeleted"] = cleared.PaymentsDeleted,
                ["studioProfilePreserved"] = true
            }
        });

    private static void DeleteOperationalRows(SqliteConnection conn, SqliteTransaction tx)
    {
        foreach (var table in new[] { "Payments", "InvoiceItems", "Invoices", "Deliverables", "Projects", "Clients" })
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = $"DELETE FROM {table};";
            cmd.ExecuteNonQuery();
        }
    }

    private static int CountRows(SqliteConnection conn, SqliteTransaction tx, string table)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = $"SELECT count(*) FROM {table};";
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static StudioProfile ReadDemoStudioProfile(SqliteConnection conn, SqliteTransaction tx)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            SELECT StudioName, OwnerName, Email, Phone, LogoPath, PaymentInstructions, CurrencySymbol
            FROM StudioProfile
            WHERE Id = 1;";
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            var currency = reader.IsDBNull(6) ? "₱" : reader.GetString(6);
            return new StudioProfile
            {
                Id = 1,
                StudioName = reader.GetString(0),
                OwnerName = reader.GetString(1),
                Email = reader.IsDBNull(2) ? null : reader.GetString(2),
                Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
                LogoPath = reader.IsDBNull(4) ? null : reader.GetString(4),
                PaymentInstructions = reader.IsDBNull(5) ? null : reader.GetString(5),
                CurrencySymbol = string.IsNullOrWhiteSpace(currency) ? "₱" : currency
            };
        }

        return new StudioProfile { Id = 1, StudioName = "StudioBench Demo", CurrencySymbol = "₱" };
    }

    private SeedDemoResult InsertSampleWorkspace(
        SqliteConnection conn,
        SqliteTransaction tx,
        StudioProfile studio,
        bool includeOverdueSample)
    {
        var today = _dateProvider.Today;
        var createdAt = _dateProvider.UtcNow.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        var year = today.Year;

        var c1 = InsertClient(conn, tx, "Elena Reyes", "Atelier Sol", "elena@ateliersol.ph", "+63 917 555 0101", "Monthly social & brand retainer", createdAt);
        var c2 = InsertClient(conn, tx, "Marco Bautista", "Kubo Roasters", "marco@kuboroasters.ph", "+63 918 555 0144", "Packaging and menu refresh", createdAt);
        var c3 = InsertClient(conn, tx, "Clara Dizon", "Northbound Press", "clara@northbound.ph", null, "Book cover & print layout", createdAt);

        var p1 = InsertProject(conn, tx, c1.Id, "Brand Identity Refresh", "Brand Identity", ProjectStatus.InProgress, 45000m, 4, 3, today.AddDays(3), createdAt);
        InsertDeliverable(conn, tx, p1, "Primary wordmark lockup", isCompleted: true);
        InsertDeliverable(conn, tx, p1, "Social kit & templates", isCompleted: false);

        var p2 = InsertProject(conn, tx, c2.Id, "Seasonal Roast Packaging", "Packaging", ProjectStatus.ForReview, 32000m, 2, 3, today.AddDays(6), createdAt);
        InsertDeliverable(conn, tx, p2, "Die-cut pouch print PDF", isCompleted: true);
        InsertDeliverable(conn, tx, p2, "Color proof sign-off", isCompleted: false);

        _ = InsertProject(conn, tx, c3.Id, "Monograph Cover Layout", "Print", ProjectStatus.Completed, 18000m, 1, 2, today.AddDays(-5), createdAt);
        _ = InsertProject(conn, tx, c2.Id, "Q4 Cafe Signage", "Signage", ProjectStatus.Lead, 12000m, 0, 3, today.AddDays(21), createdAt);

        var inv1 = InsertInvoice(conn, tx, c1, p1, "Brand Identity Refresh", $"INV-{year}-001", today.AddDays(-25), today.AddDays(-10), InvoiceStatus.Paid, studio, "Brand Discovery & Strategy", 1, 20000m);
        InsertPayment(conn, tx, inv1, 20000m, today.AddDays(-12), PaymentMethod.BankTransfer, "BPI-DEMO-001");

        var inv2 = InsertInvoice(conn, tx, c2, p2, "Seasonal Roast Packaging", $"INV-{year}-002", today.AddDays(-18), today.AddDays(12), InvoiceStatus.Partial, studio, "Packaging Design Deposit & Mockups", 2, 16000m);
        InsertPayment(conn, tx, inv2, 10000m, today.AddDays(-14), PaymentMethod.EWallet, "GCASH-DEMO-01");
        InsertPayment(conn, tx, inv2, 6000m, today.AddDays(-8), PaymentMethod.Cash, "CASH-DEMO-02");

        _ = InsertInvoice(conn, tx, c1, p1, "Brand Identity Refresh", $"INV-{year}-003", today.AddDays(-2), today.AddDays(14), InvoiceStatus.Unpaid, studio, "Brand Guidelines & Final Assets", 1, 25000m);
        _ = InsertInvoice(conn, tx, c2, null, null, $"INV-{year}-004", today, today.AddDays(30), InvoiceStatus.Draft, studio, "Optional Merch Add-On", 1, 8500m);

        if (includeOverdueSample)
        {
            _ = InsertInvoice(conn, tx, c3, null, null, $"INV-{year}-005", today.AddDays(-21), today.AddDays(-7), InvoiceStatus.Overdue, studio, "Print Pre-Press Production", 1, 18000m);
        }
        else
        {
            _ = InsertInvoice(conn, tx, c3, null, null, $"INV-{year}-005", today.AddDays(-1), today.AddDays(10), InvoiceStatus.Unpaid, studio, "Print Pre-Press Production", 1, 18000m);
        }

        return new SeedDemoResult
        {
            ClientsSeeded = 3,
            ProjectsSeeded = 4,
            InvoicesSeeded = 5,
            PaymentsSeeded = 3
        };
    }

    private sealed record DemoClientSeed(int Id, string FullName, string CompanyName, string Email, string? Phone);

    private static DemoClientSeed InsertClient(
        SqliteConnection conn,
        SqliteTransaction tx,
        string fullName,
        string companyName,
        string email,
        string? phone,
        string notes,
        string createdAt)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            INSERT INTO Clients (FullName, CompanyName, Email, Phone, Notes, IsArchived, CreatedAt)
            VALUES (@fullName, @companyName, @email, @phone, @notes, 0, @createdAt);
            SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@fullName", fullName);
        cmd.Parameters.AddWithValue("@companyName", companyName);
        cmd.Parameters.AddWithValue("@email", email);
        cmd.Parameters.AddWithValue("@phone", phone ?? string.Empty);
        cmd.Parameters.AddWithValue("@notes", notes);
        cmd.Parameters.AddWithValue("@createdAt", createdAt);
        var id = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        return new DemoClientSeed(id, fullName, companyName, email, phone);
    }

    private static int InsertProject(
        SqliteConnection conn,
        SqliteTransaction tx,
        int clientId,
        string title,
        string category,
        ProjectStatus status,
        decimal agreedRate,
        int revisionsUsed,
        int maxRevisions,
        DateOnly dueDate,
        string createdAt)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            INSERT INTO Projects (ClientId, Title, Category, Status, AgreedRate, RevisionsUsed, MaxRevisions, DueDate, CreatedAt)
            VALUES (@clientId, @title, @category, @status, @agreedRate, @revisionsUsed, @maxRevisions, @dueDate, @createdAt);
            SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("@clientId", clientId);
        cmd.Parameters.AddWithValue("@title", title);
        cmd.Parameters.AddWithValue("@category", category);
        cmd.Parameters.AddWithValue("@status", status.ToString());
        cmd.Parameters.AddWithValue("@agreedRate", MoneyConverter.ToCents(agreedRate, MoneyConverter.MaxItemOrRateCents));
        cmd.Parameters.AddWithValue("@revisionsUsed", revisionsUsed);
        cmd.Parameters.AddWithValue("@maxRevisions", maxRevisions);
        cmd.Parameters.AddWithValue("@dueDate", dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("@createdAt", createdAt);
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static void InsertDeliverable(SqliteConnection conn, SqliteTransaction tx, int projectId, string title, bool isCompleted)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            INSERT INTO Deliverables (ProjectId, Title, IsCompleted)
            VALUES (@projectId, @title, @isCompleted);";
        cmd.Parameters.AddWithValue("@projectId", projectId);
        cmd.Parameters.AddWithValue("@title", title);
        cmd.Parameters.AddWithValue("@isCompleted", isCompleted ? 1 : 0);
        cmd.ExecuteNonQuery();
    }

    private static int InsertInvoice(
        SqliteConnection conn,
        SqliteTransaction tx,
        DemoClientSeed client,
        int? projectId,
        string? projectTitle,
        string invoiceNumber,
        DateOnly issueDate,
        DateOnly dueDate,
        InvoiceStatus status,
        StudioProfile studio,
        string itemDescription,
        int quantity,
        decimal unitPrice)
    {
        var totalAmount = MoneyConverter.RoundCurrency(quantity * unitPrice);
        string? presentationJson = null;
        if (status != InvoiceStatus.Draft)
        {
            presentationJson = new IssuedInvoicePresentation
            {
                SchemaVersion = 1,
                StudioName = string.IsNullOrWhiteSpace(studio.StudioName) ? "StudioBench Demo" : studio.StudioName,
                OwnerName = studio.OwnerName,
                StudioEmail = studio.Email,
                StudioPhone = studio.Phone,
                LogoPath = studio.LogoPath,
                PaymentInstructions = studio.PaymentInstructions,
                ClientName = client.FullName,
                ClientCompany = client.CompanyName,
                ClientEmail = client.Email,
                ClientPhone = client.Phone,
                ProjectTitle = projectTitle
            }.ToJson();
        }

        int invoiceId;
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
                INSERT INTO Invoices (
                    ClientId, ProjectId, InvoiceNumber, IssueDate, DueDate, Status,
                    TotalAmount, CurrencySymbol, IssuedPresentationJson, VoidReason, LastOverdueAlertDate
                ) VALUES (
                    @clientId, @projectId, @invoiceNumber, @issueDate, @dueDate, @status,
                    @totalAmount, @currencySymbol, @presentationJson, NULL, NULL
                );
                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("@clientId", client.Id);
            cmd.Parameters.AddWithValue("@projectId", projectId is int pid ? pid : DBNull.Value);
            cmd.Parameters.AddWithValue("@invoiceNumber", invoiceNumber);
            cmd.Parameters.AddWithValue("@issueDate", issueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("@dueDate", dueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            cmd.Parameters.AddWithValue("@status", status.ToString());
            cmd.Parameters.AddWithValue("@totalAmount", MoneyConverter.ToCents(totalAmount, MoneyConverter.MaxInvoiceTotalCents));
            cmd.Parameters.AddWithValue("@currencySymbol", studio.CurrencySymbol);
            cmd.Parameters.AddWithValue("@presentationJson", presentationJson is null ? DBNull.Value : presentationJson);
            invoiceId = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        using (var itemCmd = conn.CreateCommand())
        {
            itemCmd.Transaction = tx;
            itemCmd.CommandText = @"
                INSERT INTO InvoiceItems (InvoiceId, Description, Quantity, UnitPrice)
                VALUES (@invoiceId, @description, @quantity, @unitPrice);";
            itemCmd.Parameters.AddWithValue("@invoiceId", invoiceId);
            itemCmd.Parameters.AddWithValue("@description", itemDescription);
            itemCmd.Parameters.AddWithValue("@quantity", quantity);
            itemCmd.Parameters.AddWithValue("@unitPrice", MoneyConverter.ToCents(unitPrice, MoneyConverter.MaxItemOrRateCents));
            itemCmd.ExecuteNonQuery();
        }

        return invoiceId;
    }

    private static void InsertPayment(
        SqliteConnection conn,
        SqliteTransaction tx,
        int invoiceId,
        decimal amountPaid,
        DateOnly paymentDate,
        PaymentMethod method,
        string referenceNo)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            INSERT INTO Payments (InvoiceId, AmountPaid, PaymentDate, PaymentMethod, ReferenceNo)
            VALUES (@invoiceId, @amountPaid, @paymentDate, @paymentMethod, @referenceNo);";
        cmd.Parameters.AddWithValue("@invoiceId", invoiceId);
        cmd.Parameters.AddWithValue("@amountPaid", MoneyConverter.ToCents(amountPaid, MoneyConverter.MaxInvoiceTotalCents, minCents: 1L));
        cmd.Parameters.AddWithValue("@paymentDate", paymentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("@paymentMethod", method.ToString());
        cmd.Parameters.AddWithValue("@referenceNo", referenceNo);
        cmd.ExecuteNonQuery();
    }
}
