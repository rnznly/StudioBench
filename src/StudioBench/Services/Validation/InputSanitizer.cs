using StudioBench.Models;

namespace StudioBench.Services.Validation;

/// <summary>
/// Trims required and optional user inputs prior to validation and SQLite persistence.
/// </summary>
public static class InputSanitizer
{
    public static string TrimRequired(string? value) =>
        value?.Trim() ?? string.Empty;

    public static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static UpdateStudioProfileRequest Sanitize(UpdateStudioProfileRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new UpdateStudioProfileRequest
        {
            StudioName = TrimRequired(request.StudioName),
            OwnerName = TrimRequired(request.OwnerName),
            Email = TrimOrNull(request.Email),
            Phone = TrimOrNull(request.Phone),
            LogoPath = TrimOrNull(request.LogoPath),
            PaymentInstructions = TrimOrNull(request.PaymentInstructions),
            CurrencySymbol = TrimRequired(request.CurrencySymbol)
        };
    }

    public static CreateClientRequest Sanitize(CreateClientRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new CreateClientRequest
        {
            FullName = TrimRequired(request.FullName),
            CompanyName = TrimOrNull(request.CompanyName),
            Email = TrimOrNull(request.Email),
            Phone = TrimOrNull(request.Phone),
            Notes = TrimOrNull(request.Notes)
        };
    }

    public static CreateProjectRequest Sanitize(CreateProjectRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new CreateProjectRequest
        {
            ClientId = request.ClientId,
            Title = TrimRequired(request.Title),
            Category = TrimOrNull(request.Category),
            Status = request.Status,
            AgreedRate = request.AgreedRate,
            MaxRevisions = request.MaxRevisions,
            DueDate = request.DueDate
        };
    }

    public static CreateInvoiceRequest Sanitize(CreateInvoiceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var items = (request.Items ?? Array.Empty<InvoiceItemInput>())
            .Select(item => new InvoiceItemInput
            {
                Description = TrimRequired(item?.Description),
                Quantity = item?.Quantity ?? 0,
                UnitPrice = item?.UnitPrice ?? 0m
            })
            .ToArray();

        return new CreateInvoiceRequest
        {
            ClientId = request.ClientId,
            ProjectId = request.ProjectId,
            IssueDate = request.IssueDate,
            DueDate = request.DueDate,
            Status = request.Status,
            Items = items
        };
    }

    public static RecordPaymentRequest Sanitize(RecordPaymentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new RecordPaymentRequest
        {
            AmountPaid = request.AmountPaid,
            PaymentDate = request.PaymentDate,
            PaymentMethod = request.PaymentMethod,
            ReferenceNo = TrimOrNull(request.ReferenceNo)
        };
    }
}
