using System.Net.Mail;
using System.Text.RegularExpressions;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;

namespace StudioBench.Services.Validation;

/// <summary>
/// Canonical Stage 1 / P2B field validators mapping constraint violations to
/// <see cref="ErrorCodes.ValidationFailed"/> and <see cref="ValidationRuleCodes"/>.
/// </summary>
public static partial class P2BValidators
{
    public static IReadOnlyList<FieldError> ValidateProfileUpdate(UpdateStudioProfileRequest sanitized)
    {
        ArgumentNullException.ThrowIfNull(sanitized);

        var errors = new List<FieldError>();

        ValidateRequiredLength(errors, "studioName", sanitized.StudioName, 2, 100, "Studio name");
        ValidateRequiredLength(errors, "ownerName", sanitized.OwnerName, 2, 100, "Owner name");
        ValidateRequiredLength(errors, "currencySymbol", sanitized.CurrencySymbol, 1, 5, "Currency symbol");
        ValidateOptionalEmail(errors, "email", sanitized.Email, 150);
        ValidateOptionalPhone(errors, "phone", sanitized.Phone, 30);
        ValidateOptionalLogoPath(errors, "logoPath", sanitized.LogoPath);
        ValidateOptionalMaxLength(errors, "paymentInstructions", sanitized.PaymentInstructions, 500, "Payment instructions");

        return errors;
    }

    public static IReadOnlyList<FieldError> ValidateClientRequest(CreateClientRequest sanitized)
    {
        ArgumentNullException.ThrowIfNull(sanitized);

        var errors = new List<FieldError>();

        ValidateRequiredLength(errors, "fullName", sanitized.FullName, 2, 100, "Client full name");
        ValidateOptionalMaxLength(errors, "companyName", sanitized.CompanyName, 120, "Company name");
        ValidateOptionalEmail(errors, "email", sanitized.Email, 150);
        ValidateOptionalPhone(errors, "phone", sanitized.Phone, 30);
        ValidateOptionalMaxLength(errors, "notes", sanitized.Notes, 1000, "Notes");

        return errors;
    }

    public static IReadOnlyList<FieldError> ValidateBackupPath(
        string? rawPath,
        SqliteConnectionFactory connectionFactory,
        out string fullDestinationPath) =>
        ValidateDatabaseFilePath(
            rawPath,
            "destinationPath",
            "Backup destination path",
            connectionFactory,
            out fullDestinationPath);

    public static IReadOnlyList<FieldError> ValidateRestorePath(
        string? rawPath,
        SqliteConnectionFactory connectionFactory,
        out string fullSourcePath) =>
        ValidateDatabaseFilePath(
            rawPath,
            "sourceBackupPath",
            "Restore backup path",
            connectionFactory,
            out fullSourcePath);

    private static IReadOnlyList<FieldError> ValidateDatabaseFilePath(
        string? rawPath,
        string fieldName,
        string displayName,
        SqliteConnectionFactory connectionFactory,
        out string fullPath)
    {
        fullPath = string.Empty;
        var errors = new List<FieldError>();
        var trimmed = InputSanitizer.TrimRequired(rawPath);

        if (trimmed.Length == 0)
        {
            errors.Add(new FieldError
            {
                Field = fieldName,
                Rule = ValidationRuleCodes.Required,
                Message = $"{displayName} is required."
            });
            return errors;
        }

        if (!BackupExtensionRegex().IsMatch(trimmed))
        {
            errors.Add(new FieldError
            {
                Field = fieldName,
                Rule = ValidationRuleCodes.Pattern,
                Message = "Database file path must end with .db or .sqlite."
            });
            return errors;
        }

        try
        {
            var resolved = Path.GetFullPath(trimmed);
            if (connectionFactory.ConflictsWithLiveDatabasePath(resolved))
            {
                errors.Add(new FieldError
                {
                    Field = fieldName,
                    Rule = ValidationRuleCodes.Pattern,
                    Message = $"{displayName} cannot resolve to the active studio database."
                });
                return errors;
            }

            fullPath = resolved;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            errors.Add(new FieldError
            {
                Field = fieldName,
                Rule = ValidationRuleCodes.Pattern,
                Message = $"{displayName} is not a valid local file path."
            });
        }

        return errors;
    }

