using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;
using Xunit;

namespace StudioBench.Tests;

public sealed class DatabaseInitializerTests
{
    [Fact]
    public void Initialize_FreshDatabase_CreatesSchemaSeedAndMigrationAndEmitsFirstLaunchEvent()
    {
        using var ws = new TestWorkspace();

        var result = ws.DatabaseInitializer.Initialize();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(ws.DatabasePath, result.Data!.DatabasePath);
        Assert.Equal(1, result.Data.SchemaVersion);
        Assert.Equal(8, result.Data.TableCount);
        Assert.True(result.Data.IsFirstLaunch);
        Assert.True(result.Data.ForeignKeysEnabled);

        Assert.Single(ws.PublishedEvents);
        var evt = ws.PublishedEvents[0];
        Assert.Equal(DomainEventTypes.SystemDatabaseInitialized, evt.EventType);
        Assert.Equal("4.0", evt.SchemaVersion);
        Assert.Equal(DomainEventSources.DatabaseInitializer, evt.Source);
        Assert.Equal(true, evt.Payload["isFirstLaunch"]);
        Assert.Equal(8, evt.Payload["tableCount"]);
        Assert.Equal(1, evt.Payload["schemaVersion"]);
        Assert.Equal(true, evt.Payload["foreignKeysEnabled"]);

        using var conn = ws.ConnectionFactory.OpenConnection();
        using var migCmd = conn.CreateCommand();
        migCmd.CommandText = "SELECT Version, Name, AppliedAt, Checksum FROM SchemaMigrations;";
        using var reader = migCmd.ExecuteReader();
        Assert.True(reader.Read());
        Assert.Equal(1, reader.GetInt32(0));
        Assert.Equal("001_InitialSchema", reader.GetString(1));
        Assert.Equal("2026-06-15T08:30:00Z", reader.GetString(2));
        Assert.Matches("^[a-f0-9]{64}$", reader.GetString(3));
        Assert.False(reader.Read());

        // Subsequent launch verifies layout cleanly and returns isFirstLaunch == false.
        ws.PublishedEvents.Clear();
        var second = ws.DatabaseInitializer.Initialize();
        Assert.True(second.IsSuccess);
        Assert.False(second.Data!.IsFirstLaunch);
        Assert.Single(ws.PublishedEvents);
        Assert.Equal(false, ws.PublishedEvents[0].Payload["isFirstLaunch"]);
    }

    [Fact]
    public void OpenConnection_AlwaysEnforcesForeignKeys()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        using var conn = ws.ConnectionFactory.OpenConnection();
        using var fkCmd = conn.CreateCommand();
        fkCmd.CommandText = "PRAGMA foreign_keys;";
        Assert.Equal(1L, fkCmd.ExecuteScalar());

