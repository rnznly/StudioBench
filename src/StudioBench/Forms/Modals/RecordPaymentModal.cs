using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.UI;

namespace StudioBench.Forms.Modals;

/// <summary>
/// Centered monochrome payment recording modal enforcing overpayment prevention and inline validation.
/// </summary>
public sealed class RecordPaymentModal : Form
{
    private readonly IInvoiceService _invoiceService;
    private readonly Invoice _invoice;
    private readonly CodeAnastasyaPalette _palette;
    private readonly TypographyRegistry _typography;
    private readonly MonochromeErrorProvider _errorProvider = new();

    private readonly MonochromeInputField _amountField = new() { FieldLabel = "Amount Paid *", PlaceholderText = "0.00", MaxInputLength = 16 };
    private readonly MonochromeInputField _dateField = new() { FieldLabel = "Payment Date * (YYYY-MM-DD)", MaxInputLength = 10 };
    private readonly Panel _methodBoxHost = new();
    private readonly ComboBox _methodCombo = new();
    private readonly MonochromeInputField _referenceField = new() { FieldLabel = "Reference No", PlaceholderText = "Optional GCash / Bank ref", MaxInputLength = 80 };
    private readonly Label _bannerLabel = new();
    private readonly MonochromeButton _submitBtn = new() { Text = "record payment", Kind = MonochromeButtonKind.Primary };
    private readonly MonochromeButton _cancelBtn = new() { Text = "cancel", Kind = MonochromeButtonKind.Secondary };

    private readonly string _baselineAmount;
    private readonly string _baselineDate;
    private readonly PaymentMethod _baselineMethod = PaymentMethod.BankTransfer;
    private bool _dirtyTrackingEnabled;

    public RecordPaymentModal(
        IInvoiceService invoiceService,
        Invoice invoice,
        CodeAnastasyaPalette palette,
        TypographyRegistry typography,
        IDateProvider? dateProvider = null)
    {
        ArgumentNullException.ThrowIfNull(invoiceService);
        ArgumentNullException.ThrowIfNull(invoice);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(typography);

        _invoiceService = invoiceService;
        _invoice = invoice;
        _palette = palette;
        _typography = typography;

        var effectiveDateProvider = dateProvider ?? new SystemDateProvider();
        _baselineAmount = invoice.RemainingBalance.ToString("0.00", CultureInfo.InvariantCulture);
        _baselineDate = effectiveDateProvider.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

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
            Text = typography.FormatDisplayText("log payment"),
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

        var summarySub = new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            Font = typography.MicroLabel,
            ForeColor = palette.TextMuted,
            BackColor = palette.Background,
            Text = $"{invoice.InvoiceNumber} · REMAINING BALANCE: {invoice.CurrencySymbol}{invoice.RemainingBalance:N2}"
        };

        _bannerLabel.Dock = DockStyle.Top;
        _bannerLabel.Height = 28;
        _bannerLabel.Font = typography.MicroLabel;
        _bannerLabel.ForeColor = palette.Ink;
        _bannerLabel.BackColor = palette.Gray50;
        _bannerLabel.Visible = false;
        _bannerLabel.TextAlign = ContentAlignment.MiddleLeft;
        _bannerLabel.Padding = new Padding(8, 0, 8, 0);

        foreach (var f in new[] { _amountField, _dateField, _referenceField })
        {
            f.Dock = DockStyle.Top;
            f.ApplyTheme(palette, typography);
            f.AttachErrorProvider(_errorProvider);
            f.InputTextChanged += (_, _) =>
            {
                if (_dirtyTrackingEnabled)
                {
                    f.ClearError();
                    _bannerLabel.Visible = false;
                }
            };
        }

        _amountField.Value = _baselineAmount;
        _dateField.Value = _baselineDate;

