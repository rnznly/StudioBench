using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Models;
using Xunit;

namespace StudioBench.Tests;

public sealed class StudioServiceTests
{
    [Fact]
    public void GetProfile_FreshSeed_ReturnsUnconfiguredProfileWithNullOptionalFields()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        var studioService = ws.CreateStudioService();

        var result = studioService.GetProfile();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(1, result.Data!.Id);
        Assert.Equal("My Creative Studio", result.Data.StudioName);
        Assert.Equal(string.Empty, result.Data.OwnerName);
        Assert.False(result.Data.IsConfigured);
        Assert.Equal("₱", result.Data.CurrencySymbol);
        Assert.Null(result.Data.Email);
        Assert.Null(result.Data.Phone);
        Assert.Null(result.Data.LogoPath);
        Assert.Null(result.Data.PaymentInstructions);
    }

    [Fact]
    public void UpdateProfile_TrimsInputsNormalizesBlankOptionalFieldsAndPublishesEvent()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        ws.PublishedEvents.Clear();
        var studioService = ws.CreateStudioService();

        var update = studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "  Anastasya Creative  ",
            OwnerName = "  Reenznly Dev  ",
            Email = "   ",
            Phone = "\t  ",
            LogoPath = "  C:\\Assets\\mark.PNG  ",
            PaymentInstructions = "  GCash 0917-000-0000  ",
            CurrencySymbol = " ₱ "
        });

        Assert.True(update.IsSuccess);
        Assert.True(update.Data!.IsConfigured);
        Assert.Equal("Anastasya Creative", update.Data.StudioName);
        Assert.Equal("Reenznly Dev", update.Data.OwnerName);
        Assert.Null(update.Data.Email);
        Assert.Null(update.Data.Phone);
        Assert.Equal(@"C:\Assets\mark.PNG", update.Data.LogoPath);
        Assert.Equal("GCash 0917-000-0000", update.Data.PaymentInstructions);
        Assert.Equal("₱", update.Data.CurrencySymbol);

        Assert.Single(ws.PublishedEvents);
        var evt = ws.PublishedEvents[0];
        Assert.Equal(DomainEventTypes.StudioProfileUpdated, evt.EventType);
        Assert.Equal("Anastasya Creative", evt.Payload["studioName"]);
        Assert.Equal("Reenznly Dev", evt.Payload["ownerName"]);
        Assert.Equal("₱", evt.Payload["currencySymbol"]);
        Assert.Equal(@"C:\Assets\mark.PNG", evt.Payload["logoPath"]);
    }

    [Fact]
    public void UpdateProfile_InvalidFields_ReturnsValidationErrorsWithCanonicalRuleCodes()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        ws.PublishedEvents.Clear();
        var studioService = ws.CreateStudioService();

        var result = studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "   ",
            OwnerName = "A",
            Email = "not-an-email",
            Phone = "abc#123",
            LogoPath = "C:\\bad.gif",
            CurrencySymbol = "TOOLONG"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, result.Error!.ErrorCode);
        Assert.Empty(ws.PublishedEvents);

        var rulesByField = result.Error.FieldErrors!.ToDictionary(e => e.Field, e => e.Rule);
        Assert.Equal(ValidationRuleCodes.Required, rulesByField["studioName"]);
        Assert.Equal(ValidationRuleCodes.MinLength, rulesByField["ownerName"]);
        Assert.Equal(ValidationRuleCodes.MaxLength, rulesByField["currencySymbol"]);
        Assert.Equal(ValidationRuleCodes.Pattern, rulesByField["email"]);
        Assert.Equal(ValidationRuleCodes.Pattern, rulesByField["phone"]);
        Assert.Equal(ValidationRuleCodes.Pattern, rulesByField["logoPath"]);
    }

    [Fact]
    public void UpdateProfile_CurrencySymbolLocksAfterFirstProjectOrInvoice_WhileOtherProfileEditsSucceed()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();

        // Fresh workspace allows currency change.
        var initialChange = studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Studio One",
            OwnerName = "Sam Hambunan",
            CurrencySymbol = "USD"
        });
        Assert.True(initialChange.IsSuccess);
        Assert.Equal("USD", initialChange.Data!.CurrencySymbol);

        var client = clientService.CreateClient(new CreateClientRequest { FullName = "Acme Corp" });
        Assert.True(client.IsSuccess);

        // Insert a project directly to trigger CurrencyLocked == 1.
        using (var conn = ws.ConnectionFactory.OpenConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                INSERT INTO Projects (ClientId, Title, Status, AgreedRate, CreatedAt)
                VALUES (@cid, 'Brand Kit', 'InProgress', 150000, '2026-06-15T08:30:00Z');";
            cmd.Parameters.AddWithValue("@cid", client.Data!.Id);
            cmd.ExecuteNonQuery();
        }

        ws.PublishedEvents.Clear();

        // Changing currency after project exists returns 409 and emits zero events.
        var lockedAttempt = studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Studio One Updated",
            OwnerName = "Sam Hambunan",
            CurrencySymbol = "EUR"
        });
        Assert.False(lockedAttempt.IsSuccess);
        Assert.Equal(ErrorCodes.InvalidStateTransition, lockedAttempt.Error!.ErrorCode);
        Assert.Empty(ws.PublishedEvents);

        // Ordinary edit keeping the same currency succeeds and emits studio.profile.updated.
        var sameCurrencyEdit = studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Studio One Updated",
            OwnerName = "Sam Hambunan",
            Email = "hello@studio.ph",
            CurrencySymbol = "USD"
        });
        Assert.True(sameCurrencyEdit.IsSuccess);
        Assert.Equal("Studio One Updated", sameCurrencyEdit.Data!.StudioName);
        Assert.Single(ws.PublishedEvents);
        Assert.Equal(DomainEventTypes.StudioProfileUpdated, ws.PublishedEvents[0].EventType);
    }

    [Fact]
    public void UpdateProfile_CurrencySymbolLocksAfterFirstInvoice_Returns409WithoutEmittingEvent()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        var studioService = ws.CreateStudioService();
        var client = ws.CreateClientService().CreateClient(new CreateClientRequest { FullName = "Invoice Client" }).Data!;

        using (var conn = ws.ConnectionFactory.OpenConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                INSERT INTO Invoices (ClientId, InvoiceNumber, IssueDate, DueDate, Status, TotalAmount, CurrencySymbol, IssuedPresentationJson)
                VALUES (@cid, 'INV-2026-001', '2026-06-01', '2026-06-15', 'Draft', 5000, '₱', NULL);";
            cmd.Parameters.AddWithValue("@cid", client.Id);
            cmd.ExecuteNonQuery();
        }

        ws.PublishedEvents.Clear();
        var locked = studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "My Creative Studio",
            OwnerName = "Reenznly",
            CurrencySymbol = "USD"
        });

        Assert.False(locked.IsSuccess);
        Assert.Equal(ErrorCodes.InvalidStateTransition, locked.Error!.ErrorCode);
        Assert.Empty(ws.PublishedEvents);
    }

    [Fact]
    public void ExportBackup_RejectsInvalidAndLivePaths_AndWritesRestorableSqliteBackup()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        var studioService = ws.CreateStudioService();
        ws.PublishedEvents.Clear();

        // Invalid extension.
        var badExt = studioService.ExportBackup(Path.Combine(ws.RootDirectory, "backup.txt"));
        Assert.False(badExt.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, badExt.Error!.ErrorCode);
        Assert.Equal(ValidationRuleCodes.Pattern, badExt.Error.FieldErrors![0].Rule);

        // Live database and companion WAL/SHM conflicts.
        Assert.Equal(ErrorCodes.ValidationFailed, studioService.ExportBackup(ws.DatabasePath).Error!.ErrorCode);
        Assert.Equal(ErrorCodes.ValidationFailed, studioService.ExportBackup($"{ws.DatabasePath}-wal").Error!.ErrorCode);
        Assert.Equal(ErrorCodes.ValidationFailed, studioService.ExportBackup($"{ws.DatabasePath}-shm").Error!.ErrorCode);
        var backupFile = Path.Combine(ws.RootDirectory, "backups", "studio-copy.sqlite");

        var backupResult = studioService.ExportBackup(backupFile);

        Assert.True(backupResult.IsSuccess);
        Assert.NotNull(backupResult.Data);
        Assert.Equal(Path.GetFullPath(backupFile), backupResult.Data!.OutputPath);
        Assert.True(backupResult.Data.BytesWritten > 0);
        Assert.Null(backupResult.Data.RowCount);
        Assert.True(File.Exists(backupFile));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(backupFile)!, ".studiobench-backup-*"));

        Assert.Single(ws.PublishedEvents);
        var evt = ws.PublishedEvents[0];
        Assert.Equal(DomainEventTypes.StudioBackupCreated, evt.EventType);
        Assert.Equal(8, evt.Payload["tableCount"]);

        var cs = new SqliteConnectionStringBuilder { DataSource = backupFile, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ConnectionString;
        using var conn = new SqliteConnection(cs);
        conn.Open();
        using var verCmd = conn.CreateCommand();
        verCmd.CommandText = "PRAGMA user_version;";
        Assert.Equal(1L, verCmd.ExecuteScalar());
    }

    [Theory]
    [InlineData("user@.com")]
    [InlineData("user@example.")]
    [InlineData("user@a..b.com")]
    [InlineData(".user@example.com")]
    [InlineData("user..name@example.com")]
    public void UpdateProfile_RejectsMalformedEmailDotPlacements(string badEmail)
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        var studioService = ws.CreateStudioService();

        var result = studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Studio One",
            OwnerName = "Sam Hambunan",
            Email = badEmail,
            CurrencySymbol = "₱"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, result.Error!.ErrorCode);
        Assert.Contains(
            result.Error.FieldErrors!,
            e => e.Field == "email" && e.Rule == ValidationRuleCodes.Pattern);
    }

    [Fact]
    public void ExportBackup_BlocksWindowsHardLinkAliasesToLiveDatabaseAndWal()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        var studioService = ws.CreateStudioService();
        var liveHashBefore = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(ws.DatabasePath)));

        var dbAliasPath = Path.Combine(ws.RootDirectory, "hardlink-alias.db");
        Assert.True(CreateHardLink(dbAliasPath, ws.DatabasePath, nint.Zero));

        var dbAliasResult = studioService.ExportBackup(dbAliasPath);
        Assert.False(dbAliasResult.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, dbAliasResult.Error!.ErrorCode);
        Assert.Equal(ValidationRuleCodes.Pattern, dbAliasResult.Error.FieldErrors![0].Rule);

        var walPath = $"{ws.DatabasePath}-wal";
        File.WriteAllBytes(walPath, [0x01, 0x02, 0x03]);
        var walAliasPath = Path.Combine(ws.RootDirectory, "wal-alias.db");
        Assert.True(CreateHardLink(walAliasPath, walPath, nint.Zero));

        var walAliasResult = studioService.ExportBackup(walAliasPath);
        Assert.False(walAliasResult.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, walAliasResult.Error!.ErrorCode);
        Assert.Equal(ValidationRuleCodes.Pattern, walAliasResult.Error.FieldErrors![0].Rule);

        Assert.Equal(liveHashBefore, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(ws.DatabasePath))));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLink(
        string lpFileName,
        string lpExistingFileName,
        nint lpSecurityAttributes);
}
