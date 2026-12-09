using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Forms.Modals;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.UI;

namespace StudioBench.Forms.Views;

/// <summary>
/// Stage 1 + Stage 2 Invoices ledger view (<c>Ctrl+4</c>, <c>CodeAnastasyaMinimal.md</c> §6.2):
/// multi-status &amp; overdue drill-down filters, dynamic Draft/Issued/Void actions,
/// payment history panel, <c>! OVERDUE</c> alert pills, and Light-theme A4 QuestPDF export.
/// </summary>
public sealed class InvoicesView : UserControl, IThemeableView
{
    private readonly IInvoiceService _invoiceService;
    private readonly IPdfExportService _pdfExportService;
    private readonly IClientService _clientService;
    private readonly IProjectService _projectService;
    private readonly IStudioService? _studioService;
    private readonly IReportExportService? _reportExportService;
    private readonly IDateProvider _dateProvider;
    private readonly IEventBus _eventBus;
    private readonly IDisposable _subscription;

    private readonly Label _titleLabel = new();
    private readonly Label _ledgerSectionLabel = new();
    private readonly Panel _ledgerRule = new();
    private readonly Panel _toolbarPanel = new();
    private readonly FlowLayoutPanel _filterBar = new();
    private readonly FlowLayoutPanel _reportExportBar = new();
    private readonly DateTimePicker _fromDatePicker = new();
    private readonly DateTimePicker _toDatePicker = new();
    private readonly Label _fromDateLabel = new() { Text = "from", AutoSize = true, Margin = new Padding(0, 10, 4, 0) };
    private readonly Label _toDateLabel = new() { Text = "to", AutoSize = true, Margin = new Padding(8, 10, 4, 0) };
    private readonly CheckBox _includeVoidedCheckBox = new() { Text = "include voided" };
    private readonly MonochromeButton _exportRevenueCsvButton = new() { Text = "export revenue csv ↗", Kind = MonochromeButtonKind.Secondary };
    private readonly Label _csvValidationLabel = new();
    private readonly MonochromeButton _newInvoiceButton = new() { Text = "new invoice", Kind = MonochromeButtonKind.Primary };
    private readonly Label _bannerLabel = new();

    private readonly SplitContainer _splitHost = new();
    private readonly DataGridView _grid = new();
    private readonly Label _emptyListLabel = new();

