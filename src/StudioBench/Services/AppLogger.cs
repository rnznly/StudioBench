using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using StudioBench.Contracts;

namespace StudioBench.Services;

/// <summary>
/// Thread-safe local diagnostic file logger writing sanitized entries to <c>app.log</c>.
/// </summary>
public sealed partial class AppLogger : IAppLogger
{
    private readonly string _logFilePath;
    private readonly IDateProvider _dateProvider;
    private readonly object _sync = new();

    public AppLogger(string? logFilePath = null, IDateProvider? dateProvider = null)
    {
        var defaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudioBench",
            "app.log");

        _logFilePath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(logFilePath) ? defaultPath : logFilePath);
        _dateProvider = dateProvider ?? new SystemDateProvider();
    }

    public string LogFilePath => _logFilePath;

    public void LogInfo(string message) => WriteEntry("INFO", message, null);

    public void LogWarning(string message) => WriteEntry("WARN", message, null);

    public void LogError(string message, Exception? exception = null) => WriteEntry("ERROR", message, exception);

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
