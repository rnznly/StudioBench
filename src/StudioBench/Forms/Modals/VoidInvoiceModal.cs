using System.Drawing;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.UI;

namespace StudioBench.Forms.Modals;

/// <summary>
/// Monochrome modal for safely voiding <c>Draft</c>, <c>Unpaid</c>, or <c>Overdue</c> invoices with zero payments.
/// </summary>
public sealed class VoidInvoiceModal : Form
{
    private readonly IInvoiceService _invoiceService;
    private readonly Invoice _invoice;
    private readonly CodeAnastasyaPalette _palette;
    private readonly TypographyRegistry _typography;
    private readonly MonochromeErrorProvider _errorProvider = new();

    private readonly MonochromeInputField _reasonField = new()
    {
        FieldLabel = "Void Reason (Optional)",
        PlaceholderText = "Optional note (up to 200 chars)",
        IsMultiline = true,
        MaxInputLength = 200
    };
    private readonly Label _bannerLabel = new();
    private readonly MonochromeButton _voidBtn = new() { Text = "void invoice", Kind = MonochromeButtonKind.Primary };
    private readonly MonochromeButton _cancelBtn = new() { Text = "cancel", Kind = MonochromeButtonKind.Secondary };

    public VoidInvoiceModal(
        IInvoiceService invoiceService,
        Invoice invoice,
        CodeAnastasyaPalette palette,
        TypographyRegistry typography)
    {
        ArgumentNullException.ThrowIfNull(invoiceService);
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(typography);

        _invoiceService = invoiceService;
        _invoice = invoice;
        _palette = palette;
        _typography = typography;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        AutoScroll = true;
        DoubleBuffered = true;
        KeyPreview = true;
        BackColor = palette.Background;
        Padding = new Padding(26);

        _errorProvider.ApplyTheme(palette);
        _errorProvider.Inner.ContainerControl = this;

        var titleLabel = new Label
        {
            Text = typography.FormatDisplayText("void invoice"),
            Font = typography.Heading2,
            ForeColor = palette.Ink,
            BackColor = palette.Background,
            AutoSize = true,
            Dock = DockStyle.Left
        };
        var closeBtn = new MonochromeButton
        {
            Text = "×",
            Kind = MonochromeButtonKind.InlineLink,
            Size = new Size(32, 28),
            Dock = DockStyle.Right
        };
        closeBtn.ApplyTheme(palette, typography);
        closeBtn.Click += (_, _) => AttemptCancelClose();

        var headerPanel = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = palette.Background };
        headerPanel.Controls.Add(closeBtn);
        headerPanel.Controls.Add(titleLabel);

        var noteLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 38,
            Font = typography.SmallUI,
            ForeColor = palette.Gray500,
            BackColor = palette.Background,
            Text = $"Voiding {invoice.InvoiceNumber} excludes it from active unpaid totals while keeping its audit row."
        };

        _bannerLabel.Dock = DockStyle.Top;
        _bannerLabel.Height = 28;
        _bannerLabel.Font = typography.MicroLabel;
        _bannerLabel.ForeColor = palette.Ink;
        _bannerLabel.BackColor = palette.Gray50;
        _bannerLabel.Visible = false;
        _bannerLabel.TextAlign = ContentAlignment.MiddleLeft;
        _bannerLabel.Padding = new Padding(8, 0, 8, 0);

        _reasonField.Dock = DockStyle.Top;
        _reasonField.ApplyTheme(palette, typography);
        _reasonField.AttachErrorProvider(_errorProvider);
        _reasonField.InputTextChanged += (_, _) => _reasonField.ClearError();

        _cancelBtn.Size = new Size(92, 36);
        _cancelBtn.ApplyTheme(palette, typography);
        _cancelBtn.Click += (_, _) => AttemptCancelClose();

        _voidBtn.Size = new Size(128, 36);
        _voidBtn.ApplyTheme(palette, typography);
        _voidBtn.Click += (_, _) => TrySubmit();

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 48,
            Padding = new Padding(0, 10, 0, 0),
            BackColor = palette.Background
        };
        footer.Controls.Add(_voidBtn);
        footer.Controls.Add(_cancelBtn);

        var bodyStack = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = palette.Background, Padding = new Padding(0, 8, 0, 0) };
        bodyStack.Controls.Add(footer);
        bodyStack.Controls.Add(_reasonField);
        bodyStack.Controls.Add(_bannerLabel);

        Controls.Add(bodyStack);
        Controls.Add(noteLabel);
        Controls.Add(headerPanel);

        ModalDialogHelper.ClampModalToWorkingArea(this, null, 460, 340);
    }

    public Invoice? VoidedInvoice { get; private set; }

    public bool HasUnsavedChanges => !string.IsNullOrEmpty(_reasonField.Value);

    internal string BannerTextForTest => _bannerLabel.Text;

    internal void SetReasonForTest(string? reason) => _reasonField.Value = reason ?? string.Empty;

    public bool TrySubmit()
    {
        _errorProvider.Clear();
        _bannerLabel.Visible = false;
        _reasonField.ClearError();

        var res = _invoiceService.VoidInvoice(_invoice.Id, _reasonField.Value);
        if (res.IsSuccess && res.Data is not null)
        {
            VoidedInvoice = res.Data;
            _reasonField.Value = string.Empty;
            DialogResult = DialogResult.OK;
            Close();
            return true;
        }

        if (res.Error is not null)
        {
            var reasonErr = res.Error.FieldErrors?.FirstOrDefault(e => e.Field == "reason")?.Message;
            if (!string.IsNullOrWhiteSpace(reasonErr))
            {
                _reasonField.SetError(reasonErr);
            }

            _bannerLabel.Text = $"! {res.Error.Message.ToUpperInvariant()}";
            _bannerLabel.Visible = true;
        }

        return false;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            AttemptCancelClose();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        RoundedDrawing.FillAndDrawRounded(e.Graphics, ClientRectangle, 16, _palette.Background, _palette.ControlBorder, 1f);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _errorProvider.Dispose();
        }
        base.Dispose(disposing);
    }

    private void AttemptCancelClose()
    {
        if (!HasUnsavedChanges)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        var choice = DirtyChangesPrompt.ShowPrompt(this, _palette, _typography);
        if (choice == DialogResult.Yes) TrySubmit();
        else if (choice == DialogResult.No)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