    private readonly Panel _detailPanel = new();
    private readonly Label _detailEmptyLabel = new();
    private readonly Panel _detailContent = new();
    private readonly Label _detailNumberLabel = new();
    private readonly Label _detailMetaLabel = new();
    private readonly StatusPillLabel _detailStatusPill = new();
    private readonly StatusPillLabel _detailOverduePill = new()
    {
        Text = "! OVERDUE",
        Variant = StatusBadgeVariant.CriticalAlert,
        Visible = false,
        Width = 128,
        Height = 24
    };
    private readonly Label _voidReasonLabel = new();
    private readonly FlowLayoutPanel _actionBar = new();
    private readonly MonochromeButton _editDraftBtn = new() { Text = "edit draft →", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _issueBtn = new() { Text = "issue →", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _logPaymentBtn = new() { Text = "log payment →", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _voidBtn = new() { Text = "void", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _exportPdfBtn = new() { Text = "export pdf ↗", Kind = MonochromeButtonKind.Secondary };

    private readonly Label _itemsSummaryHeader = new();
    private readonly FlowLayoutPanel _itemsList = new();

    private readonly Label _paymentsHeader = new();
    private readonly Panel _paymentsRule = new();
    private readonly FlowLayoutPanel _paymentsList = new();
    private readonly Label _paymentsEmptyLabel = new();
    private readonly Label _exportResultLabel = new();

    private readonly Dictionary<string, MonochromeFilterPill> _filterButtons = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, string> _clientNameLookup = [];
    private readonly List<Invoice> _allInvoices = [];
    private readonly List<Invoice> _visibleInvoices = [];
    private readonly List<Payment> _selectedPayments = [];

    private Invoice? _selectedInvoice;
    private string? _activePreset = "ALL";
    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private TypographyRegistry? _typography;
    private bool _reducedMotion;
    private bool _isOverdueAlertActive;
    private int _hoveredRowIndex = -1;
    private bool _suppressSelectionChange;
    private string? _csvOutputPathOverride;

    public InvoicesView(
        IInvoiceService invoiceService,
        IPdfExportService pdfExportService,
        IClientService clientService,
        IProjectService projectService,
        IEventBus eventBus,
        IDateProvider? dateProvider = null,
        IStudioService? studioService = null,
        IReportExportService? reportExportService = null)
    {
        ArgumentNullException.ThrowIfNull(invoiceService);
        ArgumentNullException.ThrowIfNull(pdfExportService);
        ArgumentNullException.ThrowIfNull(clientService);
        ArgumentNullException.ThrowIfNull(projectService);
        ArgumentNullException.ThrowIfNull(eventBus);

        _invoiceService = invoiceService;
        _pdfExportService = pdfExportService;
        _clientService = clientService;
        _projectService = projectService;
        _studioService = studioService;
        _reportExportService = reportExportService;
        _eventBus = eventBus;
        _dateProvider = dateProvider ?? new SystemDateProvider();

        DoubleBuffered = true;
        AutoScroll = true;
        Dock = DockStyle.Fill;
        Padding = new Padding(24, 16, 24, 24);

        _titleLabel.Dock = DockStyle.Top;
        _titleLabel.Height = 52;
        _titleLabel.TextAlign = ContentAlignment.BottomLeft;

        _ledgerSectionLabel.Dock = DockStyle.Top;
        _ledgerSectionLabel.Height = 28;
        _ledgerSectionLabel.TextAlign = ContentAlignment.BottomLeft;

        _ledgerRule.Dock = DockStyle.Top;
        _ledgerRule.Height = 1;

        _toolbarPanel.Dock = DockStyle.Top;
        _toolbarPanel.Height = 118;
        _toolbarPanel.Padding = new Padding(0, 10, 0, 8);

        _filterBar.Location = new Point(0, 10);
        _filterBar.Size = new Size(760, 56);
        _filterBar.FlowDirection = FlowDirection.LeftToRight;
        _filterBar.WrapContents = true;

        ConfigureRevenueExportControls();

        AddFilterPill("ALL", "ALL");
        AddFilterPill("UnpaidOnly", "UNPAID/OPEN");
        AddFilterPill("OverdueOnly", "OVERDUE");
        AddFilterPill("Draft", "DRAFT");
        AddFilterPill("Unpaid", "UNPAID");
        AddFilterPill("Partial", "PARTIAL");
        AddFilterPill("Paid", "PAID");
        AddFilterPill("Void", "VOID");

        _newInvoiceButton.Size = new Size(128, 36);
        _newInvoiceButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _newInvoiceButton.Location = new Point(Math.Max(640, _toolbarPanel.Width - _newInvoiceButton.Width), 14);
        _newInvoiceButton.Click += (_, _) => OpenNewInvoiceModal();

        _toolbarPanel.SizeChanged += (_, _) =>
        {
            var ctaX = Math.Max(320, _toolbarPanel.Width - _newInvoiceButton.Width);
            _newInvoiceButton.Location = new Point(ctaX, 14);
            var barWidth = Math.Max(220, ctaX - 16);
            var preferred = _filterBar.GetPreferredSize(new Size(barWidth, 0));
            var barHeight = Math.Max(34, preferred.Height + 6);
            _filterBar.Size = new Size(barWidth, barHeight);
            var exportWidth = Math.Max(280, _toolbarPanel.ClientSize.Width);
            var preferredExport = _reportExportBar.GetPreferredSize(new Size(exportWidth, 0));
            var exportHeight = Math.Max(38, preferredExport.Height + 4);
            _reportExportBar.Size = new Size(exportWidth, exportHeight);
            _reportExportBar.Location = new Point(0, barHeight + 14);
            _toolbarPanel.Height = Math.Max(110, barHeight + exportHeight + 22);
        };

        _toolbarPanel.Controls.Add(_filterBar);
        _toolbarPanel.Controls.Add(_reportExportBar);
        _toolbarPanel.Controls.Add(_newInvoiceButton);

        _bannerLabel.Dock = DockStyle.Top;
        _bannerLabel.Height = 28;
        _bannerLabel.Visible = false;
        _bannerLabel.TextAlign = ContentAlignment.MiddleLeft;
        _bannerLabel.Padding = new Padding(8, 0, 8, 0);

        ConfigureGridColumns();
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AutoGenerateColumns = false;
        _grid.SelectionChanged += OnGridSelectionChanged;
        _grid.CellDoubleClick += OnGridCellDoubleClick;
        _grid.CellMouseEnter += OnGridCellMouseEnter;
        _grid.CellMouseLeave += OnGridCellMouseLeave;
        _grid.HandleCreated += (_, _) =>
        {
            if (_typography is not null)
            {
                HairlineGridStyler.Apply(_grid, _palette, _typography);
            }
        };

        _emptyListLabel.Dock = DockStyle.Top;
        _emptyListLabel.Height = 44;
        _emptyListLabel.Text = "No invoices match the selected filter.";
        _emptyListLabel.TextAlign = ContentAlignment.MiddleLeft;
        _emptyListLabel.Visible = false;

        var leftPane = new Panel { Dock = DockStyle.Fill };
        leftPane.Controls.Add(_grid);
        leftPane.Controls.Add(_emptyListLabel);

        BuildDetailPane();

        _splitHost.Dock = DockStyle.Fill;
        _splitHost.Size = new Size(920, 480);
        _splitHost.Orientation = Orientation.Vertical;
        _splitHost.SplitterWidth = 1;
        _splitHost.Panel1MinSize = 40;
        _splitHost.Panel2MinSize = 40;
        _splitHost.Panel1.Controls.Add(leftPane);
        _splitHost.Panel2.Controls.Add(_detailPanel);
        _splitHost.SizeChanged += (_, _) => UpdateSplitDistance();

        Controls.Add(_splitHost);
        Controls.Add(_bannerLabel);
        Controls.Add(_toolbarPanel);
        Controls.Add(_ledgerRule);
        Controls.Add(_ledgerSectionLabel);
        Controls.Add(_titleLabel);

        _subscription = _eventBus.SubscribeAll(OnDomainEventReceived);
        RefreshInvoices();
    }

    public bool HasUnsavedChanges => false;

    public string? ActivePreset => _activePreset;

    internal IReadOnlyList<Invoice> LoadedInvoices => _visibleInvoices;

    internal Invoice? SelectedInvoice => _selectedInvoice;

    internal IReadOnlyList<Payment> SelectedPayments => _selectedPayments;

    internal bool IsOverdueAlertBadgeVisibleForTest => _isOverdueAlertActive;

    internal string ExportResultTextForTest => _exportResultLabel.Text;

    internal string CsvValidationTextForTest => _csvValidationLabel.Text;

    internal void SetRevenueExportInputsForTest(DateOnly fromDate, DateOnly toDate, bool includeVoided)
    {
        _fromDatePicker.Value = fromDate.ToDateTime(TimeOnly.MinValue);
        _toDatePicker.Value = toDate.ToDateTime(TimeOnly.MinValue);
        _includeVoidedCheckBox.Checked = includeVoided;
    }

    internal void TriggerRevenueCsvExportForTest(string outputPath)
    {
        _csvOutputPathOverride = outputPath;
        try
        {
            _exportRevenueCsvButton.PerformClick();
        }
        finally
        {
            _csvOutputPathOverride = null;
        }
    }

    public void SetPresetFilter(string? preset)
    {
        _activePreset = string.IsNullOrWhiteSpace(preset) ? "ALL" : preset;
        UpdateFilterPillStates();
        ApplyFilterAndBind();
    }

    public void SetReducedMotion(bool reducedMotion)
    {
        _reducedMotion = reducedMotion;
        if (_typography is not null)
        {
            _detailStatusPill.ApplyTheme(_palette, _typography, _reducedMotion);
            _detailOverduePill.ApplyTheme(_palette, _typography, _reducedMotion);
        }
    }

    public void RefreshInvoices()
    {
        _bannerLabel.Visible = false;

        _clientNameLookup.Clear();
        var clientRes = _clientService.ListClients(search: null, includeArchived: true);
        if (clientRes.IsSuccess && clientRes.Data is not null)
        {
            foreach (var c in clientRes.Data)
            {
                _clientNameLookup[c.Id] = c.FullName;
            }
        }

        var invRes = _invoiceService.ListInvoices();
        if (!invRes.IsSuccess || invRes.Data is null)
        {
            ShowBanner(invRes.Error?.Message ?? "Unable to load invoices.");
            return;
        }

        _allInvoices.Clear();
        _allInvoices.AddRange(invRes.Data);
        ApplyFilterAndBind();
    }

    public void OpenNewInvoiceModal()
    {
        if (_typography is null)
        {
            return;
        }

        using var modal = new InvoiceEditorModal(
            _invoiceService,
            _clientService,
            _projectService,
            _palette,
            _typography,
            _dateProvider,
            currencySymbol: ResolveStudioCurrencySymbol());
        ModalDialogHelper.ClampModalToWorkingArea(modal, FindForm(), 620, 660);
        if (ModalDialogHelper.ShowWithBackdrop(modal, FindForm()) == DialogResult.OK && modal.SavedInvoice is not null)
        {
            RefreshInvoices();
            SelectInvoiceByIdForTest(modal.SavedInvoice.Id);
        }
    }

    public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        _palette = palette;
        _typography = typography;
        BackColor = palette.Background;
        _toolbarPanel.BackColor = palette.Background;
        _filterBar.BackColor = palette.Background;
        _splitHost.BackColor = palette.Gray200;
        _splitHost.Panel1.BackColor = palette.Background;
        _splitHost.Panel2.BackColor = palette.Background;
        _detailPanel.BackColor = palette.Background;
        _detailContent.BackColor = palette.Background;
        _actionBar.BackColor = palette.Background;
        _itemsList.BackColor = palette.Background;
        _paymentsList.BackColor = palette.Background;

        _titleLabel.Font = typography.PageTitle;
        _titleLabel.ForeColor = palette.Ink;
        _titleLabel.BackColor = palette.Background;
        _titleLabel.Text = typography.FormatDisplayText("invoices");

        _ledgerSectionLabel.Font = typography.SectionHeader;
        _ledgerSectionLabel.ForeColor = palette.TextMuted;
        _ledgerSectionLabel.BackColor = palette.Background;
        _ledgerSectionLabel.Text = typography.FormatDisplayText("01 — ledger");
        _ledgerRule.BackColor = palette.Gray200;

        foreach (var pill in _filterButtons.Values)
        {
            pill.ApplyTheme(palette, typography);
        }

        _newInvoiceButton.ApplyTheme(palette, typography);
        _exportRevenueCsvButton.ApplyTheme(palette, typography);
        _reportExportBar.BackColor = palette.Background;
        _reportExportBar.ForeColor = palette.Ink;
        _fromDatePicker.Font = typography.SmallUI;
        _fromDatePicker.ForeColor = palette.Ink;
        _fromDatePicker.BackColor = palette.Background;
        _toDatePicker.Font = typography.SmallUI;
        _toDatePicker.ForeColor = palette.Ink;
        _toDatePicker.BackColor = palette.Background;
        _includeVoidedCheckBox.Font = typography.SmallUI;
        _includeVoidedCheckBox.ForeColor = palette.Ink;
        _includeVoidedCheckBox.BackColor = palette.Background;
        _csvValidationLabel.Font = typography.MicroLabel;
        _csvValidationLabel.ForeColor = palette.Ink;
        _csvValidationLabel.BackColor = palette.Background;
        _fromDateLabel.Font = typography.SmallUI;
        _fromDateLabel.ForeColor = palette.Ink;
        _fromDateLabel.BackColor = palette.Background;
        _toDateLabel.Font = typography.SmallUI;
        _toDateLabel.ForeColor = palette.Ink;
        _toDateLabel.BackColor = palette.Background;
        _bannerLabel.Font = typography.MicroLabel;
        _bannerLabel.ForeColor = palette.Ink;
        _bannerLabel.BackColor = palette.Gray50;

        _emptyListLabel.Font = typography.BodyUI;
        _emptyListLabel.ForeColor = palette.Gray500;
        _detailEmptyLabel.Font = typography.BodyUI;
        _detailEmptyLabel.ForeColor = palette.Gray500;

        _detailNumberLabel.Font = typography.Heading2;
        _detailNumberLabel.ForeColor = palette.Ink;
        _detailMetaLabel.Font = typography.MicroLabel;
        _detailMetaLabel.ForeColor = palette.TextMuted;
        _voidReasonLabel.Font = typography.SmallUI;
        _voidReasonLabel.ForeColor = palette.TextMuted;

        _editDraftBtn.ApplyTheme(palette, typography);
        _issueBtn.ApplyTheme(palette, typography);
        _logPaymentBtn.ApplyTheme(palette, typography);
        _voidBtn.ApplyTheme(palette, typography);
        _exportPdfBtn.ApplyTheme(palette, typography);

        _itemsSummaryHeader.Font = typography.MicroLabel;
        _itemsSummaryHeader.ForeColor = palette.TextMuted;

        _paymentsHeader.Font = typography.SectionHeader;
        _paymentsHeader.ForeColor = palette.TextMuted;
        _paymentsHeader.Text = typography.FormatDisplayText("02 — payments & export");
        _paymentsRule.BackColor = palette.Gray200;
        _paymentsEmptyLabel.Font = typography.SmallUI;
        _paymentsEmptyLabel.ForeColor = palette.Gray500;
        _exportResultLabel.Font = typography.MicroLabel;
        _exportResultLabel.ForeColor = palette.Ink;

        HairlineGridStyler.Apply(_grid, palette, typography);
        ApplyGridColumnTypography(palette, typography);
        RenderSelectedInvoiceDetail();
    }

    public bool TrySaveChanges() => true;

    public void DiscardChanges()
    {
    }

    internal bool SelectInvoiceByIdForTest(int invoiceId)
    {
        var idx = _visibleInvoices.FindIndex(i => i.Id == invoiceId);
        if (idx < 0)
        {
            return false;
        }

        if (_grid.Rows.Count > idx)
        {
            _suppressSelectionChange = true;
            _grid.ClearSelection();
            _grid.Rows[idx].Selected = true;
            if (_grid.Columns.Count > 0 && _grid.Visible)
            {
                _grid.CurrentCell = _grid.Rows[idx].Cells[0];
            }
            _suppressSelectionChange = false;
        }

        _selectedInvoice = _visibleInvoices[idx];
        RenderSelectedInvoiceDetail();
        return true;
    }

    internal bool ClickIssueSelectedForTest() => ExecuteIssueSelected();

    internal bool RecordPaymentForTest(RecordPaymentRequest request)
    {
        if (_selectedInvoice is null) return false;
        var res = _invoiceService.RecordPayment(_selectedInvoice.Id, request);
        if (!res.IsSuccess)
        {
            ShowBanner(res.Error?.Message ?? "Unable to record payment.");
            return false;
        }

        RefreshInvoices();
        return true;
    }

    internal bool VoidSelectedForTest(string? reason = null)
    {
        if (_selectedInvoice is null) return false;
        var res = _invoiceService.VoidInvoice(_selectedInvoice.Id, reason);
        if (!res.IsSuccess)
        {
            ShowBanner(res.Error?.Message ?? "Unable to void invoice.");
            return false;
        }

        RefreshInvoices();
        return true;
    }

    internal ServiceResult<ExportResult> ExportSelectedPdfForTest(string outputPath)
    {
        if (_selectedInvoice is null)
        {
            return ServiceResult<ExportResult>.Fail(ErrorCodes.NotFound, "No invoice selected.");
        }

        var res = _pdfExportService.ExportInvoicePdf(_selectedInvoice.Id, outputPath);
        ApplyPdfExportResult(res);
        return res;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _subscription.Dispose();
        }
        base.Dispose(disposing);
    }

    private void AddFilterPill(string key, string label)
    {
        var pill = new MonochromeFilterPill(label, () => SetPresetFilter(key));
        _filterButtons[key] = pill;
        _filterBar.Controls.Add(pill);
        UpdateFilterPillStates();
    }

    private void UpdateFilterPillStates()
    {
        foreach (var (key, pill) in _filterButtons)
        {
            pill.SetSelected(string.Equals(key, _activePreset ?? "ALL", StringComparison.OrdinalIgnoreCase));
        }
    }

    private void ConfigureRevenueExportControls()
    {
        var today = _dateProvider.Today;
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        _fromDatePicker.Format = DateTimePickerFormat.Custom;
        _fromDatePicker.CustomFormat = "yyyy-MM-dd";
        _fromDatePicker.Width = 124;
        _fromDatePicker.AccessibleName = "Revenue export start date";
        _fromDatePicker.Value = monthStart.ToDateTime(TimeOnly.MinValue);
        _toDatePicker.Format = DateTimePickerFormat.Custom;
        _toDatePicker.CustomFormat = "yyyy-MM-dd";
        _toDatePicker.Width = 124;
        _toDatePicker.AccessibleName = "Revenue export end date";
        _toDatePicker.Value = today.ToDateTime(TimeOnly.MinValue);
        _includeVoidedCheckBox.AutoSize = true;
        _includeVoidedCheckBox.AccessibleName = "Include voided invoices";
        _includeVoidedCheckBox.Margin = new Padding(4, 8, 4, 0);
        _includeVoidedCheckBox.Enabled = _reportExportService is not null;
        _exportRevenueCsvButton.Size = new Size(164, 32);
        _exportRevenueCsvButton.AccessibleName = "Export revenue CSV";
        _exportRevenueCsvButton.Margin = new Padding(4, 2, 4, 2);
        _exportRevenueCsvButton.Enabled = _reportExportService is not null;
        _exportRevenueCsvButton.Click += (_, _) => PromptAndExportRevenueCsv();

        _csvValidationLabel.AutoSize = true;
        _csvValidationLabel.Visible = false;
        _csvValidationLabel.Margin = new Padding(4, 9, 0, 0);

        _reportExportBar.Location = new Point(0, 58);
        _reportExportBar.Size = new Size(760, 42);
        _reportExportBar.FlowDirection = FlowDirection.LeftToRight;
        _reportExportBar.WrapContents = true;
        _reportExportBar.Controls.AddRange(
        [
            _fromDateLabel,
            _fromDatePicker,
            _toDateLabel,
            _toDatePicker,
            _includeVoidedCheckBox,
            _exportRevenueCsvButton,
            _csvValidationLabel
        ]);
    }

    private void ConfigureGridColumns()
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColNumber", HeaderText = "INVOICE #", Width = 124 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColClient", HeaderText = "CLIENT", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, FillWeight = 28 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColDue", HeaderText = "DUE", Width = 96 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColTotal", HeaderText = "TOTAL", Width = 104 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColBalance", HeaderText = "BALANCE", Width = 104 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColStatus", HeaderText = "STATUS", Width = 134 });
    }

    private void ApplyGridColumnTypography(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        foreach (var colName in new[] { "ColNumber", "ColDue", "ColTotal", "ColBalance" })
        {
            if (_grid.Columns[colName] is { } col)
            {
                col.DefaultCellStyle.Font = typography.InputMono;
            }
        }

        if (_grid.Columns["ColTotal"] is { } totCol)
            totCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        if (_grid.Columns["ColBalance"] is { } balCol)
            balCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        if (_grid.Columns["ColDue"] is { } dueCol)
            dueCol.DefaultCellStyle.ForeColor = palette.TextMuted;
        if (_grid.Columns["ColStatus"] is { } statusCol)
            statusCol.DefaultCellStyle.Font = typography.MicroLabel;
    }

    private void BuildDetailPane()
    {
        _detailPanel.Dock = DockStyle.Fill;
        _detailPanel.AutoScroll = true;
        _detailPanel.Padding = new Padding(18, 4, 4, 16);

        _detailEmptyLabel.Dock = DockStyle.Top;
        _detailEmptyLabel.Height = 48;
        _detailEmptyLabel.Text = "Select an invoice to view details, log payments, void, or export A4 PDF.";
        _detailEmptyLabel.TextAlign = ContentAlignment.MiddleLeft;

        _detailContent.Dock = DockStyle.Fill;
        _detailContent.AutoScroll = true;

        var headerBox = new Panel { Dock = DockStyle.Top, Height = 86 };
        _detailNumberLabel.Location = new Point(0, 0);
        _detailNumberLabel.Size = new Size(260, 28);
        _detailStatusPill.Location = new Point(0, 32);
        _detailStatusPill.Width = 114;
        _detailOverduePill.Location = new Point(122, 31);

        _detailMetaLabel.Location = new Point(0, 62);
        _detailMetaLabel.Size = new Size(460, 20);
        _detailMetaLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _detailMetaLabel.AutoEllipsis = true;

        headerBox.Controls.Add(_detailNumberLabel);
        headerBox.Controls.Add(_detailMetaLabel);
        headerBox.Controls.Add(_detailStatusPill);
        headerBox.Controls.Add(_detailOverduePill);

        _voidReasonLabel.Dock = DockStyle.Top;
        _voidReasonLabel.Height = 22;
        _voidReasonLabel.Visible = false;

        _actionBar.Dock = DockStyle.Top;
        _actionBar.AutoSize = true;
        _actionBar.FlowDirection = FlowDirection.LeftToRight;
        _actionBar.WrapContents = true;
        _actionBar.Padding = new Padding(0, 6, 0, 10);

        ConfigureActionButton(_editDraftBtn, 108, (_, _) => OpenEditDraftModal());
        ConfigureActionButton(_issueBtn, 92, (_, _) => ExecuteIssueSelected());
        ConfigureActionButton(_logPaymentBtn, 128, (_, _) => OpenRecordPaymentModal());
        ConfigureActionButton(_voidBtn, 72, (_, _) => OpenVoidModal());
        ConfigureActionButton(_exportPdfBtn, 124, (_, _) => PromptAndExportPdf());

        _actionBar.Controls.AddRange([_editDraftBtn, _issueBtn, _logPaymentBtn, _voidBtn, _exportPdfBtn]);

        _itemsSummaryHeader.Dock = DockStyle.Top;
        _itemsSummaryHeader.Height = 22;
        _itemsSummaryHeader.Text = "LINE ITEMS";

        _itemsList.Dock = DockStyle.Top;
        _itemsList.AutoSize = true;
        _itemsList.FlowDirection = FlowDirection.TopDown;
        _itemsList.WrapContents = false;
        _itemsList.Padding = new Padding(0, 2, 0, 10);

        _paymentsHeader.Dock = DockStyle.Top;
        _paymentsHeader.Height = 28;
        _paymentsHeader.TextAlign = ContentAlignment.BottomLeft;
        _paymentsRule.Dock = DockStyle.Top;
        _paymentsRule.Height = 1;

        _paymentsList.Dock = DockStyle.Top;
        _paymentsList.AutoSize = true;
        _paymentsList.FlowDirection = FlowDirection.TopDown;
        _paymentsList.WrapContents = false;
        _paymentsList.Padding = new Padding(0, 6, 0, 8);

        _paymentsEmptyLabel.AutoSize = true;
        _paymentsEmptyLabel.Text = "No payments logged.";

        _exportResultLabel.Dock = DockStyle.Top;
        _exportResultLabel.Height = 26;
        _exportResultLabel.Visible = false;
        _exportResultLabel.AutoEllipsis = true;

        _detailContent.Controls.Add(_exportResultLabel);
        _detailContent.Controls.Add(_paymentsList);
        _detailContent.Controls.Add(_paymentsRule);
        _detailContent.Controls.Add(_paymentsHeader);
        _detailContent.Controls.Add(_itemsList);
        _detailContent.Controls.Add(_itemsSummaryHeader);
        _detailContent.Controls.Add(_actionBar);
        _detailContent.Controls.Add(_voidReasonLabel);
        _detailContent.Controls.Add(headerBox);

        _detailPanel.Controls.Add(_detailContent);
        _detailPanel.Controls.Add(_detailEmptyLabel);
    }

    private static void ConfigureActionButton(MonochromeButton btn, int width, EventHandler onClick)
    {
        btn.Size = new Size(width, 30);
        btn.Margin = new Padding(0, 0, 6, 6);
        btn.Click += onClick;
    }

    private void UpdateSplitDistance()
    {
        if (_splitHost.Width <= _splitHost.Panel1MinSize + _splitHost.Panel2MinSize + 8)
        {
            return;
        }

        var desired = Math.Clamp(
            (int)Math.Round(_splitHost.Width * 0.56),
            _splitHost.Panel1MinSize,
            _splitHost.Width - _splitHost.Panel2MinSize - _splitHost.SplitterWidth);
        if (_splitHost.SplitterDistance != desired)
        {
            _splitHost.SplitterDistance = desired;
        }
    }

    private void ApplyFilterAndBind()
    {
        var key = _activePreset ?? "ALL";
        IEnumerable<Invoice> query = _allInvoices;

        if (string.Equals(key, "UnpaidOnly", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(i => i.Status is InvoiceStatus.Unpaid or InvoiceStatus.Partial or InvoiceStatus.Overdue);
        }
        else if (string.Equals(key, "OverdueOnly", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(i => i.Status == InvoiceStatus.Overdue || i.IsOverdue);
        }
        else if (!string.Equals(key, "ALL", StringComparison.OrdinalIgnoreCase) &&
                 Enum.TryParse<InvoiceStatus>(key, ignoreCase: true, out var statusFilter))
        {
            query = query.Where(i => i.Status == statusFilter);
        }

        _visibleInvoices.Clear();
        _visibleInvoices.AddRange(query);

        var prevId = _selectedInvoice?.Id;
        _hoveredRowIndex = -1;
        _suppressSelectionChange = true;
        _grid.Rows.Clear();

        foreach (var inv in _visibleInvoices)
        {
            var clientName = _clientNameLookup.TryGetValue(inv.ClientId, out var cName)
                ? cName
                : $"Client #{inv.ClientId}";
            _grid.Rows.Add(
                inv.InvoiceNumber,
                clientName,
                inv.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                FormatMoney(inv, inv.TotalAmount),
                FormatMoney(inv, inv.RemainingBalance),
                FormatStatusGridLabel(inv));
        }

        _emptyListLabel.Visible = _visibleInvoices.Count == 0;
        _grid.Visible = _visibleInvoices.Count > 0;

        if (_visibleInvoices.Count > 0)
        {
            var match = prevId.HasValue ? _visibleInvoices.FindIndex(i => i.Id == prevId.Value) : 0;
            var targetIdx = match >= 0 ? match : 0;
            if (_grid.Rows.Count > targetIdx)
            {
                _grid.ClearSelection();
                _grid.Rows[targetIdx].Selected = true;
                if (_grid.Columns.Count > 0 && _grid.Visible)
                {
                    _grid.CurrentCell = _grid.Rows[targetIdx].Cells[0];
                }
            }
            _selectedInvoice = _visibleInvoices[targetIdx];
        }
        else
        {
            _selectedInvoice = null;
        }
        _suppressSelectionChange = false;

        RenderSelectedInvoiceDetail();
    }

    private void RenderSelectedInvoiceDetail()
    {
        _exportResultLabel.Visible = false;

        if (_selectedInvoice is null)
        {
            _isOverdueAlertActive = false;
            _detailOverduePill.Visible = false;
            _detailContent.Visible = false;
            _detailEmptyLabel.Visible = true;
            _selectedPayments.Clear();
            return;
        }

        var inv = _selectedInvoice;
        _detailEmptyLabel.Visible = false;
        _detailContent.Visible = true;

        var clientName = _clientNameLookup.TryGetValue(inv.ClientId, out var cName)
            ? cName
            : $"Client #{inv.ClientId}";

        _detailNumberLabel.Text = inv.InvoiceNumber;
        _detailMetaLabel.Text =
            $"{clientName} · ISSUE {inv.IssueDate:yyyy-MM-dd} · DUE {inv.DueDate:yyyy-MM-dd} · BAL {FormatMoney(inv, inv.RemainingBalance)}";

        _detailStatusPill.Text = inv.Status switch
        {
            InvoiceStatus.Paid => "✓ PAID",
            _ => inv.Status.ToString().ToUpperInvariant()
        };
        _detailStatusPill.Variant = inv.Status switch
        {
            InvoiceStatus.Overdue => StatusBadgeVariant.CriticalAlert,
            InvoiceStatus.Unpaid or InvoiceStatus.Partial => StatusBadgeVariant.ClientActive,
            InvoiceStatus.Void => StatusBadgeVariant.InvoiceVoid,
            InvoiceStatus.Draft => StatusBadgeVariant.ClientArchived,
            _ => StatusBadgeVariant.Neutral
        };

        var showOverdueAlert = inv.Status == InvoiceStatus.Overdue || inv.IsOverdue;
        _isOverdueAlertActive = showOverdueAlert;
        _detailOverduePill.Visible = inv.Status == InvoiceStatus.Partial && inv.IsOverdue;

        _voidReasonLabel.Visible = inv.Status == InvoiceStatus.Void && !string.IsNullOrWhiteSpace(inv.VoidReason);
        _voidReasonLabel.Text = _voidReasonLabel.Visible ? $"Void reason: {inv.VoidReason}" : string.Empty;

        _editDraftBtn.Visible = inv.Status == InvoiceStatus.Draft;
        _issueBtn.Visible = inv.Status == InvoiceStatus.Draft;
        _logPaymentBtn.Visible = inv.Status is InvoiceStatus.Unpaid or InvoiceStatus.Partial or InvoiceStatus.Overdue;
        _voidBtn.Visible = inv.Status is InvoiceStatus.Draft or InvoiceStatus.Unpaid or InvoiceStatus.Overdue && inv.AmountPaid == 0m;
        _exportPdfBtn.Visible = inv.Status is not (InvoiceStatus.Draft or InvoiceStatus.Void);

        if (_typography is not null)
        {
            _detailStatusPill.ApplyTheme(_palette, _typography, _reducedMotion);
            _detailOverduePill.ApplyTheme(_palette, _typography, _reducedMotion);
        }

        RenderItemsSummary(inv);
        LoadAndRenderPayments(inv.Id);
    }

    private void RenderItemsSummary(Invoice inv)
    {
        _itemsList.SuspendLayout();
        ClearFlowControls(_itemsList);
        var width = Math.Max(220, _detailPanel.ClientSize.Width - 36);
        foreach (var item in inv.Items)
        {
            var lineLabel = new Label
            {
                Width = width,
                Height = 22,
                Text = $"{item.Description}  ({item.Quantity} × {FormatMoney(inv, item.UnitPrice)} = {FormatMoney(inv, item.LineTotal)})",
                ForeColor = _palette.Ink,
                BackColor = _palette.Background
            };
            if (_typography is not null)
            {
                lineLabel.Font = _typography.SmallUI;
            }
            _itemsList.Controls.Add(lineLabel);
        }
        _itemsList.ResumeLayout();
    }

    private void LoadAndRenderPayments(int invoiceId)
    {
        var payRes = _invoiceService.ListInvoicePayments(invoiceId);
        _selectedPayments.Clear();
        if (payRes.IsSuccess && payRes.Data is not null)
        {
            _selectedPayments.AddRange(payRes.Data);
        }

        _paymentsList.SuspendLayout();
        ClearFlowControls(_paymentsList, preserve: _paymentsEmptyLabel);
        if (_selectedPayments.Count == 0)
        {
            _paymentsList.Controls.Add(_paymentsEmptyLabel);
        }
        else
        {
            var width = Math.Max(220, _detailPanel.ClientSize.Width - 36);
            foreach (var p in _selectedPayments)
            {
                var payLabel = new Label
                {
                    Width = width,
                    Height = 22,
                    Text = $"{p.PaymentDate:yyyy-MM-dd} · {p.PaymentMethod} · {(_selectedInvoice?.CurrencySymbol ?? "₱")}{p.AmountPaid:N2}" +
                           (string.IsNullOrWhiteSpace(p.ReferenceNo) ? string.Empty : $" · REF {p.ReferenceNo}"),
                    ForeColor = _palette.Ink,
                    BackColor = _palette.Background
                };
                if (_typography is not null)
                {
                    payLabel.Font = _typography.InputMono;
                }
                _paymentsList.Controls.Add(payLabel);
            }
        }
        _paymentsList.ResumeLayout();
    }

    private static void ClearFlowControls(FlowLayoutPanel panel, Control? preserve = null)
    {
        for (var i = panel.Controls.Count - 1; i >= 0; i--)
        {
            var c = panel.Controls[i];
            panel.Controls.RemoveAt(i);
            if (!ReferenceEquals(c, preserve))
            {
                c.Dispose();
            }
        }
    }

    private void OnGridSelectionChanged(object? sender, EventArgs e)
    {
        if (_suppressSelectionChange)
        {
            return;
        }

        var idx = _grid.SelectedRows.Count > 0
            ? _grid.SelectedRows[0].Index
            : _grid.CurrentRow?.Index ?? -1;
        if (idx >= 0 && idx < _visibleInvoices.Count)
        {
            _selectedInvoice = _visibleInvoices[idx];
            RenderSelectedInvoiceDetail();
        }
    }

    private void OnGridCellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0 && e.RowIndex < _visibleInvoices.Count)
        {
            _selectedInvoice = _visibleInvoices[e.RowIndex];
            if (_selectedInvoice.Status == InvoiceStatus.Draft)
            {
                OpenEditDraftModal();
            }
        }
    }

    private void OnGridCellMouseEnter(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0 && e.RowIndex < _grid.Rows.Count)
        {
            if (_hoveredRowIndex >= 0 && _hoveredRowIndex < _grid.Rows.Count)
            {
                _grid.Rows[_hoveredRowIndex].DefaultCellStyle.BackColor = _palette.Background;
            }
            _hoveredRowIndex = e.RowIndex;
            _grid.Rows[_hoveredRowIndex].DefaultCellStyle.BackColor = _palette.HoverRowBack;
        }
    }

