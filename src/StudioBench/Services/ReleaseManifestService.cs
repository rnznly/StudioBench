using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Services;

/// <summary>
/// Reads and validates the install-time <c>release-manifest.json</c> artifact written by Inno Setup.
/// </summary>
public sealed partial class ReleaseManifestService : IReleaseManifestService
{
    private readonly string _manifestPath;
    private readonly IAppLogger? _logger;

    public ReleaseManifestService(string? manifestPath = null, IAppLogger? logger = null)
    {
        _manifestPath = Path.GetFullPath(
            string.IsNullOrWhiteSpace(manifestPath)
                ? Path.Combine(AppContext.BaseDirectory, "release-manifest.json")
                : manifestPath);
        _logger = logger;
    }

    public ServiceResult<ReleaseManifest> GetReleaseManifest()
    {
        if (!File.Exists(_manifestPath))
        {
            return ServiceResult<ReleaseManifest>.Fail(
                ErrorCodes.NotFound,
                "Install-time release manifest was not found.");
        }

        string rawJson;
        try
        {
            rawJson = File.ReadAllText(_manifestPath, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger?.LogError("Unable to read install-time release manifest.", ex);
            return ServiceResult<ReleaseManifest>.Fail(
                ErrorCodes.StorageIo,
                "Unable to read release manifest file.");
        }

        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return InvalidManifest("Release manifest root must be a JSON object.",
                [
                    new FieldError { Field = "releaseManifest", Rule = "REQUIRED", Message = "Invalid JSON object." }
                ]);
            }

            var root = doc.RootElement;
            var fieldErrors = new List<FieldError>();

            var appVersion = ReadRequiredPattern(root, "appVersion", AppVersionRegex(), "SemVer (e.g. 1.0.0)", fieldErrors);
            var installerFileName = ReadRequiredPattern(root, "installerFileName", InstallerFileNameRegex(), "StudioBench-Setup-vX.Y.Z.exe", fieldErrors);
            var sha256Checksum = ReadRequiredPattern(root, "sha256Checksum", Sha256Regex(), "64-character hex SHA-256 checksum", fieldErrors);
            var releaseTag = ReadRequiredPattern(root, "releaseTag", ReleaseTagRegex(), "vX.Y.Z release tag", fieldErrors);
            var installedAt = ReadRequiredTimestamp(root, "installedAt", fieldErrors);

            if (fieldErrors.Count > 0)
            {
                return InvalidManifest("Release manifest failed validation.", fieldErrors);
            }

            return ServiceResult<ReleaseManifest>.Ok(new ReleaseManifest
            {
                AppVersion = appVersion,
                InstallerFileName = installerFileName,
                Sha256Checksum = sha256Checksum,
                ReleaseTag = releaseTag,
                InstalledAt = installedAt
            });
        }
        catch (JsonException ex)
        {
            _logger?.LogError("Invalid JSON syntax in release manifest.", ex);
            return InvalidManifest("Release manifest JSON is malformed.",
            [
                new FieldError { Field = "releaseManifest", Rule = "REQUIRED", Message = "Malformed JSON manifest." }
            ]);
        }
    }

    private static string ReadRequiredPattern(
        JsonElement root,
        string propertyName,
        Regex regex,
        string formatDescription,
        List<FieldError> fieldErrors)
    {
        if (!TryGetPropertyCaseInsensitive(root, propertyName, out var element) ||
            element.ValueKind != JsonValueKind.String)
        {
            fieldErrors.Add(new FieldError
            {
                Field = propertyName,
                Rule = "REQUIRED",
                Message = $"{propertyName} is required."
            });
            return string.Empty;
        }

        var value = (element.GetString() ?? string.Empty).Trim();
        if (value.Length == 0)
        {
            fieldErrors.Add(new FieldError
            {
                Field = propertyName,
                Rule = "REQUIRED",
                Message = $"{propertyName} cannot be blank."
            });
            return string.Empty;
        }

        if (!regex.IsMatch(value))
        {
            fieldErrors.Add(new FieldError
            {
                Field = propertyName,
                Rule = "PATTERN",
                Message = $"{propertyName} must match {formatDescription}."
            });
            return string.Empty;
        }

        return value;
    }

    private static DateTimeOffset ReadRequiredTimestamp(
        JsonElement root,
        string propertyName,
        List<FieldError> fieldErrors)
    {
        if (!TryGetPropertyCaseInsensitive(root, propertyName, out var element) ||
            element.ValueKind != JsonValueKind.String)
        {
            fieldErrors.Add(new FieldError
            {
                Field = propertyName,
                Rule = "REQUIRED",
                Message = $"{propertyName} is required."
            });
            return default;
        }

        var raw = (element.GetString() ?? string.Empty).Trim();
        if (raw.Length == 0)
        {
            fieldErrors.Add(new FieldError
            {
                Field = propertyName,
                Rule = "REQUIRED",
                Message = $"{propertyName} cannot be blank."
            });
            return default;
        }

        if (!Iso8601DateTimeRegex().IsMatch(raw) ||
            !DateTimeOffset.TryParse(
                raw,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            fieldErrors.Add(new FieldError
            {
                Field = propertyName,
                Rule = "PATTERN",
                Message = $"{propertyName} must be a valid ISO-8601 UTC date-time (e.g. 2026-12-09T08:00:00Z)."
            });
            return default;
        }

        return parsed;
    }

    private static bool TryGetPropertyCaseInsensitive(JsonElement root, string name, out JsonElement value)
    {
        foreach (var prop in root.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static ServiceResult<ReleaseManifest> InvalidManifest(string message, IReadOnlyList<FieldError> errors) =>
        ServiceResult<ReleaseManifest>.Fail(ErrorCodes.ValidationFailed, message, errors);

    [GeneratedRegex(@"^\d+\.\d+\.\d+$")]
    private static partial Regex AppVersionRegex();

    [GeneratedRegex(@"^StudioBench-Setup-v\d+\.\d+\.\d+\.exe$")]
    private static partial Regex InstallerFileNameRegex();

    [GeneratedRegex(@"^[a-fA-F0-9]{64}$")]
    private static partial Regex Sha256Regex();

    [GeneratedRegex(@"^v\d+\.\d+\.\d+$")]
    private static partial Regex ReleaseTagRegex();

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})$")]
    private static partial Regex Iso8601DateTimeRegex();
}