        var methodSection = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            Padding = new Padding(0, 0, 22, 0),
            Margin = new Padding(0, 0, 0, 10),
            BackColor = palette.Background
        };
        var methodLbl = new Label
        {
            Text = "PAYMENT METHOD *",
            Dock = DockStyle.Top,
            Height = 18,
            Font = typography.MicroLabel,
            ForeColor = palette.TextMuted,
            BackColor = palette.Background
        };
        _methodBoxHost.Dock = DockStyle.Top;
        _methodBoxHost.Height = 32;
        _methodBoxHost.Padding = new Padding(8, 3, 8, 3);
        _methodBoxHost.Paint += (_, e) =>
            RoundedDrawing.FillAndDrawRounded(e.Graphics, _methodBoxHost.ClientRectangle, 6, palette.Gray50, palette.ControlBorder, 1f);
        _methodCombo.Dock = DockStyle.Fill;
        _methodCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _methodCombo.FlatStyle = FlatStyle.Flat;
        _methodCombo.Font = typography.InputMono;
        _methodCombo.BackColor = palette.Gray50;
        _methodCombo.ForeColor = palette.Ink;
        foreach (var method in Enum.GetValues<PaymentMethod>())
        {
            _methodCombo.Items.Add(method.ToString());
        }
        _methodCombo.SelectedIndex = _methodCombo.Items.IndexOf(_baselineMethod.ToString());
        _methodBoxHost.Controls.Add(_methodCombo);
        methodSection.Controls.Add(_methodBoxHost);
        methodSection.Controls.Add(methodLbl);

        _cancelBtn.Size = new Size(92, 36);
        _cancelBtn.ApplyTheme(palette, typography);
        _cancelBtn.Click += (_, _) => AttemptCancelClose();

        _submitBtn.Size = new Size(140, 36);
        _submitBtn.ApplyTheme(palette, typography);
        _submitBtn.Click += (_, _) => TrySubmit();

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 48,
            Padding = new Padding(0, 10, 0, 0),
            BackColor = palette.Background
        };
        footer.Controls.Add(_submitBtn);
        footer.Controls.Add(_cancelBtn);

        var bodyStack = new Panel { Dock = DockStyle.Top, AutoSize = true, BackColor = palette.Background, Padding = new Padding(0, 8, 0, 0) };
        bodyStack.Controls.Add(footer);
        bodyStack.Controls.Add(_referenceField);
        bodyStack.Controls.Add(methodSection);
        bodyStack.Controls.Add(_dateField);
        bodyStack.Controls.Add(_amountField);
        bodyStack.Controls.Add(_bannerLabel);

        Controls.Add(bodyStack);
        Controls.Add(summarySub);
        Controls.Add(headerPanel);

        _dirtyTrackingEnabled = true;
        ModalDialogHelper.ClampModalToWorkingArea(this, null, 440, 460);
    }

    public Invoice? UpdatedInvoice { get; private set; }

    public bool HasUnsavedChanges =>
        !string.Equals(_amountField.Value, _baselineAmount, StringComparison.Ordinal)
        || !string.Equals(_dateField.Value, _baselineDate, StringComparison.Ordinal)
        || !string.IsNullOrWhiteSpace(_referenceField.Value);

    internal void SetInputsForTest(string amount, string date, PaymentMethod method, string? reference = null)
    {
        _amountField.Value = amount;
        _dateField.Value = date;
        _methodCombo.SelectedIndex = _methodCombo.Items.IndexOf(method.ToString());
        _referenceField.Value = reference ?? string.Empty;
    }

    internal string? GetFieldErrorForTest(string field) => field switch
    {
        "amountPaid" => _amountField.ErrorMessage,
        "paymentDate" => _dateField.ErrorMessage,
        "referenceNo" => _referenceField.ErrorMessage,
        _ => null
    };

    public bool TrySubmit()
    {
        _errorProvider.Clear();
        _bannerLabel.Visible = false;
        _amountField.ClearError();
        _dateField.ClearError();
        _referenceField.ClearError();

        if (!decimal.TryParse(_amountField.Value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
        {
            _amountField.SetError("Enter a valid payment amount.");
            return false;
        }

        if (!DateOnly.TryParseExact(_dateField.Value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var payDate))
        {
            _dateField.SetError("Enter payment date as YYYY-MM-DD.");
            return false;
        }

        var method = Enum.TryParse<PaymentMethod>(_methodCombo.SelectedItem?.ToString(), out var parsed)
            ? parsed
            : PaymentMethod.BankTransfer;

        var res = _invoiceService.RecordPayment(_invoice.Id, new RecordPaymentRequest
        {
            AmountPaid = amount,
            PaymentDate = payDate,
            PaymentMethod = method,
            ReferenceNo = _referenceField.Value
        });

        if (res.IsSuccess && res.Data is not null)
        {
            UpdatedInvoice = res.Data;
            _dirtyTrackingEnabled = false;
            DialogResult = DialogResult.OK;
            Close();
            return true;
        }

        if (res.Error is not null)
        {
            if (string.Equals(res.Error.ErrorCode, ErrorCodes.OverpaymentNotAllowed, StringComparison.Ordinal))
            {
                _amountField.SetError(res.Error.Message);
            }

            if (res.Error.FieldErrors is not null)
            {
                foreach (var fe in res.Error.FieldErrors)
                {
                    if (fe.Field == "amountPaid") _amountField.SetError(fe.Message);
                    else if (fe.Field == "referenceNo") _referenceField.SetError(fe.Message);
                }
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

        if (keyData == Keys.Enter && !_methodCombo.DroppedDown)
        {
            TrySubmit();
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
