using System.Text.RegularExpressions;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;

namespace StudioBench.Services.Validation;

/// <summary>
/// Canonical Stage 1 + Stage 2 invoice, payment, voiding, and PDF output path validators.
/// </summary>
public static partial class InvoiceValidators
{
    public static IReadOnlyList<FieldError> ValidateInvoiceRequest(
        CreateInvoiceRequest sanitized,
        out decimal computedTotal)
    {
        ArgumentNullException.ThrowIfNull(sanitized);

        computedTotal = 0m;
        var errors = new List<FieldError>();

        if (sanitized.ClientId <= 0)
        {
            errors.Add(new FieldError
            {
                Field = "clientId",
                Rule = ValidationRuleCodes.Required,
                Message = "Client selection is required."
            });
        }

        if (sanitized.DueDate < sanitized.IssueDate)
        {
            errors.Add(new FieldError
            {
                Field = "dueDate",
                Rule = ValidationRuleCodes.DateOrder,
                Message = "Due date must be on or after issue date."
            });
        }

        if (!Enum.IsDefined(typeof(CreateInvoiceStatus), sanitized.Status))
        {
            errors.Add(new FieldError
            {
                Field = "status",
                Rule = ValidationRuleCodes.Range,
                Message = "Initial invoice status must be Draft or Unpaid."
            });
        }

        if (sanitized.Items is null || sanitized.Items.Count == 0)
        {
            errors.Add(new FieldError
            {
                Field = "items",
                Rule = ValidationRuleCodes.MinItems,
                Message = "At least one line item is required."
            });
            return errors;
        }

        decimal runningTotal = 0m;
        var totalOverflowed = false;

        for (var i = 0; i < sanitized.Items.Count; i++)
        {
            var item = sanitized.Items[i];
            P2BValidators.ValidateRequiredLength(
                errors,
                $"items[{i}].description",
                item.Description,
                2,
                200,
                "Line item description");

            if (item.Quantity is < 1 or > 9999)
            {
                errors.Add(new FieldError
                {
                    Field = $"items[{i}].quantity",
                    Rule = ValidationRuleCodes.Range,
                    Message = "Line item quantity must be between 1 and 9,999."
                });
            }

            if (item.UnitPrice < 0m ||
                item.UnitPrice > MoneyConverter.MaxItemOrRateMajor ||
                !MoneyConverter.HasValidCentPrecision(item.UnitPrice))
            {
                errors.Add(new FieldError
                {
                    Field = $"items[{i}].unitPrice",
                    Rule = ValidationRuleCodes.Range,
                    Message = "Unit price must be between 0.00 and 9,999,999.99 with at most 2 decimal places."
                });
                continue;
            }

            if (item.Quantity >= 1 && item.Quantity <= 9999)
            {
                var lineTotal = MoneyConverter.RoundCurrency(item.Quantity * item.UnitPrice);
                runningTotal = MoneyConverter.RoundCurrency(runningTotal + lineTotal);
                if (runningTotal > MoneyConverter.MaxInvoiceTotalMajor)
                {
                    totalOverflowed = true;
                }
            }
        }

        if (totalOverflowed || runningTotal > MoneyConverter.MaxInvoiceTotalMajor)
        {
            errors.Add(new FieldError
            {
                Field = "items",
                Rule = ValidationRuleCodes.Range,
                Message = "Invoice total cannot exceed 99,999,999,999.99."
            });
            return errors;
        }

        computedTotal = runningTotal;
        return errors;
    }

    public static IReadOnlyList<FieldError> ValidatePaymentRequest(RecordPaymentRequest sanitized)
    {
        ArgumentNullException.ThrowIfNull(sanitized);

        var errors = new List<FieldError>();

        if (sanitized.AmountPaid <= 0m ||
            sanitized.AmountPaid > MoneyConverter.MaxInvoiceTotalMajor ||
            !MoneyConverter.HasValidCentPrecision(sanitized.AmountPaid))
        {
            errors.Add(new FieldError
            {
                Field = "amountPaid",
                Rule = ValidationRuleCodes.Range,
                Message = "Payment amount must be greater than 0.00 and at most 99,999,999,999.99 with at most 2 decimal places."
            });
        }

        if (!Enum.IsDefined(typeof(PaymentMethod), sanitized.PaymentMethod))
        {
            errors.Add(new FieldError
            {
                Field = "paymentMethod",
                Rule = ValidationRuleCodes.Range,
                Message = "Payment method is invalid."
            });
        }

        P2BValidators.ValidateOptionalMaxLength(errors, "referenceNo", sanitized.ReferenceNo, 80, "Reference number");
        return errors;
    }

    public static IReadOnlyList<FieldError> ValidateVoidReason(string? sanitizedReason)
    {
        var errors = new List<FieldError>();
        P2BValidators.ValidateOptionalMaxLength(errors, "reason", sanitizedReason, 200, "Void reason");
        return errors;
    }

    public static IReadOnlyList<FieldError> ValidatePdfOutputPath(string? rawPath, out string fullOutputPath)
    {
        fullOutputPath = string.Empty;
        var errors = new List<FieldError>();
        var trimmed = InputSanitizer.TrimRequired(rawPath);

        if (trimmed.Length == 0)
        {
            errors.Add(new FieldError
            {
                Field = "outputPath",
                Rule = ValidationRuleCodes.Required,
                Message = "PDF output path is required."
            });
            return errors;
        }

        if (!PdfExtensionRegex().IsMatch(trimmed))
        {
            errors.Add(new FieldError
            {
                Field = "outputPath",
                Rule = ValidationRuleCodes.Pattern,
                Message = "Exported invoice file path must end with .pdf."
            });
            return errors;
        }

        try
        {
            fullOutputPath = Path.GetFullPath(trimmed);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            errors.Add(new FieldError
            {
                Field = "outputPath",
                Rule = ValidationRuleCodes.Pattern,
                Message = "PDF output path is not a valid local file path."
            });
        }

        return errors;
    }

    [GeneratedRegex(@"\.(?:[pP][dD][fF])$")]
    private static partial Regex PdfExtensionRegex();
}
