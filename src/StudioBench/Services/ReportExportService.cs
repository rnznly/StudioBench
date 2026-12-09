using System.Globalization;
using System.Text;
using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Services;

public sealed class ReportExportService : IReportExportService
{
    private static readonly string[] CsvHeader =
    [
        "InvoiceNumber",
        "IssueDate",
        "DueDate",
        "ClientName",
        "ProjectTitle",
        "Status",
        "TotalAmount",
        "AmountPaid",
        "RemainingBalance",
        "ClientNotes"
    ];

    private readonly IInvoiceService _invoiceService;
    private readonly IClientService _clientService;
    private readonly IProjectService _projectService;
    private readonly IEventBus _eventBus;
    private readonly IDateProvider _dateProvider;
    private readonly IAppLogger? _logger;

    public ReportExportService(
        IInvoiceService invoiceService,
        IClientService clientService,
        IProjectService projectService,
        IEventBus eventBus,
        IDateProvider? dateProvider = null,
        IAppLogger? logger = null)
    {
        _invoiceService = invoiceService ?? throw new ArgumentNullException(nameof(invoiceService));
        _clientService = clientService ?? throw new ArgumentNullException(nameof(clientService));
        _projectService = projectService ?? throw new ArgumentNullException(nameof(projectService));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _dateProvider = dateProvider ?? new SystemDateProvider();
        _logger = logger;
    }

    public ServiceResult<ExportResult> ExportRevenueCsv(ExportRevenueCsvRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.ToDate < request.FromDate)
        {
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.InvalidDateRange,
                "Revenue export date range is invalid.",
                [new FieldError
                {
                    Field = "toDate",
                    Rule = "DATE_ORDER",
                    Message = "End date (toDate) cannot be earlier than start date (fromDate)."
                }]);
        }

        if (string.IsNullOrWhiteSpace(request.OutputPath))
        {
            return InvalidOutputPath();
        }

        string outputPath;
        try
        {
            outputPath = Path.GetFullPath(request.OutputPath);
            if (!string.Equals(Path.GetExtension(outputPath), ".csv", StringComparison.OrdinalIgnoreCase))
            {
                return InvalidOutputPath();
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return InvalidOutputPath();
        }

        var invoiceResult = _invoiceService.ListInvoices();
        if (!invoiceResult.IsSuccess)
        {
            return ServiceResult<ExportResult>.Fail(invoiceResult.Error!);
        }

        var clientResult = _clientService.ListClients(includeArchived: true);
        if (!clientResult.IsSuccess)
        {
            return ServiceResult<ExportResult>.Fail(clientResult.Error!);
        }

        var projectResult = _projectService.ListProjects();
        if (!projectResult.IsSuccess)
        {
            return ServiceResult<ExportResult>.Fail(projectResult.Error!);
        }

        var clients = clientResult.Data!.ToDictionary(client => client.Id);
        var projects = projectResult.Data!.ToDictionary(project => project.Id);
        var rows = invoiceResult.Data!
            .Where(invoice =>
                invoice.IssueDate >= request.FromDate &&
                invoice.IssueDate <= request.ToDate &&
                invoice.Status != InvoiceStatus.Draft &&
                (request.IncludeVoided || invoice.Status != InvoiceStatus.Void))
            .OrderBy(invoice => invoice.IssueDate)
            .ThenBy(invoice => invoice.InvoiceNumber, StringComparer.Ordinal)
            .ToList();

        if (rows.Count == 0)
        {
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.EmptyExportDataset,
                "No invoices match the requested export date range.",
                [new FieldError
                {
                    Field = "fromDate",
                    Rule = "EMPTY_DATASET",
                    Message = "The date range contains no exportable invoices."
                }]);
        }

        var temporaryPath = Path.Combine(
            Path.GetDirectoryName(outputPath)!,
            $".{Path.GetFileName(outputPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
            {
                writer.NewLine = "\r\n";
                writer.WriteLine(string.Join(",", CsvHeader));
                foreach (var invoice in rows)
                {
                    clients.TryGetValue(invoice.ClientId, out var client);
                    Project? project = null;
                    if (invoice.ProjectId is int projectId)
                    {
                        projects.TryGetValue(projectId, out project);
                    }

                    var cells = new[]
                    {
                        CsvText(invoice.InvoiceNumber),
                        CsvCell(invoice.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                        CsvCell(invoice.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                        CsvText(client?.FullName ?? string.Empty),
                        CsvText(project?.Title ?? string.Empty),
                        CsvCell(invoice.Status.ToString()),
                        CsvCell(FormatAmount(invoice.TotalAmount)),
                        CsvCell(FormatAmount(invoice.AmountPaid)),
                        CsvCell(FormatAmount(invoice.RemainingBalance)),
                        CsvText(client?.Notes ?? string.Empty)
                    };
                    writer.WriteLine(string.Join(",", cells));
                }
            }

            var bytesWritten = new FileInfo(temporaryPath).Length;
            File.Move(temporaryPath, outputPath, overwrite: true);

            var export = new ExportResult
            {
                OutputPath = outputPath,
                BytesWritten = bytesWritten,
                RowCount = rows.Count
            };
            var totalCollected = Math.Round(
                rows.Sum(invoice => invoice.AmountPaid),
                2,
                MidpointRounding.AwayFromZero);
            _eventBus.Publish(new DomainEventEnvelope
            {
                EventId = Guid.NewGuid(),
                EventType = DomainEventTypes.ReportRevenueCsvExported,
                OccurredAt = _dateProvider.UtcNow,
                Source = DomainEventSources.ReportExportService,
                Payload = new Dictionary<string, object?>
                {
                    ["fromDate"] = request.FromDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    ["toDate"] = request.ToDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    ["rowCount"] = rows.Count,
                    ["outputPath"] = AppLogger.SanitizeText(outputPath),
                    ["totalCollected"] = totalCollected,
                    ["includeVoided"] = request.IncludeVoided
                }
            });
            return ServiceResult<ExportResult>.Ok(export);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _logger?.LogError("Unable to export revenue CSV.", ex);
            return ServiceResult<ExportResult>.Fail(
                ErrorCodes.StorageIo,
                "Unable to write revenue CSV export.");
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
                _logger?.LogWarning("Unable to remove temporary revenue CSV export file.");
            }
        }
    }

    private static string FormatAmount(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero)
            .ToString("0.00", CultureInfo.InvariantCulture);

    private static string CsvText(string value)
    {
        var normalizedLines = value.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\n", "\r\n", StringComparison.Ordinal);
        var neutralized = normalizedLines.Length > 0 &&
                          normalizedLines[0] is '=' or '+' or '-' or '@' or '\t' or '\r';
        var normalized = neutralized ? "'" + normalizedLines : normalizedLines;
        return CsvCell(normalized, forceQuote: neutralized);
    }

    private static string CsvCell(string value, bool forceQuote = false)
    {
        if (!forceQuote && value.IndexOfAny([',', '"', '\r', '\n']) < 0)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    private static ServiceResult<ExportResult> InvalidOutputPath() =>
        ServiceResult<ExportResult>.Fail(
            ErrorCodes.ValidationFailed,
            "Output path must identify a CSV file.",
            [new FieldError
            {
                Field = "outputPath",
                Rule = "PATTERN",
                Message = "Output path must use the .csv extension."
            }]);
}
