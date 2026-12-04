using Microsoft.Data.Sqlite;
using QuestPDF.Fluent;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Models;
using StudioBench.Services.Pdf;
using StudioBench.Services.Validation;

namespace StudioBench.Services;

/// <summary>
/// Stage 1 + Stage 2 Light-theme A4 QuestPDF invoice exporter rendering historical snapshots
/// atomically through a unique sibling temporary file into <see cref="ExportResult"/>.
/// </summary>
public sealed class PdfExportService : IPdfExportService
{
    private readonly InvoiceRepository _invoiceRepository;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;
    private readonly string? _fontsDirectory;

    public PdfExportService(
        InvoiceRepository invoiceRepository,
        IEventBus eventBus,
        IDateProvider dateProvider,
        IAppLogger? logger = null,
        string? fontsDirectory = null)
    {
        _invoiceRepository = invoiceRepository ?? throw new ArgumentNullException(nameof(invoiceRepository));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
        _logger = logger;
        _fontsDirectory = fontsDirectory;
    }

    public ServiceResult<ExportResult> ExportInvoicePdf(int invoiceId, string outputPath)
    {
        var pathErrors = InvoiceValidators.ValidatePdfOutputPath(outputPath, out var fullOutputPath);
        if (pathErrors.Count > 0)
        {
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.ValidationFailed,
                "PDF export destination path is invalid.",
                pathErrors);
        }

        InvoicePdfSnapshot? snapshot;
        try
        {
            snapshot = _invoiceRepository.GetPdfSnapshot(invoiceId);
        }
        catch (SqliteException ex) when (SqliteConnectionFactory.IsBusyOrLocked(ex))
        {
            _logger?.LogError($"SQLite database locked exporting PDF for invoice {invoiceId}.", ex);
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.DatabaseLocked,
                "The local workspace database is currently locked. Please try again.");
        }
        catch (SqliteException ex)
        {
            _logger?.LogError($"SQLite error loading invoice {invoiceId} for PDF export.", ex);
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.StorageIo,
                "Unable to load invoice for PDF export.");
        }

        if (snapshot is null)
        {
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.NotFound,
                $"Invoice {invoiceId} was not found.");
        }

        var invoice = snapshot.Invoice;
        if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Void)
        {
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.InvalidStateTransition,
                $"Cannot export a {invoice.Status} invoice PDF.");
        }

        if (invoice.TotalAmount <= 0m || invoice.Items.Count == 0)
        {
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.InvoiceEmpty,
                "Cannot export an empty invoice PDF.");
        }

        string? siblingTempPath = null;
        var moved = false;

        try
        {
            PdfFontRegistration.EnsureRegistered(_fontsDirectory, _logger);

            var directory = Path.GetDirectoryName(fullOutputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            siblingTempPath = Path.Combine(
                directory ?? Directory.GetCurrentDirectory(),
                $".studiobench-pdf-{Guid.NewGuid():N}.tmp");

            var document = new InvoicePdfDocument(invoice, snapshot.Presentation, _logger);
            document.GeneratePdf(siblingTempPath);

            var bytesWritten = new FileInfo(siblingTempPath).Length;
            File.Move(siblingTempPath, fullOutputPath, overwrite: true);
            moved = true;

            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.InvoicePdfExported,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.PdfExportService,
                Payload = new Dictionary<string, object?>
                {
                    ["invoiceId"] = invoice.Id,
                    ["invoiceNumber"] = invoice.InvoiceNumber,
                    ["outputPath"] = fullOutputPath,
                    ["bytesWritten"] = bytesWritten
                }
            });

            return ServiceResult<ExportResult>.Ok(new ExportResult
            {
                OutputPath = fullOutputPath,
                BytesWritten = bytesWritten,
                RowCount = null
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DirectoryNotFoundException or NotSupportedException or InvalidOperationException)
        {
            _logger?.LogError($"PDF generation or write error for invoice {invoiceId}.", ex);
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.StorageIo,
                "Unable to export invoice PDF file.");
        }
        finally
        {
            if (!moved && siblingTempPath is not null && File.Exists(siblingTempPath))
            {
                try
                {
                    File.Delete(siblingTempPath);
                }
                catch
                {
                    // Ignore best-effort cleanup errors.
                }
            }
        }
    }
}
