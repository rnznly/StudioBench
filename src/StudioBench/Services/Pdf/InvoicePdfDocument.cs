using System.Globalization;
using System.Text;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.UI;

namespace StudioBench.Services.Pdf;

/// <summary>
/// Registers bundled offline <c>Assets/Fonts/*.ttf</c> fonts once for <c>QuestPDF</c>
/// and determines safe available family names for PDF rendering.
/// </summary>
public static class PdfFontRegistration
{
    private static readonly object Sync = new();
    private static bool _attempted;

    public static string BodyFamily { get; private set; } = "Segoe UI";
    public static string MonoFamily { get; private set; } = "Consolas";
    public static string PixelOrDisplayFamily { get; private set; } = "Consolas";

    public static void EnsureRegistered(string? fontsDirectory = null, IAppLogger? logger = null)
    {
        if (_attempted)
        {
            return;
        }

        lock (Sync)
        {
            if (_attempted)
            {
                return;
            }

            _attempted = true;
            QuestPDF.Settings.License = LicenseType.Community;

            var dir = string.IsNullOrWhiteSpace(fontsDirectory)
                ? Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts")
                : fontsDirectory;

            if (!Directory.Exists(dir))
            {
                logger?.LogWarning("QuestPDF bundled fonts folder not found; using fallback system fonts.");
                return;
            }

            var hasGeist = false;
            var hasGeistMono = false;
            var hasGeistPixel = false;

            foreach (var file in TypographyRegistry.ExpectedFontFiles)
            {
                var path = Path.Combine(dir, file);
                if (!File.Exists(path))
                {
                    logger?.LogWarning($"QuestPDF bundled font file missing: {file}; fallback font will be used.");
                    continue;
                }

                try
                {
                    using var fs = File.OpenRead(path);
                    FontManager.RegisterFont(fs);
                    if (file.StartsWith("GeistMono", StringComparison.OrdinalIgnoreCase))
                    {
                        hasGeistMono = true;
                    }
                    else if (file.StartsWith("GeistPixel", StringComparison.OrdinalIgnoreCase))
                    {
                        hasGeistPixel = true;
                    }
                    else if (file.StartsWith("Geist-", StringComparison.OrdinalIgnoreCase))
                    {
                        hasGeist = true;
                    }
                }
                catch (Exception ex)
                {
                    logger?.LogWarning($"QuestPDF font registration skipped for {file}: {ex.Message}");
                }
            }

            if (hasGeist)
            {
                BodyFamily = "Geist";
            }

            if (hasGeistMono)
            {
                MonoFamily = "Geist Mono";
            }

            PixelOrDisplayFamily = hasGeistPixel
                ? "Geist Pixel Square"
                : MonoFamily;
        }
    }
}

/// <summary>
/// Light-theme A4 monochrome <c>CodeAnastasyaMinimal.md</c> §7 QuestPDF invoice document rendered strictly
/// from historical <see cref="IssuedInvoicePresentation"/> alongside current invoice payment balances.
/// </summary>
internal sealed class InvoicePdfDocument : IDocument
{
    private const string Paper = "#ffffff";
    private const string Ink = "#0a0a0a";
    private const string SecondaryText = "#737373";
    private const string TextMuted = "#6e6e6e";
    private const string Hairline = "#e9e9e9";
    private const string ControlBorder = "#8c8c8c";
    private const string SubtleFill = "#fafafa";

    private readonly Invoice _invoice;
    private readonly IssuedInvoicePresentation _presentation;
    private readonly byte[]? _logoBytes;
    private readonly string _halftoneSvg;

    public InvoicePdfDocument(
        Invoice invoice,
        IssuedInvoicePresentation presentation,
        IAppLogger? logger = null)
    {
        _invoice = invoice;
        _presentation = presentation;
        _logoBytes = TryReadLogoBytes(presentation, logger);
        _halftoneSvg = BuildHalftoneSvg();
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"Invoice {_invoice.InvoiceNumber}",
        Author = _presentation.StudioName,
        Creator = "StudioBench Offline Workspace"
    };

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.PageColor(Paper);
            page.MarginHorizontal(18, Unit.Millimetre);
            page.MarginVertical(16, Unit.Millimetre);
            page.DefaultTextStyle(x => x.FontFamily(PdfFontRegistration.BodyFamily).FontSize(9.5f).FontColor(Ink));

