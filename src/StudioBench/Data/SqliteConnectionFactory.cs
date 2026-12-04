using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace StudioBench.Data;

/// <summary>
/// Creates <see cref="SqliteConnection"/> instances with <c>PRAGMA foreign_keys = ON;</c>
/// and <c>PRAGMA busy_timeout = 5000;</c> enforced on every opened connection, plus cross-process locking.
/// </summary>
public sealed class SqliteConnectionFactory
{
    public const int DefaultBusyTimeoutMs = 5000;
    public const int DefaultCommandTimeoutSeconds = 5;

    public SqliteConnectionFactory(string? databasePath = null)
    {
        var defaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudioBench",
            "studio.db");

        DatabasePath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(databasePath) ? defaultPath : databasePath);
    }

    public string DatabasePath { get; }

    public SqliteConnection OpenConnection(bool createDirectory = true)
    {
        if (createDirectory)
        {
            var directory = Path.GetDirectoryName(DatabasePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
            DefaultTimeout = DefaultCommandTimeoutSeconds
        };

        var connection = new SqliteConnection(builder.ConnectionString);
        try
        {
            connection.Open();
            ApplyConnectionPragmas(connection);
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public SqliteConnection OpenReadOnlyConnection()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
            DefaultTimeout = DefaultCommandTimeoutSeconds
        };

        var connection = new SqliteConnection(builder.ConnectionString);
        try
        {
            connection.Open();
            ApplyConnectionPragmas(connection);
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public IDisposable AcquireWorkspaceLock()
    {
        var normalized = DatabasePath.ToUpperInvariant();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
        var mutexName = $@"Local\StudioBench_Ws_{hash[..24]}";
        var mutex = new Mutex(initiallyOwned: false, name: mutexName);
        var acquired = false;

        try
        {
            try
            {
                acquired = mutex.WaitOne(TimeSpan.FromMilliseconds(DefaultBusyTimeoutMs + 1000));
            }
            catch (AbandonedMutexException)
            {
                acquired = true;
            }

            if (!acquired)
            {
                throw new TimeoutException("Timed out waiting for StudioBench workspace mutex.");
            }

            return new MutexReleaser(mutex);
        }
        catch
        {
            if (acquired)
            {
                mutex.ReleaseMutex();
            }

            mutex.Dispose();
            throw;
        }
    }

    public bool ConflictsWithLiveDatabasePath(string candidatePath)
    {
        var resolvedCandidate = NormalizeCandidatePath(candidatePath);
        var resolvedLive = NormalizeCandidatePath(DatabasePath);

        if (string.Equals(resolvedCandidate, resolvedLive, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(resolvedCandidate, resolvedLive + "-wal", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(resolvedCandidate, resolvedLive + "-shm", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(resolvedCandidate, resolvedLive + "-journal", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Resolve OS links / reparse points when either path exists on disk.
        var realCandidate = ResolveFinalPathIfExists(resolvedCandidate);
        var realLive = ResolveFinalPathIfExists(resolvedLive);
        if (realCandidate is not null && realLive is not null &&
            string.Equals(realCandidate, realLive, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var candidateName = Path.GetFileName(resolvedCandidate);
        var liveName = Path.GetFileName(resolvedLive);
        if (realCandidate is not null)
        {
            foreach (var suffix in new[] { "-wal", "-shm", "-journal" })
            {
                var realCompanion = ResolveFinalPathIfExists(resolvedLive + suffix);
                if (realCompanion is not null &&
                    string.Equals(realCandidate, realCompanion, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        _ = candidateName;
        _ = liveName;
        return false;
    }

    internal static void ApplyConnectionPragmas(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandTimeout = DefaultCommandTimeoutSeconds;
        cmd.CommandText = $"PRAGMA foreign_keys = ON; PRAGMA busy_timeout = {DefaultBusyTimeoutMs};";
        cmd.ExecuteNonQuery();
    }

    private static string NormalizeCandidatePath(string path) =>
        Path.GetFullPath(path.Trim());

    private static string? ResolveFinalPathIfExists(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var info = new FileInfo(path);
        var target = info.ResolveLinkTarget(returnFinalTarget: true);
        return Path.GetFullPath(target?.FullName ?? info.FullName);
    }

    private sealed class MutexReleaser : IDisposable
    {
        private Mutex? _mutex;

        public MutexReleaser(Mutex mutex) => _mutex = mutex;

        public void Dispose()
        {
            var mutex = Interlocked.Exchange(ref _mutex, null);
            if (mutex is null)
            {
                return;
            }

            try
            {
                mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Ignore if already released on thread teardown.
            }
            finally
            {
                mutex.Dispose();
            }
        }
    }
}
