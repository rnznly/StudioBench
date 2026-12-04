using System.Text.Json;

namespace StudioBench.Data;

/// <summary>
/// Startup safeguard that resolves any durable interrupted-restore marker under the workspace lock
/// before <see cref="DatabaseInitializer"/> inspects or initializes the database.
/// </summary>
internal static class RestoreRecoveryGuard
{
    internal sealed class RestoreRecoveryMarker
    {
        public string? StagedPath { get; set; }
        public string? RollbackBackupPath { get; set; }
        public string? OriginalLivePath { get; set; }
        public long? OriginalLength { get; set; }
        public DateTimeOffset? OriginalLastWriteUtc { get; set; }
        public bool Completed { get; set; }
    }

    public static string GetMarkerPath(string databasePath) =>
        $"{databasePath}.restore-in-progress.json";

    public static (bool Ok, string? ErrorMessage) RecoverInterruptedRestoreIfPresent(string databasePath)
    {
        var markerPath = GetMarkerPath(databasePath);
        if (!File.Exists(markerPath))
        {
            return (true, null);
        }

        RestoreRecoveryMarker? marker;
        try
        {
            var json = File.ReadAllText(markerPath);
            marker = JsonSerializer.Deserialize<RestoreRecoveryMarker>(json);
        }
        catch
        {
            return (false, "Interrupted restore marker is unreadable. Recovery files have been retained.");
        }

        if (marker is null)
        {
            return (false, "Interrupted restore marker is invalid. Recovery files have been retained.");
        }

        if (marker.Completed)
        {
            TryDeleteFile(marker.StagedPath);
            TryDeleteFile(marker.RollbackBackupPath);
            File.Delete(markerPath);
            return (true, null);
        }

        try
        {
            // When rollback backup exists and completion was never confirmed, always recover original DB.
            // Copy to a unique same-volume temp file and keep RollbackBackupPath until the marker is deleted
            // so recovery can be repeated safely if interrupted a second time.
            if (!string.IsNullOrWhiteSpace(marker.RollbackBackupPath) &&
                File.Exists(marker.RollbackBackupPath))
            {
                var fullDatabasePath = Path.GetFullPath(databasePath);
                var liveDirectory = Path.GetDirectoryName(fullDatabasePath) ?? Directory.GetCurrentDirectory();
                Directory.CreateDirectory(liveDirectory);
                var tempRecovery = Path.Combine(
                    liveDirectory,
                    $".studiobench-recover-{Guid.NewGuid():N}.tmp");

                try
                {
                    using (var src = new FileStream(
                        marker.RollbackBackupPath,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.Read))
                    using (var dst = new FileStream(
                        tempRecovery,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None))
                    {
                        src.CopyTo(dst);
                        dst.Flush(flushToDisk: true);
                    }

                    File.Move(tempRecovery, fullDatabasePath, overwrite: true);
                }
                finally
                {
                    TryDeleteFile(tempRecovery);
                }

                TryDeleteFile($"{fullDatabasePath}-wal");
                TryDeleteFile($"{fullDatabasePath}-shm");
                File.Delete(markerPath);
                TryDeleteFile(marker.RollbackBackupPath);
                TryDeleteFile(marker.StagedPath);
                return (true, null);
            }

            // No rollback backup exists: only treat replacement as never started when live file matches recorded original.
            if (!string.IsNullOrWhiteSpace(marker.OriginalLivePath) &&
                string.Equals(Path.GetFullPath(marker.OriginalLivePath), Path.GetFullPath(databasePath), StringComparison.OrdinalIgnoreCase) &&
                File.Exists(databasePath) &&
                marker.OriginalLength.HasValue &&
                marker.OriginalLastWriteUtc.HasValue)
            {
                var info = new FileInfo(databasePath);
                if (info.Length == marker.OriginalLength.Value &&
                    info.LastWriteTimeUtc == marker.OriginalLastWriteUtc.Value)
                {
                    TryDeleteFile(marker.StagedPath);
                    File.Delete(markerPath);
                    return (true, null);
                }
            }

            return (false, "Interrupted restore recovery could not verify the original database. Recovery files have been retained.");
        }
        catch
        {
            return (false, "Failed to recover interrupted database restore. Recovery files have been retained.");
        }
    }

    private static void TryDeleteFile(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
