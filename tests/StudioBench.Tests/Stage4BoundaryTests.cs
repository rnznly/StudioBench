using System.Diagnostics;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;
using StudioBench.Services;
using Xunit;

namespace StudioBench.Tests;

public sealed class Stage4BoundaryTests
{
    [Theory]
    [InlineData("A", 0, ValidationRuleCodes.MinLength)]
    [InlineData("   ", 0, ValidationRuleCodes.Required)]
    [InlineData(" Jo ", 0, null)]
    [InlineData("", 100, null)]
    [InlineData("", 101, ValidationRuleCodes.MaxLength)]
    public void ClientName_BT_STR_01_to_03(string name, int length, string? rule)
    {
        using var workspace = CreateWorkspace();
        var input = length == 0 ? name : new string('a', length);
        var result = workspace.CreateClientService().CreateClient(new CreateClientRequest { FullName = input });
        AssertBoundary(result, "fullName", rule);
        if (rule is null)
        {
            Assert.Equal(input.Trim(), result.Data!.FullName);
        }
    }

    [Theory]
    [InlineData(2, 0, 0, "title", ValidationRuleCodes.MinLength)]
    [InlineData(3, 0, 0, "", null)]
    [InlineData(151, 0, 0, "title", ValidationRuleCodes.MaxLength)]
    [InlineData(3, -1, 0, "agreedRate", ValidationRuleCodes.Range)]
    [InlineData(3, 999999999, 99, "", null)]
    [InlineData(3, 1000000000, 0, "agreedRate", ValidationRuleCodes.Range)]
    [InlineData(3, 0, -1, "maxRevisions", ValidationRuleCodes.Range)]
    [InlineData(3, 0, 100, "maxRevisions", ValidationRuleCodes.Range)]
    public void ProjectBounds_BT_STR_04_BT_NUM_01_02(int length, int cents, int revisions, string field, string? rule)
    {
        using var workspace = CreateWorkspace();
        var result = workspace.CreateProjectService().CreateProject(new CreateProjectRequest
        {
            ClientId = CreateClient(workspace),
            Title = new string('a', length),
            AgreedRate = cents / 100m,
            MaxRevisions = revisions
        });
        AssertBoundary(result, field, rule);
        if (rule is null)
        {
            Assert.Equal(cents / 100m, result.Data!.AgreedRate);
            Assert.Equal(revisions, result.Data.MaxRevisions);
        }
    }