            page.Header().Column(col => ComposeHeader(col));
            page.Content().PaddingTop(14).Column(col => ComposeContent(col));
            page.Footer().Column(col => ComposeFooter(col));
        });
    }

    private void ComposeHeader(ColumnDescriptor col)
    {
        col.Item().Row(row =>
        {
            row.RelativeItem(3).Row(left =>
            {
                if (_logoBytes is not null)
                {
                    left.ConstantItem(46).Height(46).Border(0.75f).BorderColor(Hairline).Padding(4)
                        .Image(_logoBytes).FitArea();
                    left.ConstantItem(12);
                }

                left.RelativeItem().Column(brand =>
                {
                    brand.Item().Text(_presentation.StudioName.Trim().ToLowerInvariant())
                        .FontSize(14).SemiBold().FontColor(Ink);

                    if (!string.IsNullOrWhiteSpace(_presentation.OwnerName))
                    {
                        brand.Item().Text(_presentation.OwnerName)
                            .FontSize(9).FontColor(SecondaryText);
                    }

                    var contactParts = new[] { _presentation.StudioEmail, _presentation.StudioPhone }
                        .Where(s => !string.IsNullOrWhiteSpace(s));
                    var contactLine = string.Join(" · ", contactParts);
                    if (!string.IsNullOrWhiteSpace(contactLine))
                    {
                        brand.Item().Text(contactLine).FontSize(8.5f).FontColor(SecondaryText);
                    }
                });
            });

            row.RelativeItem(2).AlignRight().Layers(layers =>
            {
                layers.Layer().AlignRight().AlignTop().Width(90).Height(38).Svg(_halftoneSvg);
                layers.PrimaryLayer().AlignRight().Column(right =>
                {
                    right.Item().AlignRight().Text("invoice")
                        .FontFamily(PdfFontRegistration.PixelOrDisplayFamily)
                        .FontSize(22).FontColor(Ink);
                    right.Item().AlignRight().Text(_invoice.InvoiceNumber)
                        .FontFamily(PdfFontRegistration.MonoFamily)
                        .FontSize(10).Bold().FontColor(Ink);
                    right.Item().PaddingTop(4).AlignRight().Element(e => ComposeStatusBadge(e));
                });
            });
        });

        col.Item().PaddingTop(12).LineHorizontal(0.75f).LineColor(Hairline);
    }

    private void ComposeStatusBadge(IContainer container)
    {
        var isOverdueAlert = _invoice.Status == InvoiceStatus.Overdue || _invoice.IsOverdue;
        var badgeLabel = _invoice.Status switch
        {
            InvoiceStatus.Paid => "✓ PAID",
            InvoiceStatus.Partial when _invoice.IsOverdue => "PARTIAL · ! OVERDUE",
            InvoiceStatus.Overdue => "! OVERDUE",
            _ => _invoice.Status.ToString().ToUpperInvariant()
        };

        var borderWidth = isOverdueAlert ? 1.5f : 0.75f;
        var borderColor = isOverdueAlert ? Ink : ControlBorder;
        var textColor = _invoice.Status == InvoiceStatus.Paid ? SecondaryText : Ink;

        container
            .Border(borderWidth)
            .BorderColor(borderColor)
            .PaddingHorizontal(8)
            .PaddingVertical(2)
            .Text(badgeLabel)
            .FontFamily(PdfFontRegistration.MonoFamily)
            .FontSize(8)
            .Bold()
            .FontColor(textColor);
    }

    private void ComposeContent(ColumnDescriptor col)
    {
        col.Item().Row(row =>
        {
            row.RelativeItem().PaddingRight(12).Column(bill =>
            {
                bill.Item().Text("01 — BILL TO")
                    .FontFamily(PdfFontRegistration.MonoFamily).FontSize(8).FontColor(TextMuted);
                bill.Item().PaddingTop(4).Text(_presentation.ClientName).FontSize(10.5f).SemiBold().FontColor(Ink);
                if (!string.IsNullOrWhiteSpace(_presentation.ClientCompany))
                {
                    bill.Item().Text(_presentation.ClientCompany).FontSize(9).FontColor(SecondaryText);
                }

                var clientContact = new[] { _presentation.ClientEmail, _presentation.ClientPhone }
                    .Where(s => !string.IsNullOrWhiteSpace(s));
                var clientLine = string.Join(" · ", clientContact);
                if (!string.IsNullOrWhiteSpace(clientLine))
                {
                    bill.Item().Text(clientLine).FontSize(8.5f).FontColor(SecondaryText);
                }
            });

            row.RelativeItem().Column(details =>
            {
                details.Item().Text("02 — DETAILS")
                    .FontFamily(PdfFontRegistration.MonoFamily).FontSize(8).FontColor(TextMuted);
                details.Item().PaddingTop(4).Table(t =>
                {
                    t.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(84);
                        cols.RelativeColumn();
                    });

                    AddDetailRow(t, "ISSUE DATE", _invoice.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                    AddDetailRow(t, "DUE DATE", _invoice.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                    if (!string.IsNullOrWhiteSpace(_presentation.ProjectTitle))
                    {
                        AddDetailRow(t, "PROJECT", _presentation.ProjectTitle);
                    }
                });
            });
        });

        col.Item().PaddingVertical(12).LineHorizontal(0.75f).LineColor(Hairline);

        col.Item().PaddingBottom(6).Text("03 — LINE ITEMS")
            .FontFamily(PdfFontRegistration.MonoFamily).FontSize(8).FontColor(TextMuted);

        col.Item().Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(5);
                cols.ConstantColumn(44);
                cols.ConstantColumn(96);
                cols.ConstantColumn(104);
            });

            table.Header(header =>
            {
                header.Cell().BorderBottom(0.75f).BorderColor(Hairline).PaddingBottom(5)
                    .Text("DESCRIPTION").FontFamily(PdfFontRegistration.MonoFamily).FontSize(8).FontColor(TextMuted);
                header.Cell().BorderBottom(0.75f).BorderColor(Hairline).PaddingBottom(5).AlignRight()
                    .Text("QTY").FontFamily(PdfFontRegistration.MonoFamily).FontSize(8).FontColor(TextMuted);
                header.Cell().BorderBottom(0.75f).BorderColor(Hairline).PaddingBottom(5).AlignRight()
                    .Text("UNIT PRICE").FontFamily(PdfFontRegistration.MonoFamily).FontSize(8).FontColor(TextMuted);
                header.Cell().BorderBottom(0.75f).BorderColor(Hairline).PaddingBottom(5).AlignRight()
                    .Text("LINE TOTAL").FontFamily(PdfFontRegistration.MonoFamily).FontSize(8).FontColor(TextMuted);
            });

            foreach (var item in _invoice.Items)
            {
                table.Cell().BorderBottom(0.75f).BorderColor(Hairline).PaddingVertical(6)
                    .Text(item.Description).FontSize(9.5f).FontColor(Ink);
                table.Cell().BorderBottom(0.75f).BorderColor(Hairline).PaddingVertical(6).AlignRight()
                    .Text(item.Quantity.ToString(CultureInfo.InvariantCulture))
                    .FontFamily(PdfFontRegistration.MonoFamily).FontSize(9).FontColor(Ink);
                table.Cell().BorderBottom(0.75f).BorderColor(Hairline).PaddingVertical(6).AlignRight()
                    .Text(FormatMoney(item.UnitPrice))
                    .FontFamily(PdfFontRegistration.MonoFamily).FontSize(9).FontColor(Ink);
                table.Cell().BorderBottom(0.75f).BorderColor(Hairline).PaddingVertical(6).AlignRight()
                    .Text(FormatMoney(item.LineTotal))
                    .FontFamily(PdfFontRegistration.MonoFamily).FontSize(9).FontColor(Ink);
            }
        });

        col.Item().PaddingTop(16).ShowEntire().Row(row =>
        {
            row.RelativeItem(3).PaddingRight(18).Column(notes =>
            {
                notes.Item().Text("04 — PAYMENT INSTRUCTIONS")
                    .FontFamily(PdfFontRegistration.MonoFamily).FontSize(8).FontColor(TextMuted);
                notes.Item().PaddingTop(4).Text(
                        string.IsNullOrWhiteSpace(_presentation.PaymentInstructions)
                            ? "Please reference the invoice number when remitting payment."
                            : _presentation.PaymentInstructions)
                    .FontSize(9).FontColor(SecondaryText);
            });

            row.RelativeItem(2).Background(SubtleFill).Border(0.75f).BorderColor(Hairline).Padding(10).Column(totals =>
            {
                AddTotalRow(totals, "SUBTOTAL", FormatMoney(_invoice.TotalAmount), bold: false);
                AddTotalRow(totals, "PAID", FormatMoney(_invoice.AmountPaid), bold: false);
                totals.Item().PaddingVertical(5).LineHorizontal(0.75f).LineColor(Hairline);
                AddTotalRow(totals, "BALANCE DUE", FormatMoney(_invoice.RemainingBalance), bold: true);
            });
        });
    }

    private void ComposeFooter(ColumnDescriptor col)
    {
        col.Item().LineHorizontal(0.75f).LineColor(Hairline);
        col.Item().PaddingTop(6).Row(row =>
        {
            row.RelativeItem().Text("GENERATED OFFLINE BY STUDIOBENCH · CODEANASTASYA MINIMAL")
                .FontFamily(PdfFontRegistration.MonoFamily).FontSize(7.5f).FontColor(TextMuted);
            row.AutoItem().Text(x =>
            {
                x.Span("PAGE ").FontFamily(PdfFontRegistration.MonoFamily).FontSize(7.5f).FontColor(TextMuted);
                x.CurrentPageNumber().FontFamily(PdfFontRegistration.MonoFamily).FontSize(7.5f).FontColor(TextMuted);
                x.Span(" / ").FontFamily(PdfFontRegistration.MonoFamily).FontSize(7.5f).FontColor(TextMuted);
                x.TotalPages().FontFamily(PdfFontRegistration.MonoFamily).FontSize(7.5f).FontColor(TextMuted);
            });
        });
    }

    private void AddDetailRow(TableDescriptor table, string label, string value)
    {
        table.Cell().PaddingBottom(2).Text(label)
            .FontFamily(PdfFontRegistration.MonoFamily).FontSize(7.5f).FontColor(TextMuted);
        table.Cell().PaddingBottom(2).Text(value)
            .FontFamily(PdfFontRegistration.MonoFamily).FontSize(8.5f).FontColor(Ink);
    }

    private static void AddTotalRow(ColumnDescriptor col, string label, string value, bool bold)
    {
        col.Item().Row(r =>
        {
            r.RelativeItem().Text(label)
                .FontFamily(PdfFontRegistration.MonoFamily).FontSize(8)
                .FontColor(bold ? Ink : TextMuted);
            var valText = r.AutoItem().Text(value)
                .FontFamily(PdfFontRegistration.MonoFamily).FontSize(bold ? 10f : 9f).FontColor(Ink);
            if (bold)
            {
                valText.Bold();
            }
        });
    }

    private string FormatMoney(decimal amount) =>
        $"{_invoice.CurrencySymbol}{amount.ToString("N2", CultureInfo.InvariantCulture)}";

    private static byte[]? TryReadLogoBytes(IssuedInvoicePresentation presentation, IAppLogger? logger)
    {
        if (!string.IsNullOrWhiteSpace(presentation.LogoBytesBase64))
        {
            try
            {
                var capturedBytes = Convert.FromBase64String(presentation.LogoBytesBase64);
                if (TryValidateImageBytes(capturedBytes))
                {
                    return capturedBytes;
                }
            }
            catch (Exception ex)
            {
                logger?.LogWarning($"QuestPDF captured invoice logo could not be decoded cleanly; checking path fallback: {ex.Message}");
            }
        }

        var logoPath = presentation.LogoPath;
        if (string.IsNullOrWhiteSpace(logoPath))
        {
            return null;
        }

        try
        {
            if (!File.Exists(logoPath))
            {
                logger?.LogWarning($"QuestPDF invoice logo missing on disk; falling back to studio wordmark ({Path.GetFileName(logoPath)}).");
                return null;
            }

            var bytes = File.ReadAllBytes(logoPath);
            if (!TryValidateImageBytes(bytes))
            {
                logger?.LogWarning($"QuestPDF invoice logo could not be decoded cleanly ({Path.GetFileName(logoPath)}): empty or invalid image.");
                return null;
            }

            return bytes;
        }
        catch (Exception ex)
        {
            logger?.LogWarning($"QuestPDF invoice logo could not be decoded cleanly ({Path.GetFileName(logoPath)}): {ex.Message}");
            return null;
        }
    }

    private static bool TryValidateImageBytes(byte[] bytes)
    {
        if (bytes.Length == 0)
        {
            return false;
        }

        using var ms = new MemoryStream(bytes);
        using var _ = System.Drawing.Image.FromStream(ms);
        return true;
    }

    private static string BuildHalftoneSvg()
    {
        var sb = new StringBuilder("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 90 38\">");
        for (var row = 0; row < 4; row++)
        {
            for (var col = 0; col < 10; col++)
            {
                var alpha = Math.Max(0.05f, ((col + 1) / 10f) * ((4 - row) / 4f) * 0.45f);
                var x = (col * 9) + 4;
                var y = (row * 9) + 4;
                sb.Append(CultureInfo.InvariantCulture, $"<circle cx=\"{x}\" cy=\"{y}\" r=\"1\" fill=\"#0a0a0a\" fill-opacity=\"{alpha:F2}\"/>");
            }
        }
        sb.Append("</svg>");
        return sb.ToString();
    }
}