    internal static void ValidateRequiredLength(
        List<FieldError> errors,
        string field,
        string value,
        int minLength,
        int maxLength,
        string displayName)
    {
        if (value.Length == 0)
        {
            errors.Add(new FieldError
            {
                Field = field,
                Rule = ValidationRuleCodes.Required,
                Message = $"{displayName} is required."
            });
            return;
        }

        if (value.Length < minLength)
        {
            errors.Add(new FieldError
            {
                Field = field,
                Rule = ValidationRuleCodes.MinLength,
                Message = $"{displayName} must be at least {minLength} characters."
            });
            return;
        }

        if (value.Length > maxLength)
        {
            errors.Add(new FieldError
            {
                Field = field,
                Rule = ValidationRuleCodes.MaxLength,
                Message = $"{displayName} must not exceed {maxLength} characters."
            });
        }
    }

    internal static void ValidateOptionalMaxLength(
        List<FieldError> errors,
        string field,
        string? value,
        int maxLength,
        string displayName)
    {
        if (value is not null && value.Length > maxLength)
        {
            errors.Add(new FieldError
            {
                Field = field,
                Rule = ValidationRuleCodes.MaxLength,
                Message = $"{displayName} must not exceed {maxLength} characters."
            });
        }
    }

    private static void ValidateOptionalEmail(
        List<FieldError> errors,
        string field,
        string? value,
        int maxLength)
    {
        if (value is null)
        {
            return;
        }

        if (value.Length > maxLength)
        {
            errors.Add(new FieldError
            {
                Field = field,
                Rule = ValidationRuleCodes.MaxLength,
                Message = $"Email must not exceed {maxLength} characters."
            });
            return;
        }

        if (value.Any(char.IsWhiteSpace) ||
            !MailAddress.TryCreate(value, out var parsed) ||
            !string.Equals(parsed.Address, value, StringComparison.Ordinal) ||
            parsed.User.StartsWith('.') ||
            parsed.User.EndsWith('.') ||
            parsed.User.Contains("..", StringComparison.Ordinal) ||
            !parsed.Host.Contains('.', StringComparison.Ordinal) ||
            parsed.Host.Split('.').Any(static label => label.Length == 0))
        {
            errors.Add(new FieldError
            {
                Field = field,
                Rule = ValidationRuleCodes.Pattern,
                Message = "Email must be a valid email address."
            });
        }
    }

    private static void ValidateOptionalPhone(
        List<FieldError> errors,
        string field,
        string? value,
        int maxLength)
    {
        if (value is null)
        {
            return;
        }

        if (value.Length > maxLength)
        {
            errors.Add(new FieldError
            {
                Field = field,
                Rule = ValidationRuleCodes.MaxLength,
                Message = $"Phone must not exceed {maxLength} characters."
            });
            return;
        }

        if (!PhonePatternRegex().IsMatch(value))
        {
            errors.Add(new FieldError
            {
                Field = field,
                Rule = ValidationRuleCodes.Pattern,
                Message = "Phone may contain only digits, spaces, +, -, and parentheses."
            });
        }
    }

    private static void ValidateOptionalLogoPath(
        List<FieldError> errors,
        string field,
        string? value)
    {
        if (value is not null && !LogoExtensionRegex().IsMatch(value))
        {
            errors.Add(new FieldError
            {
                Field = field,
                Rule = ValidationRuleCodes.Pattern,
                Message = "Logo path must end with .png, .jpg, or .jpeg."
            });
        }
    }

    [GeneratedRegex(@"^[0-9 +\-()]+$")]
    private static partial Regex PhonePatternRegex();

    [GeneratedRegex(@"\.(?:[pP][nN][gG]|[jJ][pP][eE]?[gG])$")]
    private static partial Regex LogoExtensionRegex();

    [GeneratedRegex(@"\.(?:[dD][bB]|[sS][qQ][lL][iI][tT][eE])$")]
    private static partial Regex BackupExtensionRegex();
}
