using System.Text.Json;
using System.Text.Json.Serialization;
using StudioBench.Contracts;

namespace StudioBench.UI;

/// <summary>
/// Persists user interface preferences (such as <see cref="ThemeMode"/>) to <c>%LocalAppData%\StudioBench\ui-prefs.json</c>.
/// </summary>
public sealed class UiPrefsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _prefsPath;
    private readonly IAppLogger? _logger;

    public UiPrefsStore(string? prefsPath = null, IAppLogger? logger = null)
    {
        var defaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudioBench",
            "ui-prefs.json");

        _prefsPath = Path.GetFullPath(string.IsNullOrWhiteSpace(prefsPath) ? defaultPath : prefsPath);
        _logger = logger;
    }

    public string PrefsPath => _prefsPath;

    public ThemeMode LoadThemeMode()
    {
        try
        {
            if (!File.Exists(_prefsPath))
            {
                return ThemeMode.System;
            }

            var json = File.ReadAllText(_prefsPath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return ThemeMode.System;
            }

            var doc = JsonSerializer.Deserialize<UiPrefsPayload>(json, JsonOptions);
            if (doc is null || !Enum.IsDefined(doc.ThemeMode))
            {
                _logger?.LogWarning("ui-prefs.json contained an unrecognized themeMode; defaulting to System.");
                return ThemeMode.System;
            }

            return doc.ThemeMode;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            _logger?.LogWarning("Unable to read ui-prefs.json cleanly; defaulting themeMode to System.");
            return ThemeMode.System;
        }
    }

    public bool TrySaveThemeMode(ThemeMode mode)
    {
        var resolvedMode = Enum.IsDefined(mode) ? mode : ThemeMode.System;

        try
        {
            var directory = Path.GetDirectoryName(_prefsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(new UiPrefsPayload { ThemeMode = resolvedMode }, JsonOptions);
            var tempPath = Path.Combine(
                directory ?? Path.GetTempPath(),
                $".ui-prefs-{Guid.NewGuid():N}.tmp");

            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _prefsPath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _logger?.LogError("Failed to persist ui-prefs.json.", ex);
            return false;
        }
    }

    private sealed class UiPrefsPayload
    {
        public ThemeMode ThemeMode { get; set; } = ThemeMode.System;
    }
}