    [Theory]
    [InlineData("", ValidationRuleCodes.Required)]
    [InlineData("₱", null)]
    [InlineData("PHP$1", null)]
    [InlineData("123456", ValidationRuleCodes.MaxLength)]
    public void CurrencySymbol_BT_STR_05(string symbol, string? rule)
    {
        using var workspace = CreateWorkspace();
        var result = workspace.CreateStudioService().UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Boundary Studio",
            OwnerName = "Jo",
            CurrencySymbol = symbol
        });
        AssertBoundary(result, "currencySymbol", rule);
    }

    [Theory]
    [InlineData(0, ValidationRuleCodes.Range)]
    [InlineData(1, null)]
    [InlineData(9999, null)]
    [InlineData(10000, ValidationRuleCodes.Range)]
    public void InvoiceQuantity_BT_NUM_03(int quantity, string? rule)
    {
        using var workspace = CreateWorkspace();
        var request = InvoiceRequest(workspace);
        request.Items[0].Quantity = quantity;
        var result = workspace.CreateInvoiceService().CreateInvoice(request);
        AssertBoundary(result, "items[0].quantity", rule);
        if (rule is null)
        {
            Assert.Equal(quantity, Assert.Single(result.Data!.Items).Quantity);
        }
    }

    [Fact]
    public void PaymentMinimumAndBalance_BT_NUM_04()
    {
        using var workspace = CreateWorkspace();
        var invoices = workspace.CreateInvoiceService();
        var invoice = invoices.CreateInvoice(InvoiceRequest(workspace)).Data!;

        AssertBoundary(invoices.RecordPayment(invoice.Id, Payment(0m)), "amountPaid", ValidationRuleCodes.Range);
        var partial = invoices.RecordPayment(invoice.Id, Payment(0.01m)).Data!;
        Assert.Equal(InvoiceStatus.Partial, partial.Status);
        Assert.Equal(0.99m, partial.RemainingBalance);
        Assert.Equal(ErrorCodes.OverpaymentNotAllowed, invoices.RecordPayment(invoice.Id, Payment(1m)).Error?.ErrorCode);
        var paid = invoices.RecordPayment(invoice.Id, Payment(0.99m)).Data!;
        Assert.Equal(InvoiceStatus.Paid, paid.Status);
        Assert.Equal(0m, paid.RemainingBalance);
    }

    [Fact]
    public void MoneyCap_BT_NUM_04B()
    {
        const decimal cap = 99_999_999_999.99m;
        using var workspace = CreateWorkspace();
        var invoices = workspace.CreateInvoiceService();
        var request = InvoiceRequest(workspace);
        request.Status = CreateInvoiceStatus.Draft;
        request.Items[0].UnitPrice = 0.01m;
        var draft = invoices.CreateInvoice(request).Data!;

        InvoiceItemInput[] capItems =
        [
            new() { Description = "Large order", Quantity = 9999, UnitPrice = 9_999_999.99m },
            new() { Description = "Balance", Quantity = 2, UnitPrice = 5_000_049.99m }
        ];
        var eventCount = workspace.PublishedEvents.Count;
        request.Items = [.. capItems, new() { Description = "Extra cent", UnitPrice = 0.01m }];
        AssertBoundary(invoices.CreateInvoice(request), "items", ValidationRuleCodes.Range);
        AssertBoundary(invoices.UpdateDraftInvoice(draft.Id, request), "items", ValidationRuleCodes.Range);
        var unchanged = Assert.Single(invoices.ListInvoices().Data!);
        Assert.Equal(draft.Id, unchanged.Id);
        Assert.Equal(InvoiceStatus.Draft, unchanged.Status);
        Assert.Equal(0.01m, unchanged.TotalAmount);
        Assert.Equal(eventCount, workspace.PublishedEvents.Count);

        request.Status = CreateInvoiceStatus.Unpaid;
        request.Items = capItems;
        var created = invoices.CreateInvoice(request);
        Assert.True(created.IsSuccess, created.Error?.Message);
        Assert.Equal("INV-2026-002", created.Data!.InvoiceNumber);
        Assert.Equal(cap, invoices.GetInvoiceById(created.Data.Id).Data!.TotalAmount);
        var paid = invoices.RecordPayment(created.Data.Id, Payment(cap));
        Assert.True(paid.IsSuccess, paid.Error?.Message);
        Assert.Equal(InvoiceStatus.Paid, paid.Data!.Status);
        Assert.Equal(cap, paid.Data.AmountPaid);

        using var connection = workspace.ConnectionFactory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT TotalAmount FROM Invoices ORDER BY Id;";
        using var totals = command.ExecuteReader();
        Assert.True(totals.Read());
        Assert.Equal(1L, totals.GetValue(0));
        Assert.True(totals.Read());
        Assert.Equal(9_999_999_999_999L, totals.GetValue(0));
    }

    [Fact]
    public async Task ConcurrentWriters_BT_ST4_06B()
    {
        using var workspace = CreateWorkspace();
        var request = InvoiceRequest(workspace);
        var first = workspace.CreateInvoiceService();
        var second = workspace.CreateInvoiceService();
        workspace.PublishedEvents.Clear();

        var created = await Race(() => first.CreateInvoice(request), () => second.CreateInvoice(request));
        Assert.All(created, result => Assert.True(result.IsSuccess, result.Error?.Message));
        Assert.Equal(new[] { "INV-2026-001", "INV-2026-002" },
            created.Select(result => result.Data!.InvoiceNumber).Order(StringComparer.Ordinal));
        Assert.Equal(2, first.ListInvoices().Data!.Count);
        Assert.Equal(2, workspace.PublishedEvents.Count(e => e.EventType == DomainEventTypes.InvoiceRecordCreated));

        workspace.PublishedEvents.Clear();
        var id = created[0].Data!.Id;
        var payments = await Race(() => first.RecordPayment(id, Payment(1m)), () => second.RecordPayment(id, Payment(1m)));
        Assert.Equal(InvoiceStatus.Paid, Assert.Single(payments, result => result.IsSuccess).Data!.Status);
        Assert.Equal(ErrorCodes.InvalidStateTransition, Assert.Single(payments, result => !result.IsSuccess).Error?.ErrorCode);
        var stored = first.GetInvoiceById(id).Data!;
        Assert.Equal(InvoiceStatus.Paid, stored.Status);
        Assert.Equal(1m, stored.AmountPaid);
        Assert.Single(workspace.PublishedEvents, e => e.EventType == DomainEventTypes.InvoicePaymentRecorded);
    }

    [Theory]
    [InlineData("DROP INDEX UX_Invoices_InvoiceNumber;")]
    [InlineData("DROP INDEX UX_Invoices_InvoiceNumber; CREATE UNIQUE INDEX UX_Invoices_InvoiceNumber ON Invoices(Id);")]
    [InlineData("INSERT INTO Projects (ClientId, Title, CreatedAt) VALUES (999, 'Orphan', '2026-06-15T00:00:00Z');")]
    [InlineData("UPDATE Invoices SET ProjectId = (SELECT Id FROM Projects LIMIT 1);")]
    public void RestoreRejectsInvalidStagedData_BT_ST4_07_07B(string corruption)
    {
        using var workspace = CreateWorkspace();
        var invoice = workspace.CreateInvoiceService().CreateInvoice(InvoiceRequest(workspace)).Data!;
        Assert.True(workspace.CreateProjectService().CreateProject(new CreateProjectRequest
        {
            ClientId = CreateClient(workspace),
            Title = "Other client's project"
        }).IsSuccess);

        var studio = workspace.CreateStudioService();
        var backup = Path.Combine(workspace.RootDirectory, "invalid.sqlite");
        Assert.True(studio.ExportBackup(backup).IsSuccess);
        using (var copy = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = backup, Pooling = false, ForeignKeys = false
        }.ConnectionString))
        {
            copy.Open();
            using var command = copy.CreateCommand();
            command.CommandText = corruption;
            command.ExecuteNonQuery();
        }

        workspace.PublishedEvents.Clear();
        var liveBefore = File.ReadAllBytes(workspace.DatabasePath);
        var result = studio.RestoreDatabaseBackup(backup);
        Assert.Equal(liveBefore, File.ReadAllBytes(workspace.DatabasePath));
        Assert.Equal(ErrorCodes.InvalidBackupFile, result.Error?.ErrorCode);
        Assert.Equal(invoice.InvoiceNumber, workspace.CreateInvoiceService().GetInvoiceById(invoice.Id).Data!.InvoiceNumber);
        Assert.DoesNotContain(workspace.PublishedEvents, e => e.EventType == DomainEventTypes.StudioDatabaseRestored);
    }

    [Fact]
    public void OverdueBoundaryAndNewDay_BT_DAT_02_BT_ST4_08()
    {
        using var workspace = CreateWorkspace();
        var invoices = workspace.CreateInvoiceService();
        var request = InvoiceRequest(workspace);
        var unpaid = invoices.CreateInvoice(request).Data!;
        var second = invoices.CreateInvoice(request).Data!;
        var partial = invoices.RecordPayment(second.Id, Payment(0.01m)).Data!;
        Assert.False(unpaid.IsOverdue);
        Assert.False(partial.IsOverdue);
        Assert.Equal(0, invoices.RefreshOverdueStatuses().Data);

        workspace.DateProvider.Today = request.DueDate.AddDays(1);
        workspace.PublishedEvents.Clear();
        Assert.Equal(2, invoices.RefreshOverdueStatuses().Data);
        Assert.Equal(0, workspace.CreateInvoiceService().RefreshOverdueStatuses().Data);
        Assert.Equal(2, workspace.PublishedEvents.Count(e => e.EventType == DomainEventTypes.InvoiceStatusOverdueDetected));
        Assert.Equal(InvoiceStatus.Overdue, invoices.GetInvoiceById(unpaid.Id).Data!.Status);
        var reloaded = invoices.GetInvoiceById(second.Id).Data!;
        Assert.True(reloaded.IsOverdue);
        Assert.Equal(InvoiceStatus.Partial, reloaded.Status);

        workspace.DateProvider.Today = request.DueDate.AddDays(2);
        Assert.Equal(2, workspace.CreateInvoiceService().RefreshOverdueStatuses().Data);
        using var connection = workspace.ConnectionFactory.OpenReadOnlyConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT LastOverdueAlertDate FROM Invoices;";
        using var alerts = command.ExecuteReader();
        Assert.True(alerts.Read());
        Assert.Equal("2026-06-17", alerts.GetString(0));
        Assert.False(alerts.Read());
        Assert.Equal(0, invoices.RefreshOverdueStatuses().Data);
    }

    [Theory]
    [InlineData("", ValidationRuleCodes.Required)]
    [InlineData("A", ValidationRuleCodes.MinLength)]
    [InlineData("Jo", null)]
    public void FreshProfileAndOwnerBounds_BT_ST4_09(string owner, string? rule)
    {
        using var workspace = CreateWorkspace();
        var studio = workspace.CreateStudioService();
        var fresh = studio.GetProfile().Data!;
        Assert.Equal("", fresh.OwnerName);
        Assert.False(fresh.IsConfigured);
        var result = studio.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Boundary Studio",
            OwnerName = owner,
            CurrencySymbol = fresh.CurrencySymbol
        });
        AssertBoundary(result, "ownerName", rule);
        Assert.Equal(rule is null, studio.GetProfile().Data!.IsConfigured);
    }

    [Theory]
    [InlineData("a.png", null)]
    [InlineData("a.JPEG", null)]
    [InlineData("a.jpg", null)]
    [InlineData("a.gif", ValidationRuleCodes.Pattern)]
    [InlineData("a.exe", ValidationRuleCodes.Pattern)]
    public void ProfileLogoExtensions_BT_FMT_02(string filename, string? rule)
    {
        using var workspace = CreateWorkspace();
        var result = workspace.CreateStudioService().UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Boundary Studio",
            OwnerName = "Jo",
            CurrencySymbol = "PHP",
            LogoPath = Path.Combine(workspace.RootDirectory, filename)
        });
        AssertBoundary(result, "logoPath", rule);
    }

    [Theory]
    [InlineData("backup.db", null)]
    [InlineData("backup.SQLITE", null)]
    [InlineData("backup.txt", ValidationRuleCodes.Pattern)]
    public void RestoreExtensions_BT_FMT_03(string filename, string? rule)
    {
        using var workspace = CreateWorkspace();
        var studio = workspace.CreateStudioService();
        var backup = Path.Combine(workspace.RootDirectory, "backup.db");
        Assert.True(studio.ExportBackup(backup).IsSuccess);
        var candidate = Path.Combine(workspace.RootDirectory, filename);
        if (backup != candidate)
        {
            File.Copy(backup, candidate);
        }

        AssertBoundary(studio.RestoreDatabaseBackup(candidate), "sourceBackupPath", rule);
    }

    [Theory]
    [InlineData(63, 'a', "v1.0.0", "StudioBench-Setup-v1.0.0.exe", "sha256Checksum")]
    [InlineData(64, 'A', "v1.0.0", "StudioBench-Setup-v1.0.0.exe", "")]
    [InlineData(65, 'a', "v1.0.0", "StudioBench-Setup-v1.0.0.exe", "sha256Checksum")]
    [InlineData(64, 'g', "v1.0.0", "StudioBench-Setup-v1.0.0.exe", "sha256Checksum")]
    [InlineData(64, 'a', "1.0.0", "StudioBench-Setup-v1.0.0.exe", "releaseTag")]
    [InlineData(64, 'a', "v1.0", "StudioBench-Setup-v1.0.0.exe", "releaseTag")]
    [InlineData(64, 'a', "v1.0.0", "StudioBench-Setup-v1.0.exe", "installerFileName")]
    public void ManifestBounds_BT_FMT_04_05(int length, char digit, string tag, string installer, string field)
    {
        using var workspace = new TestWorkspace();
        var path = Path.Combine(workspace.RootDirectory, "release-manifest.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            appVersion = "1.0.0",
            installerFileName = installer,
            sha256Checksum = new string(digit, length),
            releaseTag = tag,
            installedAt = "2026-06-15T08:30:00Z"
        }));
        var result = new ReleaseManifestService(path).GetReleaseManifest();
        AssertBoundary(result, field, field.Length == 0 ? null : ValidationRuleCodes.Pattern);
    }

    [Fact]
    public void CsvSingleDayAndPlacementFailure_BT_DAT_03_04_BT_ST4_09B()
    {
        using var workspace = CreateWorkspace();
        var invoices = workspace.CreateInvoiceService();
        var invoice = invoices.CreateInvoice(InvoiceRequest(workspace)).Data!;
        var exporter = new ReportExportService(invoices, workspace.CreateClientService(),
            workspace.CreateProjectService(), workspace.EventBus, workspace.DateProvider, workspace.Logger);
        var output = Path.Combine(workspace.RootDirectory, "revenue.csv");
        var request = new ExportRevenueCsvRequest
        {
            FromDate = invoice.IssueDate,
            ToDate = invoice.IssueDate,
            OutputPath = output
        };
        Assert.Equal(1, exporter.ExportRevenueCsv(request).Data!.RowCount);
        var original = File.ReadAllBytes(output);
        workspace.PublishedEvents.Clear();
        using (File.Open(output, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Equal(ErrorCodes.StorageIo, exporter.ExportRevenueCsv(request).Error?.ErrorCode);
        }

        Assert.Equal(original, File.ReadAllBytes(output));
        Assert.DoesNotContain(workspace.PublishedEvents, e => e.EventType == DomainEventTypes.ReportRevenueCsvExported);
        Assert.Empty(Directory.GetFiles(workspace.RootDirectory, "*.tmp"));

        request.OutputPath = Path.Combine(workspace.RootDirectory, "empty.csv");
        request.ToDate = invoice.IssueDate.AddDays(-1);
        var invalid = exporter.ExportRevenueCsv(request).Error!;
        Assert.Equal(ErrorCodes.InvalidDateRange, invalid.ErrorCode);
        Assert.Equal(ValidationRuleCodes.DateOrder, Assert.Single(invalid.FieldErrors!).Rule);
        request.FromDate = request.ToDate;
        var empty = exporter.ExportRevenueCsv(request).Error!;
        Assert.Equal(ErrorCodes.EmptyExportDataset, empty.ErrorCode);
        Assert.Equal("EMPTY_DATASET", Assert.Single(empty.FieldErrors!).Rule);
        Assert.False(File.Exists(request.OutputPath));
    }

    [Fact]
    public void DefaultWriterTimeout_BT_ST4_06()
    {
        using var workspace = CreateWorkspace();
        var invoices = workspace.CreateInvoiceService();
        var request = InvoiceRequest(workspace);
        workspace.PublishedEvents.Clear();
        using (var holder = workspace.ConnectionFactory.OpenConnection())
        using (holder.BeginTransaction(deferred: false))
        {
            var start = Stopwatch.GetTimestamp();
            Assert.Equal(ErrorCodes.DatabaseLocked, invoices.CreateInvoice(request).Error?.ErrorCode);
            Assert.True(Stopwatch.GetElapsedTime(start) >= TimeSpan.FromSeconds(5));
        }

        Assert.Empty(invoices.ListInvoices().Data!);
        Assert.Empty(workspace.PublishedEvents);
        Assert.Contains("SQLite database locked", File.ReadAllText(workspace.LogPath), StringComparison.Ordinal);
    }

    [Fact]
    public void PostSwapVerificationFailureRestoresOriginal_BT_ST4_07()
    {
        using var workspace = CreateWorkspace();
        var studio = workspace.CreateStudioService();
        var backup = Path.Combine(workspace.RootDirectory, "snapshot.db");
        Assert.True(studio.ExportBackup(backup).IsSuccess);
        var originalClient = CreateClient(workspace);
        workspace.PublishedEvents.Clear();

        var result = studio.RestoreDatabaseBackup(backup, path =>
        {
            Assert.Equal(workspace.DatabasePath, path);
            using var connection = workspace.ConnectionFactory.OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Clients;";
            Assert.Equal(0L, command.ExecuteScalar());
            Assert.True(File.Exists(RestoreRecoveryGuard.GetMarkerPath(path)));
            return "Simulated post-swap integrity failure.";
        });

        Assert.Equal(ErrorCodes.StorageIo, result.Error?.ErrorCode);
        Assert.Equal(originalClient, Assert.Single(workspace.CreateClientService().ListClients().Data!).Id);
        Assert.False(File.Exists(RestoreRecoveryGuard.GetMarkerPath(workspace.DatabasePath)));
        Assert.Empty(Directory.GetFiles(workspace.RootDirectory, "*.tmp"));
        Assert.DoesNotContain(workspace.PublishedEvents, e => e.EventType == DomainEventTypes.StudioDatabaseRestored);
    }

    [Theory]
    [InlineData("=Cell", "'=Cell")]
    [InlineData("+Cell", "'+Cell")]
    [InlineData("-Cell", "'-Cell")]
    [InlineData("@Cell", "'@Cell")]
    [InlineData("\tCell", "'\tCell")]
    [InlineData("\rCell", "'\r\nCell")]
    public void CsvFormulaPrefixes_BT_ST4_05(string name, string escaped)
    {
        using var workspace = CreateWorkspace();
        var invoices = workspace.CreateInvoiceService();
        var request = InvoiceRequest(workspace);
        Assert.True(invoices.CreateInvoice(request).IsSuccess);
        using (var connection = workspace.ConnectionFactory.OpenConnection())
        using (var command = connection.CreateCommand())
        {
            // Use persisted data to exercise prefixes the form trims.
            command.CommandText = "UPDATE Clients SET FullName = $name WHERE Id = $id;";
            command.Parameters.AddWithValue("$name", name);
            command.Parameters.AddWithValue("$id", request.ClientId);
            command.ExecuteNonQuery();
        }

        var exporter = new ReportExportService(invoices, workspace.CreateClientService(),
            workspace.CreateProjectService(), workspace.EventBus, workspace.DateProvider, workspace.Logger);
        var output = Path.Combine(workspace.RootDirectory, "revenue.csv");
        var result = exporter.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = request.IssueDate,
            ToDate = request.IssueDate,
            OutputPath = output
        });
        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Contains($",\"{escaped}\",", File.ReadAllText(output), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(999999999, true)]
    [InlineData(1000000000, false)]
    public void SqliteProjectRateBounds_BT_NUM_01(int cents, bool accepted)
    {
        using var workspace = CreateWorkspace();
        var clientId = CreateClient(workspace);
        using var connection = workspace.ConnectionFactory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Projects (ClientId, Title, AgreedRate, CreatedAt)
            VALUES ($clientId, 'Rate boundary', $rate, '2026-06-15T00:00:00Z');
            """;
        command.Parameters.AddWithValue("$clientId", clientId);
        command.Parameters.AddWithValue("$rate", cents);
        if (accepted)
        {
            Assert.Equal(1, command.ExecuteNonQuery());
        }
        else
        {
            Assert.Equal(275, Assert.Throws<SqliteException>(() => command.ExecuteNonQuery()).SqliteExtendedErrorCode);
        }
    }

    private static async Task<T[]> Race<T>(Func<T> first, Func<T> second)
    {
        using var barrier = new Barrier(2);
        Task<T> Start(Func<T> action) => Task.Factory.StartNew(() =>
        {
            Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(10)), "Both writers must reach the barrier.");
            return action();
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        return await Task.WhenAll(Start(first), Start(second));
    }

    private static TestWorkspace CreateWorkspace()
    {
        var workspace = new TestWorkspace();
        var initialized = workspace.DatabaseInitializer.Initialize();
        if (!initialized.IsSuccess)
        {
            workspace.Dispose();
        }

        Assert.True(initialized.IsSuccess, initialized.Error?.Message);
        return workspace;
    }

    private static int CreateClient(TestWorkspace workspace) =>
        workspace.CreateClientService().CreateClient(new CreateClientRequest { FullName = "Boundary Client" }).Data!.Id;

    private static CreateInvoiceRequest InvoiceRequest(TestWorkspace workspace) => new()
    {
        ClientId = CreateClient(workspace),
        IssueDate = workspace.DateProvider.Today,
        DueDate = workspace.DateProvider.Today,
        Status = CreateInvoiceStatus.Unpaid,
        Items = [new InvoiceItemInput { Description = "Service", UnitPrice = 1m }]
    };

    private static RecordPaymentRequest Payment(decimal amount) => new()
    {
        AmountPaid = amount,
        PaymentDate = new DateOnly(2026, 6, 15),
        PaymentMethod = PaymentMethod.Cash
    };

    private static void AssertBoundary<T>(ServiceResult<T> result, string field, string? rule)
    {
        if (rule is null)
        {
            Assert.True(result.IsSuccess, result.Error?.Message);
            return;
        }

        Assert.Equal(ErrorCodes.ValidationFailed, result.Error?.ErrorCode);
        Assert.Contains(result.Error!.FieldErrors!, error => error.Field == field && error.Rule == rule);
    }
}