    private void OnGridCellMouseLeave(object? sender, DataGridViewCellEventArgs e)
    {
        if (_hoveredRowIndex >= 0 && _hoveredRowIndex < _grid.Rows.Count)
        {
            _grid.Rows[_hoveredRowIndex].DefaultCellStyle.BackColor = _palette.Background;
        }
        _hoveredRowIndex = -1;
    }

    private void OpenEditDraftModal()
    {
        if (_typography is null || _selectedInvoice is null || _selectedInvoice.Status != InvoiceStatus.Draft)
        {
            return;
        }

        using var modal = new InvoiceEditorModal(
            _invoiceService,
            _clientService,
            _projectService,
            _palette,
            _typography,
            _dateProvider,
            _selectedInvoice,
            currencySymbol: ResolveStudioCurrencySymbol());
        ModalDialogHelper.ClampModalToWorkingArea(modal, FindForm(), 620, 660);
        if (ModalDialogHelper.ShowWithBackdrop(modal, FindForm()) == DialogResult.OK)
        {
            RefreshInvoices();
        }
    }

    private bool ExecuteIssueSelected()
    {
        if (_selectedInvoice is null)
        {
            return false;
        }

        _bannerLabel.Visible = false;
        var res = _invoiceService.IssueInvoice(_selectedInvoice.Id);
        if (!res.IsSuccess)
        {
            ShowBanner(res.Error?.Message ?? "Unable to issue invoice.");
            return false;
        }

        var id = res.Data!.Id;
        RefreshInvoices();
        SelectInvoiceByIdForTest(id);
        return true;
    }

