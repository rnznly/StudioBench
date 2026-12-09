using System.Data;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.Win32.SafeHandles;

namespace StudioBench.Data;

/// <summary>
/// Creates <see cref="SqliteConnection"/> instances with <c>PRAGMA foreign_keys = ON;</c>
/// and <c>PRAGMA busy_timeout = 5000;</c> enforced on every opened connection, plus cross-process locking.
/// </summary>
public sealed class SqliteConnectionFactory
{
    public const int DefaultBusyTimeoutMs = 5000;
    public const int DefaultCommandTimeoutSeconds = 5;

    private readonly Func<string> _databasePathProvider;
    private readonly int _busyTimeoutMs;
    private readonly int _commandTimeoutSeconds;

    public SqliteConnectionFactory(string? databasePath = null)
        : this(databasePath, DefaultBusyTimeoutMs, DefaultCommandTimeoutSeconds)
    {
    }

    internal SqliteConnectionFactory(string? databasePath, int busyTimeoutMs, int commandTimeoutSeconds)
    {
        var defaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudioBench",
            "studio.db");

        var resolvedPath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(databasePath) ? defaultPath : databasePath);
        _databasePathProvider = () => resolvedPath;
        _busyTimeoutMs = Math.Max(1, busyTimeoutMs);
        _commandTimeoutSeconds = Math.Max(1, commandTimeoutSeconds);
    }

    internal SqliteConnectionFactory(
        Func<string> databasePathProvider,
        int busyTimeoutMs = DefaultBusyTimeoutMs,
        int commandTimeoutSeconds = DefaultCommandTimeoutSeconds)
    {
        _databasePathProvider = databasePathProvider ?? throw new ArgumentNullException(nameof(databasePathProvider));
        _busyTimeoutMs = Math.Max(1, busyTimeoutMs);
        _commandTimeoutSeconds = Math.Max(1, commandTimeoutSeconds);
    }

    public string DatabasePath => Path.GetFullPath(_databasePathProvider());

    public static string GetDefaultDemoDatabasePath() =>
        Path.GetFullPath(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudioBench",
            "demo.db"));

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
            DefaultTimeout = _commandTimeoutSeconds
        };

        var connection = new SqliteConnection(builder.ConnectionString);
        try
        {
            connection.Open();
            ApplyConnectionPragmas(connection, _busyTimeoutMs, _commandTimeoutSeconds);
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
            DefaultTimeout = _commandTimeoutSeconds
        };

        var connection = new SqliteConnection(builder.ConnectionString);
        try
        {
            connection.Open();
            ApplyConnectionPragmas(connection, _busyTimeoutMs, _commandTimeoutSeconds);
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

        // Resolve OS links / reparse points and NTFS hard links when paths exist on disk.
        var realCandidate = ResolveFinalPathIfExists(resolvedCandidate);
        var realLive = ResolveFinalPathIfExists(resolvedLive);
        if (realCandidate is not null && realLive is not null &&
            string.Equals(realCandidate, realLive, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var candidateId = TryGetFileIdentity(resolvedCandidate);
        if (candidateId is not null)
        {
            var liveId = TryGetFileIdentity(resolvedLive);
            if (liveId is not null && candidateId.Value == liveId.Value)
            {
                return true;
            }
        }

        foreach (var suffix in new[] { "-wal", "-shm", "-journal" })
        {
            var companionPath = resolvedLive + suffix;
            var realCompanion = ResolveFinalPathIfExists(companionPath);
            if (realCandidate is not null && realCompanion is not null &&
                string.Equals(realCandidate, realCompanion, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (candidateId is not null)
            {
                var companionId = TryGetFileIdentity(companionPath);
                if (companionId is not null && candidateId.Value == companionId.Value)
                {
                    return true;
                }
            }
        }

        return false;
    }

    internal static SqliteTransaction BeginImmediateTransaction(SqliteConnection connection) =>
        connection.BeginTransaction(IsolationLevel.Serializable, deferred: false);

    internal static bool IsBusyOrLocked(SqliteException ex) =>
        ex.SqliteErrorCode is 5 or 6;

    internal static void ApplyConnectionPragmas(
        SqliteConnection connection,
        int busyTimeoutMs = DefaultBusyTimeoutMs,
        int commandTimeoutSeconds = DefaultCommandTimeoutSeconds)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandTimeout = commandTimeoutSeconds;
        cmd.CommandText = $"PRAGMA foreign_keys = ON; PRAGMA busy_timeout = {busyTimeoutMs};";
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

    private static (uint VolumeSerialNumber, ulong FileIndex)? TryGetFileIdentity(string path)
    {
        if (!OperatingSystem.IsWindows() || !File.Exists(path))
        {
            return null;
        }

        try
        {
            using var handle = File.OpenHandle(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);

            if (!GetFileInformationByHandle(handle, out var info))
            {
                return null;
            }

            var fileIndex = ((ulong)info.FileIndexHigh << 32) | info.FileIndexLow;
            return (info.VolumeSerialNumber, fileIndex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeFileTime
    {
        public uint LowDateTime;
        public uint HighDateTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ByHandleFileInformation
    {
        public uint FileAttributes;
        public NativeFileTime CreationTime;
        public NativeFileTime LastAccessTime;
        public NativeFileTime LastWriteTime;
        public uint VolumeSerialNumber;
        public uint FileSizeHigh;
        public uint FileSizeLow;
        public uint NumberOfLinks;
        public uint FileIndexHigh;
        public uint FileIndexLow;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(
        SafeFileHandle hFile,
        out ByHandleFileInformation lpFileInformation);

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
