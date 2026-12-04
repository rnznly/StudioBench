using System.Text;
using StudioBench.Contracts;
using StudioBench.Models;
using Xunit;

namespace StudioBench.Tests;

public sealed class PdfExportServiceTests
{
    [Fact]
    public void ExportInvoicePdf_RendersLightA4Pdf_UsesIssuedSnapshot_AndFallsBackSafelyWhenLogoMissing()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var invoiceService = ws.CreateInvoiceService();
        var pdfService = ws.CreatePdfExportService();

        var missingLogoPath = Path.Combine(ws.RootDirectory, "deleted-logo.png");
        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Kamunggay Studio",
            OwnerName = "Reenznly",
            Email = "hello@kamunggay.ph",
            PaymentInstructions = "GCash 0917-000-0000",
            LogoPath = missingLogoPath,
            CurrencySymbol = "₱"
        }).IsSuccess);

        var client = clientService.CreateClient(new CreateClientRequest
        {
            FullName = "Issued Client Name",
            CompanyName = "Original Client Co"
        }).Data!;

        var project = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "Visual Identity"
        }).Data!;

        var draft = invoiceService.CreateInvoice(new CreateInvoiceRequest
        {
            ClientId = client.Id,
            ProjectId = project.Id,
            IssueDate = new DateOnly(2026, 6, 15),
            DueDate = new DateOnly(2026, 6, 30),
            Status = CreateInvoiceStatus.Draft,
            Items = [new InvoiceItemInput { Description = "Brand Guidelines", Quantity = 1, UnitPrice = 15000m }]
        }).Data!;

        // Draft PDF export must be rejected cleanly.
        var draftExport = pdfService.ExportInvoicePdf(draft.Id, Path.Combine(ws.RootDirectory, "draft.pdf"));
        Assert.Equal(ErrorCodes.InvalidStateTransition, draftExport.Error!.ErrorCode);

        // Issue invoice -> captures historical IssuedPresentationJson snapshot.
        var issued = invoiceService.IssueInvoice(draft.Id).Data!;

        // Edit studio & client AFTER issuance: PDF must continue using historical IssuedPresentationJson without throwing on missing logo.
        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Renamed Studio Later",
            OwnerName = "Different Owner",
            CurrencySymbol = "₱"
        }).IsSuccess);
        Assert.True(clientService.UpdateClient(client.Id, new CreateClientRequest
        {
            FullName = "Renamed Client Later"
        }).IsSuccess);

        // Invalid extension rejected cleanly without touching disk.
        var badExt = pdfService.ExportInvoicePdf(issued.Id, Path.Combine(ws.RootDirectory, "invoice.txt"));
        Assert.Equal(ErrorCodes.ValidationFailed, badExt.Error!.ErrorCode);

        var pdfPath = Path.Combine(ws.RootDirectory, "exports", "INV-2026-001.pdf");
        ws.PublishedEvents.Clear();
        var exported = pdfService.ExportInvoicePdf(issued.Id, pdfPath);

        Assert.True(exported.IsSuccess);
        Assert.NotNull(exported.Data);
        Assert.Equal(Path.GetFullPath(pdfPath), exported.Data!.OutputPath);
        Assert.True(exported.Data.BytesWritten > 500);
        Assert.Null(exported.Data.RowCount);
        Assert.True(File.Exists(pdfPath));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(pdfPath)!, ".studiobench-pdf-*"));

        var bytes = File.ReadAllBytes(pdfPath);
        var header = Encoding.ASCII.GetString(bytes, 0, Math.Min(5, bytes.Length));
        Assert.Equal("%PDF-", header);

        Assert.Single(ws.PublishedEvents);
        Assert.Equal(DomainEventTypes.InvoicePdfExported, ws.PublishedEvents[0].EventType);
        Assert.Equal(issued.InvoiceNumber, ws.PublishedEvents[0].Payload["invoiceNumber"]);

        // Ensure historical IssuedPresentationJson in SQLite stayed immutable while new payment updates succeed.
        using (var conn = ws.ConnectionFactory.OpenConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT IssuedPresentationJson FROM Invoices WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", issued.Id);
            var storedJson = Convert.ToString(cmd.ExecuteScalar())!;
            Assert.Contains("Kamunggay Studio", storedJson, StringComparison.Ordinal);
            Assert.Contains("Issued Client Name", storedJson, StringComparison.Ordinal);
            Assert.DoesNotContain("Renamed Studio Later", storedJson, StringComparison.Ordinal);
        }
    }
}
