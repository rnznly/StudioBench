using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Services;

/// <summary>
/// Minimal Phase 2 Slice A (P2A) bootstrap and scaffold verification service.
/// </summary>
public sealed class AppBootstrapService : IAppBootstrapService
{
    private const string DefaultContractVersion = "1.0.3-stage1";
    private const string DefaultTargetFramework = "net8.0-windows";

    private readonly string _localDataDirectory;
    private readonly string _baseDirectory;
    private readonly bool _isEventBusRegistered;
    private readonly bool _isP2BBackendWired;

    public AppBootstrapService(
        string? localDataDirectory = null,
        string? baseDirectory = null,
        bool isEventBusRegistered = false,
        bool isP2BBackendWired = false,
        IEventBus? eventBus = null)
    {
        _localDataDirectory = string.IsNullOrWhiteSpace(localDataDirectory)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "StudioBench")
            : localDataDirectory;

        _baseDirectory = string.IsNullOrWhiteSpace(baseDirectory)
            ? AppContext.BaseDirectory
            : baseDirectory;

        _isEventBusRegistered = isEventBusRegistered || eventBus is not null;
        _isP2BBackendWired = isP2BBackendWired;
    }

    public ServiceResult<BootstrapRuntimeInfo> GetRuntimeInfo()
    {
        var schemaSqlPath = Path.Combine(_baseDirectory, "Data", "schema.sql");
        var fontsDirectory = Path.Combine(_baseDirectory, "Assets", "Fonts");

        var info = new BootstrapRuntimeInfo
        {
            AppName = "StudioBench",
            ContractVersion = DefaultContractVersion,
            TargetFramework = DefaultTargetFramework,
            DatabasePath = Path.Combine(_localDataDirectory, "studio.db"),
            LogPath = Path.Combine(_localDataDirectory, "app.log"),
            UiPrefsPath = Path.Combine(_localDataDirectory, "ui-prefs.json"),
            SchemaSqlPresent = File.Exists(schemaSqlPath),
            FontsDirectoryReady = Directory.Exists(fontsDirectory),
            IsP2BBackendWired = _isP2BBackendWired
        };

        return ServiceResult<BootstrapRuntimeInfo>.Ok(info);
    }

    public ServiceResult<ScaffoldCheckResult> VerifyScaffold()
    {
        bool dataDirectoryReady;
        bool loggerWritable;

        try
        {
            Directory.CreateDirectory(_localDataDirectory);
            var logPath = Path.Combine(_localDataDirectory, "app.log");
            using var logStream = new FileStream(logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            dataDirectoryReady = true;
            loggerWritable = logStream.CanWrite;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DirectoryNotFoundException)
        {
            return ServiceResult<ScaffoldCheckResult>.Fail(
                ErrorCodes.StorageIo,
                "Local application data directory or log file is not writable.");
        }

        var schemaSqlPath = Path.Combine(_baseDirectory, "Data", "schema.sql");
        var schemaSqlCopied = File.Exists(schemaSqlPath);
        var passed = dataDirectoryReady && schemaSqlCopied && loggerWritable;

        var notes = new List<string>
        {
            $"Data directory writable: {_localDataDirectory}",
            schemaSqlCopied
                ? $"Found Data/schema.sql at {schemaSqlPath}."
                : $"Missing Data/schema.sql at {schemaSqlPath}.",
            _isEventBusRegistered
                ? "IEventBus implementation registered."
                : "IEventBus registration deferred to P2B (InMemoryEventBus).",
            _isP2BBackendWired
                ? "P2B embedded SQLite backend wired."
                : "P2B embedded SQLite backend not yet wired (P2A scaffold mode)."
        };

        var result = new ScaffoldCheckResult
        {
            Passed = passed,
            DataDirectoryReady = dataDirectoryReady,
            SchemaSqlCopied = schemaSqlCopied,
            EventBusRegistered = _isEventBusRegistered,
            LoggerWritable = loggerWritable,
            CheckedAt = DateTimeOffset.UtcNow,
            Notes = notes
        };

        return ServiceResult<ScaffoldCheckResult>.Ok(result);
    }
}
