using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Stage 1 branded A4 invoice PDF export service contract (QuestPDF).
/// </summary>
public interface IPdfExportService
{
    ServiceResult<ExportResult> ExportInvoicePdf(int invoiceId, string outputPath);
}
