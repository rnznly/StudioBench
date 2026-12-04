using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.Services;
using Xunit;

namespace StudioBench.Tests;

public sealed class RestoreAndHealthTests
{
    [Fact]
    public void DatabaseHealthAndRestore_SwapsValidBackup_RejectsCorruptCandidates_AndEmitsEvent()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();
        var healthService = ws.CreateDatabaseHealthService();

        var health = healthService.GetSystemHealth();
        Assert.True(health.IsSuccess);
        Assert.Equal(SystemHealthStatus.Healthy, health.Data!.Status);
        Assert.Equal(8, health.Data.TableCount);
        Assert.Equal(1, health.Data.SchemaVersion);
        Assert.True(health.Data.ForeignKeysEnabled);

        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Original Before Backup",
            OwnerName = "Owner One",
            CurrencySymbol = "₱"
        }).IsSuccess);
        Assert.True(clientService.CreateClient(new CreateClientRequest { FullName = "Client To Restore" }).IsSuccess);

        var backupPath = Path.Combine(ws.RootDirectory, "snapshot.db");
        Assert.True(studioService.ExportBackup(backupPath).IsSuccess);

        // Mutate live database after backup.
        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Live Mutated Name",
            OwnerName = "Owner One",
            CurrencySymbol = "₱"
        }).IsSuccess);
        Assert.True(clientService.CreateClient(new CreateClientRequest { FullName = "Extra Client" }).IsSuccess);
        Assert.Equal(2, clientService.ListClients().Data!.Count);

        // Self-restore must fail cleanly with ERR_VALIDATION_FAILED.
        var selfRestore = studioService.RestoreDatabaseBackup(ws.DatabasePath);
        Assert.Equal(ErrorCodes.ValidationFailed, selfRestore.Error!.ErrorCode);

        // Corrupt/non-SQLite file must fail pre-swap with ERR_INVALID_BACKUP_FILE leaving live DB untouched.
        var corruptBackup = Path.Combine(ws.RootDirectory, "corrupt.db");
        File.WriteAllText(corruptBackup, "not-a-sqlite-file");
        var corruptResult = studioService.RestoreDatabaseBackup(corruptBackup);
        Assert.Equal(ErrorCodes.InvalidBackupFile, corruptResult.Error!.ErrorCode);
        Assert.Equal("Live Mutated Name", studioService.GetProfile().Data!.StudioName);

        // Foreign unrecognizable SQLite schema (wrong user_version = 0) rejected cleanly pre-swap.
        var foreignDb = Path.Combine(ws.RootDirectory, "foreign.db");
        using (var foreignConn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = foreignDb, Pooling = false }.ConnectionString))
        {
            foreignConn.Open();
            using var cmd = foreignConn.CreateCommand();
            cmd.CommandText = "CREATE TABLE Notes (Id INTEGER PRIMARY KEY, Body TEXT);";
            cmd.ExecuteNonQuery();
        }
        var foreignResult = studioService.RestoreDatabaseBackup(foreignDb);
        Assert.Equal(ErrorCodes.InvalidBackupFile, foreignResult.Error!.ErrorCode);
        Assert.Equal(2, clientService.ListClients().Data!.Count);

        // Valid backup restore swaps atomically, restores snapshot state, cleans staging files, and emits studio.database.restored.
        ws.PublishedEvents.Clear();
        var restoreResult = studioService.RestoreDatabaseBackup(backupPath);
        Assert.True(restoreResult.IsSuccess);
        Assert.Equal(SystemHealthStatus.Healthy, restoreResult.Data!.Status);
        Assert.Equal(8, restoreResult.Data.TableCount);
        Assert.Equal("Original Before Backup", studioService.GetProfile().Data!.StudioName);
        Assert.Single(clientService.ListClients().Data!);
        Assert.Empty(Directory.GetFiles(ws.RootDirectory, ".studiobench-*"));
        Assert.False(File.Exists($"{ws.DatabasePath}.restore-in-progress.json"));

        Assert.Single(ws.PublishedEvents);
        Assert.Equal(DomainEventTypes.StudioDatabaseRestored, ws.PublishedEvents[0].EventType);
    }

    [Fact]
    public void AppLogger_WithAttachedEventBus_EmitsSystemErrorLoggedWithoutRecursingOnSubscriberFailure()
    {
        using var ws = new TestWorkspace();
        ws.Logger.AttachEventBus(ws.EventBus);

        var invocationCount = 0;
        using var throwingHandler = ws.EventBus.Subscribe(DomainEventTypes.SystemErrorLogged, _ =>
        {
            invocationCount++;
            throw new InvalidOperationException("Subscriber failure inside error handler");
        });

        ws.Logger.LogError("Simulated I/O error", new IOException(@"C:\Users\alice\secret.db failed"));

        Assert.Equal(1, invocationCount);
        var logContent = File.ReadAllText(ws.LogPath);
        Assert.Contains("Simulated I/O error", logContent, StringComparison.Ordinal);
        Assert.Contains(@"C:\Users\<redacted>", logContent, StringComparison.Ordinal);
    }
}
