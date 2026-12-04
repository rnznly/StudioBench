using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Services;

/// <summary>
/// Thread-safe local diagnostic file logger writing sanitized entries to <c>app.log</c>
/// and optionally publishing non-recursive <c>system.error.logged</c> operational events.
/// </summary>
public sealed partial class AppLogger : IAppLogger
{
    [ThreadStatic]
    private static bool _isPublishingErrorEvent;

    private readonly string _logFilePath;
    private readonly IDateProvider _dateProvider;
    private readonly object _sync = new();
    private IEventBus? _eventBus;

    public AppLogger(string? logFilePath = null, IDateProvider? dateProvider = null, IEventBus? eventBus = null)
    {
        var defaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudioBench",
            "app.log");

        _logFilePath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(logFilePath) ? defaultPath : logFilePath);
        _dateProvider = dateProvider ?? new SystemDateProvider();
        _eventBus = eventBus;
    }

    public string LogFilePath => _logFilePath;

    public void AttachEventBus(IEventBus eventBus) =>
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));

    public void LogInfo(string message) => WriteEntry("INFO", message, null);

    public void LogWarning(string message) => WriteEntry("WARN", message, null);

    public void LogError(string message, Exception? exception = null)
    {
        var sanitizedMessage = SanitizeText(message);
        WriteEntry("ERROR", sanitizedMessage, exception);
        PublishSystemErrorLogged(sanitizedMessage, exception);
    }

    private void PublishSystemErrorLogged(string sanitizedMessage, Exception? exception)
    {
        var bus = _eventBus;
        if (bus is null || _isPublishingErrorEvent)
        {
            return;
        }

        _isPublishingErrorEvent = true;
        try
        {
            bus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.SystemErrorLogged,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.AppLogger,
                Payload = new Dictionary<string, object?>
                {
                    ["logPath"] = _logFilePath,
                    ["operation"] = "AppLogger.LogError",
                    ["message"] = string.IsNullOrWhiteSpace(sanitizedMessage) ? "Unexpected runtime error." : sanitizedMessage,
                    ["exceptionType"] = exception?.GetType().Name ?? "ApplicationError",
                    ["errorCode"] = null
                }
            });
        }
        catch
        {
            // Prevent recursive logging loops if an event handler throws.
        }
        finally
        {
            _isPublishingErrorEvent = false;
        }
    }

    internal static string SanitizeText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var sanitized = text;
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(userProfile))
        {
            sanitized = sanitized.Replace(userProfile, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrEmpty(localAppData))
        {
            sanitized = sanitized.Replace(localAppData, "%LocalAppData%", StringComparison.OrdinalIgnoreCase);
        }

        return WindowsUsersPathRegex().Replace(sanitized, @"C:\Users\<redacted>");
    }

    private void WriteEntry(string level, string message, Exception? exception)
    {
        var timestamp = _dateProvider.UtcNow.ToUniversalTime()
            .ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        var sb = new StringBuilder();
        sb.Append('[').Append(timestamp).Append("] [").Append(level).Append("] ")
          .AppendLine(SanitizeText(message));

        if (exception is not null)
        {
            sb.Append("  Exception: ")
              .Append(exception.GetType().Name)
              .Append(": ")
              .AppendLine(SanitizeText(exception.Message));
        }

        lock (_sync)
        {
            try
            {
                var directory = Path.GetDirectoryName(_logFilePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.AppendAllText(_logFilePath, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // Logging must never crash persistence or error handlers.
            }
        }
    }

    [GeneratedRegex(@"[A-Za-z]:\\Users\\[^\\\r\n]+", RegexOptions.IgnoreCase)]
    private static partial Regex WindowsUsersPathRegex();
}