        using var badInsert = conn.CreateCommand();
        badInsert.CommandText =
            "INSERT INTO Projects (ClientId, Title, CreatedAt) VALUES (9999, 'Orphan Project', '2026-06-15T00:00:00Z');";
        Assert.Throws<SqliteException>(() => badInsert.ExecuteNonQuery());
    }

    [Fact]
    public void Initialize_RefusesNonEmptyUnversionedDatabase_WithoutModifyingBytesOrEmittingEvent()
    {
        using var ws = new TestWorkspace();
        CreateCustomSqliteFile(
            ws.DatabasePath,
            "CREATE TABLE LegacyClients (Id INTEGER PRIMARY KEY, Name TEXT); INSERT INTO LegacyClients VALUES (1, 'Keep Me');");
        var hashBefore = FileSha256(ws.DatabasePath);

        var result = ws.DatabaseInitializer.Initialize();

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.StorageIo, result.Error!.ErrorCode);
        Assert.Empty(ws.PublishedEvents);
        Assert.Equal(hashBefore, FileSha256(ws.DatabasePath));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(99)]
    public void Initialize_RefusesNewerDatabaseVersion_WithoutModifyingBytesOrEmittingEvent(int version)
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        using (var connection = ws.ConnectionFactory.OpenConnection())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = $"PRAGMA user_version = {version};";
            command.ExecuteNonQuery();
        }

        ws.PublishedEvents.Clear();
        var hashBefore = FileSha256(ws.DatabasePath);

        var result = ws.DatabaseInitializer.Initialize();

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.StorageIo, result.Error!.ErrorCode);
        Assert.Empty(ws.PublishedEvents);
        Assert.Equal(hashBefore, FileSha256(ws.DatabasePath));
    }

    [Fact]
    public void Initialize_RefusesUnrecognizedVersion1Layout_WhenIndexOrTriggerMissing()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        ws.PublishedEvents.Clear();

        using (var conn = ws.ConnectionFactory.OpenConnection())
        {
            using var dropCmd = conn.CreateCommand();
            dropCmd.CommandText = "DROP INDEX UX_Invoices_InvoiceNumber;";
            dropCmd.ExecuteNonQuery();
        }

        var hashBefore = FileSha256(ws.DatabasePath);
        var result = ws.DatabaseInitializer.Initialize();

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.StorageIo, result.Error!.ErrorCode);
        Assert.Empty(ws.PublishedEvents);
        Assert.Equal(hashBefore, FileSha256(ws.DatabasePath));
    }

    [Fact]
    public void Initialize_RefusesCorruptNonSqliteFile_WithoutModifyingBytes()
    {
        using var ws = new TestWorkspace();
        File.WriteAllText(ws.DatabasePath, "definitely not a sqlite database");
        var hashBefore = FileSha256(ws.DatabasePath);

        var result = ws.DatabaseInitializer.Initialize();

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.StorageIo, result.Error!.ErrorCode);
        Assert.Empty(ws.PublishedEvents);
        Assert.Equal(hashBefore, FileSha256(ws.DatabasePath));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Initialize_RecoversInterruptedRestoreMarker_BeforeOpeningDatabase(bool swapStarted)
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        // Persist the marker and interrupt restore on either side of the file replacement.
        var clientService = ws.CreateClientService();
        Assert.True(clientService.CreateClient(new CreateClientRequest { FullName = "Restored Original" }).IsSuccess);

        var rollbackPath = Path.Combine(ws.RootDirectory, "live.rollback.tmp");
        var stagedPath = Path.Combine(ws.RootDirectory, "stage.tmp");
        File.WriteAllText(stagedPath, "Unverified replacement");
        var original = new FileInfo(ws.DatabasePath);


        var markerPath = RestoreRecoveryGuard.GetMarkerPath(ws.DatabasePath);
        File.WriteAllText(
            markerPath,
            JsonSerializer.Serialize(new RestoreRecoveryGuard.RestoreRecoveryMarker
            {
                OriginalLivePath = ws.DatabasePath,
                OriginalLength = original.Length,
                OriginalLastWriteUtc = original.LastWriteTimeUtc,
                StagedPath = stagedPath,
                RollbackBackupPath = rollbackPath,
                Completed = false
            }));

        if (swapStarted)
        {
            File.Replace(stagedPath, ws.DatabasePath, rollbackPath);
        }

        ws.PublishedEvents.Clear();
        var reinit = ws.DatabaseInitializer.Initialize();

        Assert.True(reinit.IsSuccess);
        Assert.False(File.Exists(markerPath));
        Assert.False(File.Exists(rollbackPath));
        Assert.False(File.Exists(stagedPath));

        var clients = clientService.ListClients();
        Assert.True(clients.IsSuccess);
        Assert.Single(clients.Data!);
        Assert.Equal("Restored Original", clients.Data![0].FullName);
    }

    [Fact]
    public void MoneyConverter_EnforcesIntegerCentPrecisionAndBounds()
    {
        Assert.Equal(9999999999999L, MoneyConverter.ToCents(99999999999.99m));
        Assert.Equal(1L, MoneyConverter.ToCents(0.01m));
        Assert.Equal(99999999999.99m, MoneyConverter.FromCents(9999999999999L));

        Assert.Throws<ArgumentOutOfRangeException>(() => MoneyConverter.ToCents(12.345m));
        Assert.Throws<ArgumentOutOfRangeException>(() => MoneyConverter.ToCents(-0.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() => MoneyConverter.ToCents(100000000000.00m));
    }

    [Fact]
    public void PackagedSchema_EnforcesIntegerCentColumnsAndTriggersInSqlite()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        using var conn = ws.ConnectionFactory.OpenConnection();
        using (var clientCmd = conn.CreateCommand())
        {
            clientCmd.CommandText = "INSERT INTO Clients (FullName, CreatedAt) VALUES ('Trigger Client', '2026-06-15T00:00:00Z');";
            clientCmd.ExecuteNonQuery();
        }

        // Integer-cent CHECK rejects real/floating values in Projects.AgreedRate and Payments.AmountPaid.
        using (var realRateCmd = conn.CreateCommand())
        {
            realRateCmd.CommandText = "INSERT INTO Projects (ClientId, Title, AgreedRate, CreatedAt) VALUES (1, 'Bad', 12.5, '2026-06-15T00:00:00Z');";
            Assert.Throws<SqliteException>(() => realRateCmd.ExecuteNonQuery());
        }

        // Inserting and deleting a project leaves CurrencyLocked = 1 via TR_Projects_LockCurrency + TR_StudioProfile_RetainCurrency.
        using (var projCmd = conn.CreateCommand())
        {
            projCmd.CommandText = "INSERT INTO Projects (ClientId, Title, AgreedRate, CreatedAt) VALUES (1, 'Ok', 1000, '2026-06-15T00:00:00Z'); DELETE FROM Projects;";
            projCmd.ExecuteNonQuery();
        }

        using (var lockCmd = conn.CreateCommand())
        {
            lockCmd.CommandText = "UPDATE StudioProfile SET CurrencySymbol = 'EUR' WHERE Id = 1;";
            Assert.Throws<SqliteException>(() => lockCmd.ExecuteNonQuery());
        }

        // TR_Invoices_RetainPresentation prevents mutating IssuedPresentationJson once set.
        using (var invCmd = conn.CreateCommand())
        {
            invCmd.CommandText = @"
                INSERT INTO Invoices (ClientId, InvoiceNumber, IssueDate, DueDate, Status, TotalAmount, CurrencySymbol, IssuedPresentationJson)
                VALUES (1, 'INV-2026-001', '2026-06-01', '2026-06-15', 'Unpaid', 100, '₱', '{""studioName"":""S1""}');";
            invCmd.ExecuteNonQuery();
        }

        using (var tamperCmd = conn.CreateCommand())
        {
            tamperCmd.CommandText = "UPDATE Invoices SET IssuedPresentationJson = '{\"studioName\":\"Tampered\"}' WHERE Id = 1;";
            Assert.Throws<SqliteException>(() => tamperCmd.ExecuteNonQuery());
        }
    }

    [Theory]
    [InlineData(63, 'a')]
    [InlineData(64, '0')]
    [InlineData(65, 'a')]
    [InlineData(64, 'g')]
    public void Initialize_RefusesAlteredSchemaMigrationChecksum_WithoutModifyingBytesOrEmittingEvent(int length, char digit)
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        ws.PublishedEvents.Clear();

        using (var conn = ws.ConnectionFactory.OpenConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE SchemaMigrations SET Checksum = @bad WHERE Version = 1;";
            cmd.Parameters.AddWithValue("@bad", new string(digit, length));
            cmd.ExecuteNonQuery();
        }

        var hashBefore = FileSha256(ws.DatabasePath);
        var result = ws.DatabaseInitializer.Initialize();

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.StorageIo, result.Error!.ErrorCode);
        Assert.Empty(ws.PublishedEvents);
        Assert.Equal(hashBefore, FileSha256(ws.DatabasePath));
    }

    [Fact]
    public void Initialize_RefusesUnexpectedViewInVersion1Database_WithoutModifyingBytesOrEmittingEvent()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        ws.PublishedEvents.Clear();

        using (var conn = ws.ConnectionFactory.OpenConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "CREATE VIEW ExtraView AS SELECT 1 AS Value;";
            cmd.ExecuteNonQuery();
        }

        var hashBefore = FileSha256(ws.DatabasePath);
        var result = ws.DatabaseInitializer.Initialize();

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCodes.StorageIo, result.Error!.ErrorCode);
        Assert.Empty(ws.PublishedEvents);
        Assert.Equal(hashBefore, FileSha256(ws.DatabasePath));
    }

    [Fact]
    public void Initialize_InterruptedRestoreRecoveryRemainsRepeatableAcrossSecondInterruption()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        var clientService = ws.CreateClientService();
        Assert.True(clientService.CreateClient(new CreateClientRequest { FullName = "Repeat Safe" }).IsSuccess);

        var rollbackPath = Path.Combine(ws.RootDirectory, "live.rollback.repeat.tmp");
        File.Copy(ws.DatabasePath, rollbackPath);
        var expectedHash = FileSha256(rollbackPath);

        // Simulate first interrupted replace.
        File.WriteAllText(ws.DatabasePath, "first-interruption-garbage");
        var markerPath = RestoreRecoveryGuard.GetMarkerPath(ws.DatabasePath);
        File.WriteAllText(
            markerPath,
            JsonSerializer.Serialize(new RestoreRecoveryGuard.RestoreRecoveryMarker
            {
                RollbackBackupPath = rollbackPath,
                Completed = false
            }));

        var firstRecovery = RestoreRecoveryGuard.RecoverInterruptedRestoreIfPresent(ws.DatabasePath);
        Assert.True(firstRecovery.Ok);
        Assert.Equal(expectedHash, FileSha256(ws.DatabasePath));

        // Simulate crash right after replacing live DB before marker cleanup / second interruption with rollback intact.
        File.Copy(ws.DatabasePath, rollbackPath, overwrite: true);
        File.WriteAllText(ws.DatabasePath, "second-interruption-garbage");
        File.WriteAllText(
            markerPath,
            JsonSerializer.Serialize(new RestoreRecoveryGuard.RestoreRecoveryMarker
            {
                RollbackBackupPath = rollbackPath,
                Completed = false
            }));

        var reinit = ws.DatabaseInitializer.Initialize();
        Assert.True(reinit.IsSuccess);
        Assert.Equal(expectedHash, FileSha256(ws.DatabasePath));
        Assert.False(File.Exists(markerPath));
        Assert.False(File.Exists(rollbackPath));
    }

    [Fact]
    public void Initialize_ReleasesWorkspaceMutexBeforePublishingInitializedEvent()
    {
        using var ws = new TestWorkspace();
        var backgroundLockAcquired = false;

        using var sub = ws.EventBus.Subscribe(DomainEventTypes.SystemDatabaseInitialized, _ =>
        {
            backgroundLockAcquired = Task.Run(() =>
            {
                using var bgLock = ws.ConnectionFactory.AcquireWorkspaceLock();
                return bgLock is not null;
            }).Wait(TimeSpan.FromSeconds(2));
        });

        var result = ws.DatabaseInitializer.Initialize();

        Assert.True(result.IsSuccess);
        Assert.True(backgroundLockAcquired);
    }

    private static void CreateCustomSqliteFile(string path, string sql)
    {
        var cs = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ConnectionString;

        using var conn = new SqliteConnection(cs);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static string FileSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