    private void OpenRecordPaymentModal()
    {
        if (_typography is null || _selectedInvoice is null)
        {
            return;
        }

        using var modal = new RecordPaymentModal(_invoiceService, _selectedInvoice, _palette, _typography, _dateProvider);
        ModalDialogHelper.ClampModalToWorkingArea(modal, FindForm(), 440, 460);
        if (ModalDialogHelper.ShowWithBackdrop(modal, FindForm()) == DialogResult.OK)
        {
            RefreshInvoices();
        }
    }

    private void OpenVoidModal()
    {
        if (_typography is null || _selectedInvoice is null)
        {
            return;
        }

        using var modal = new VoidInvoiceModal(_invoiceService, _selectedInvoice, _palette, _typography);
        ModalDialogHelper.ClampModalToWorkingArea(modal, FindForm(), 460, 340);
        if (ModalDialogHelper.ShowWithBackdrop(modal, FindForm()) == DialogResult.OK)
        {
            RefreshInvoices();
        }
    }

    private void PromptAndExportPdf()
    {
        if (_selectedInvoice is null)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Export Branded Invoice PDF",
            Filter = "PDF document (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            FileName = $"{_selectedInvoice.InvoiceNumber}.pdf",
            AddExtension = true,
            OverwritePrompt = true
        };

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            ApplyPdfExportResult(_pdfExportService.ExportInvoicePdf(_selectedInvoice.Id, dialog.FileName));
        }
    }

    private void PromptAndExportRevenueCsv()
    {
        var fromDate = DateOnly.FromDateTime(_fromDatePicker.Value);
        var toDate = DateOnly.FromDateTime(_toDatePicker.Value);
        if (toDate < fromDate)
        {
            _csvValidationLabel.Text = "End date cannot be earlier than start date.";
            _csvValidationLabel.Visible = true;
            return;
        }

        var outputPath = _csvOutputPathOverride;
        if (outputPath is null)
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Export Revenue CSV",
                Filter = "CSV file (*.csv)|*.csv",
                DefaultExt = "csv",
                FileName = $"StudioBench-Revenue-{fromDate:yyyyMM}-{toDate:yyyyMM}.csv",
                AddExtension = true,
                OverwritePrompt = true
            };

            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            outputPath = dialog.FileName;
        }

        var result = _reportExportService?.ExportRevenueCsv(new ExportRevenueCsvRequest
        {
            FromDate = fromDate,
            ToDate = toDate,
            IncludeVoided = _includeVoidedCheckBox.Checked,
            OutputPath = outputPath
        }) ?? ServiceResult<ExportResult>.Fail(
            ErrorCodes.StorageIo,
            "Revenue export service is unavailable.");

        if (!result.IsSuccess || result.Data is null)
        {
            _csvValidationLabel.Text = result.Error?.Message ?? "Revenue export failed.";
            _csvValidationLabel.Visible = true;
            return;
        }

        _csvValidationLabel.Text =
            $"CSV EXPORTED: {result.Data.OutputPath} ({result.Data.BytesWritten:N0} BYTES)";
        _csvValidationLabel.Visible = true;
    }

    private void ApplyPdfExportResult(ServiceResult<ExportResult> res)
    {
        if (res.IsSuccess && res.Data is not null)
        {
            _exportResultLabel.Text = $"PDF EXPORTED: {res.Data.OutputPath} ({res.Data.BytesWritten:N0} BYTES)";
            _exportResultLabel.Visible = true;
            return;
        }

        ShowBanner(res.Error?.Message ?? "PDF export failed.");
    }

    private void ShowBanner(string message)
    {
        _bannerLabel.Text = $"! {message.ToUpperInvariant()}";
        _bannerLabel.Visible = true;
    }

    private static string FormatMoney(Invoice inv, decimal amount) =>
        $"{inv.CurrencySymbol}{amount.ToString("N2", CultureInfo.InvariantCulture)}";

    private static string FormatStatusGridLabel(Invoice inv) => inv.Status switch
    {
        InvoiceStatus.Draft => "DRAFT",
        InvoiceStatus.Unpaid => "UNPAID",
        InvoiceStatus.Partial => inv.IsOverdue ? "PARTIAL · ! OVERDUE" : "PARTIAL",
        InvoiceStatus.Paid => "✓ PAID",
        InvoiceStatus.Overdue => "! OVERDUE",
        InvoiceStatus.Void => "VOID",
        _ => inv.Status.ToString().ToUpperInvariant()
    };

    private string ResolveStudioCurrencySymbol()
    {
        if (_studioService is null)
        {
            return "₱";
        }

        var profileRes = _studioService.GetProfile();
        return profileRes.IsSuccess && profileRes.Data is not null && !string.IsNullOrWhiteSpace(profileRes.Data.CurrencySymbol)
            ? profileRes.Data.CurrencySymbol
            : "₱";
    }

    private void OnDomainEventReceived(DomainEventEnvelope envelope)
    {
        if (IsDisposed)
        {
            return;
        }

        if (envelope.EventType is not (
            DomainEventTypes.StudioProfileUpdated or
            DomainEventTypes.StudioDatabaseRestored or
            DomainEventTypes.SystemDatabaseInitialized or
            DomainEventTypes.SystemMigrationApplied or
            DomainEventTypes.SystemDemoDataSeeded or
            DomainEventTypes.SystemDemoDataCleared or
            DomainEventTypes.ClientRecordCreated or
            DomainEventTypes.ClientRecordUpdated or
            DomainEventTypes.ClientRecordArchived or
            DomainEventTypes.ClientRecordUnarchived or
            DomainEventTypes.ProjectRecordCreated or
            DomainEventTypes.ProjectRecordUpdated or
            DomainEventTypes.ProjectStatusChanged or
            DomainEventTypes.InvoiceRecordCreated or
            DomainEventTypes.InvoiceRecordUpdated or
            DomainEventTypes.InvoiceStatusIssued or
            DomainEventTypes.InvoiceStatusVoided or
            DomainEventTypes.InvoiceStatusOverdueDetected or
            DomainEventTypes.InvoicePaymentRecorded or
            DomainEventTypes.InvoiceStatusPaidInFull))
        {
            return;
        }

        if (IsHandleCreated && InvokeRequired)
        {
            try
            {
                BeginInvoke(RefreshInvoices);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            return;
        }

        RefreshInvoices();
    }
}
