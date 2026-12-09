using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Services;

public sealed class AppDiagnosticsService : IAppDiagnosticsService
{
    private readonly IDatabaseHealthService _databaseHealthService;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;
    private readonly string _logFilePath;

    public AppDiagnosticsService(
        IDatabaseHealthService databaseHealthService,
        IEventBus eventBus,
        IDateProvider? dateProvider = null,
        IAppLogger? logger = null,
        string? logFilePath = null)
    {
        _databaseHealthService = databaseHealthService ??
            throw new ArgumentNullException(nameof(databaseHealthService));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? new SystemDateProvider();
        _logger = logger;
        _logFilePath = Path.GetFullPath(string.IsNullOrWhiteSpace(logFilePath)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "StudioBench",
                "app.log")
            : logFilePath);
    }

    public ServiceResult<AppVersionInfo> GetAppVersionInfo()
    {
        var health = _databaseHealthService.GetSystemHealth();
        if (!health.IsSuccess)
        {
            return ServiceResult<AppVersionInfo>.Fail(health.Error!);
        }
        var healthData = health.Data!;

        return ServiceResult<AppVersionInfo>.Ok(CreateAppVersionInfo(healthData));
    }

    private static AppVersionInfo CreateAppVersionInfo(SystemHealth healthData)
    {
        var assembly = typeof(AppDiagnosticsService).Assembly;
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;
        var version = string.IsNullOrWhiteSpace(informationalVersion)
            ? assembly.GetName().Version?.ToString(3) ?? "0.0.0"
            : informationalVersion.Split('+', 2)[0];

        return new AppVersionInfo
        {
            AppName = "StudioBench",
            AppVersion = version,
            RuntimeTarget = RuntimeInformation.RuntimeIdentifier,
            DeploymentMode = AppContext.GetData("IsSelfContained") is true ||
                             File.Exists(Path.Combine(AppContext.BaseDirectory, "coreclr.dll"))
                ? "self-contained"
                : "framework-dependent",
            SchemaVersion = Math.Max(1, healthData.SchemaVersion),
            DatabasePath = AppLogger.SanitizeText(healthData.DatabasePath)
        };
    }

    public ServiceResult<ExportResult> ExportDiagnosticsBundle(ExportDiagnosticsBundleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.OutputPath))
        {
            return InvalidOutputPath();
        }

        string outputPath;
        try
        {
            outputPath = Path.GetFullPath(request.OutputPath);
            if (Path.GetExtension(outputPath).ToLowerInvariant() is not (".txt" or ".log" or ".zip"))
            {
                return InvalidOutputPath();
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return InvalidOutputPath();
        }

        var health = _databaseHealthService.GetSystemHealth();
        if (!health.IsSuccess)
        {
            return ServiceResult<ExportResult>.Fail(health.Error!);
        }
        var healthData = health.Data!;

        var includesAppLog = File.Exists(_logFilePath);
        var healthText = BuildHealthReport(healthData, CreateAppVersionInfo(healthData));
        var temporaryPath = Path.Combine(
            Path.GetDirectoryName(outputPath)!,
            $".{Path.GetFileName(outputPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            if (string.Equals(Path.GetExtension(outputPath), ".zip", StringComparison.OrdinalIgnoreCase))
            {
                using var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
                WriteEntry(archive, "health.json", healthText);
                if (includesAppLog)
                {
                    WriteEntry(archive, "app.log", AppLogger.SanitizeText(File.ReadAllText(_logFilePath)));
                }
            }
            else
            {
                var logText = includesAppLog
                    ? AppLogger.SanitizeText(File.ReadAllText(_logFilePath))
                    : "No application log file is available.";
                File.WriteAllText(
                    temporaryPath,
                    healthText + Environment.NewLine + Environment.NewLine + "=== app.log ===" +
                    Environment.NewLine + logText,
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }

            var bytesWritten = new FileInfo(temporaryPath).Length;
            File.Move(temporaryPath, outputPath, overwrite: true);

            var export = new ExportResult
            {
                OutputPath = outputPath,
                BytesWritten = bytesWritten
            };
            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.SystemDiagnosticsExported,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.AppLogger,
                Payload = new Dictionary<string, object?>
                {
                    ["outputPath"] = AppLogger.SanitizeText(outputPath),
                    ["bytesWritten"] = bytesWritten,
                    ["includesAppLog"] = includesAppLog,
                    ["schemaVersion"] = Math.Max(1, healthData.SchemaVersion),
                    ["format"] = Path.GetExtension(outputPath).TrimStart('.').ToLowerInvariant()
                }
            });
            return ServiceResult<ExportResult>.Ok(export);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _logger?.LogError("Unable to export local diagnostics.", ex);
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.StorageIo,
                "Unable to write diagnostics export.");
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
            catch
            {
                _logger?.LogWarning("Unable to remove temporary diagnostics export file.");
            }
        }
    }

    private static string BuildHealthReport(SystemHealth health, AppVersionInfo appVersion) =>
        JsonSerializer.Serialize(new
        {
            appName = appVersion.AppName,
            appVersion = appVersion.AppVersion,
            runtimeTarget = appVersion.RuntimeTarget,
            deploymentMode = appVersion.DeploymentMode,
            status = health.Status.ToString(),
            databasePath = AppLogger.SanitizeText(health.DatabasePath),
            schemaVersion = Math.Max(1, health.SchemaVersion),
            foreignKeysEnabled = health.ForeignKeysEnabled,
            tableCount = health.TableCount
        }, new JsonSerializerOptions { WriteIndented = true });

    private static void WriteEntry(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.Write(content);
    }

    private static ServiceResult<ExportResult> InvalidOutputPath() =>
        ServiceResult<ExportResult>.Fail(
            ErrorCodes.ValidationFailed,
            "Diagnostics output path must use .txt, .log, or .zip.",
            [new FieldError
            {
                Field = "outputPath",
                Rule = "PATTERN",
                Message = "Choose a .txt, .log, or .zip file."
            }]);
}
