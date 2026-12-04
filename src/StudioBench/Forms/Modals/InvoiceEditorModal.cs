using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.UI;

namespace StudioBench.Forms.Modals;

/// <summary>
/// Centered monochrome Create / Edit Draft Invoice modal (<c>CodeAnastasyaMinimal.md</c> §6.3.C)
/// supporting dynamic line items, live C# <see cref="decimal"/> subtotal preview, client-filtered projects,
/// and inline validation feedback.
/// </summary>
public sealed class InvoiceEditorModal : Form
{
    private readonly IInvoiceService _invoiceService;
    private readonly IClientService _clientService;
    private readonly IProjectService _projectService;
    private readonly IDateProvider _dateProvider;
    private readonly int? _editingInvoiceId;
    private readonly CodeAnastasyaPalette _palette;
    private readonly TypographyRegistry _typography;
    private readonly MonochromeErrorProvider _errorProvider = new();

    private readonly Label _clientSectionLabel = new();
    private readonly Panel _clientBoxHost = new();
    private readonly ComboBox _clientCombo = new();
    private readonly Label _clientErrorLabel = new();
    private readonly List<Client> _clients = [];

    private readonly Label _projectSectionLabel = new();
    private readonly Panel _projectBoxHost = new();
    private readonly ComboBox _projectCombo = new();
    private readonly Label _projectErrorLabel = new();
    private readonly List<Project?> _projectOptions = [];

    private readonly MonochromeInputField _issueDateField = new() { FieldLabel = "Issue Date * (YYYY-MM-DD)", MaxInputLength = 10 };
    private readonly MonochromeInputField _dueDateField = new() { FieldLabel = "Due Date * (YYYY-MM-DD)", MaxInputLength = 10 };

    private readonly Label _statusSectionLabel = new();
    private readonly Panel _statusBoxHost = new();
    private readonly ComboBox _statusCombo = new();
    private readonly Label _statusErrorLabel = new();

    private readonly Label _itemsHeaderLabel = new();
    private readonly MonochromeButton _addLineBtn = new() { Text = "+ add line item", Kind = MonochromeButtonKind.Secondary };
    private readonly FlowLayoutPanel _itemsList = new();
    private readonly Label _itemsErrorLabel = new();
    private readonly Label _subtotalLabel = new();
    private readonly List<LineItemRow> _itemRows = [];

    private readonly Label _bannerLabel = new();
    private readonly MonochromeButton _saveButton = new() { Kind = MonochromeButtonKind.Primary };
    private readonly MonochromeButton _cancelButton = new() { Kind = MonochromeButtonKind.Secondary };

    private readonly int _baselineClientId;
    private readonly int? _baselineProjectId;
    private readonly string _baselineIssueDate;
    private readonly string _baselineDueDate;
    private readonly CreateInvoiceStatus _baselineStatus;
    private readonly List<InvoiceItemInput> _baselineItems;
    private string _currencySymbol = "₱";
    private bool _dirtyTrackingEnabled;

    public InvoiceEditorModal(
        IInvoiceService invoiceService,
        IClientService clientService,
        IProjectService projectService,
        CodeAnastasyaPalette palette,
        TypographyRegistry typography,
        IDateProvider? dateProvider = null,
        Invoice? existingDraft = null,
        int? preselectedClientId = null,
        string? currencySymbol = null)
    {
        ArgumentNullException.ThrowIfNull(invoiceService);
        ArgumentNullException.ThrowIfNull(clientService);
        ArgumentNullException.ThrowIfNull(projectService);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(typography);

        _invoiceService = invoiceService;
        _clientService = clientService;
        _projectService = projectService;
        _dateProvider = dateProvider ?? new SystemDateProvider();
        _editingInvoiceId = existingDraft?.Id;
        _palette = palette;
        _typography = typography;
        if (existingDraft is not null && !string.IsNullOrWhiteSpace(existingDraft.CurrencySymbol))
        {
            _currencySymbol = existingDraft.CurrencySymbol;
        }
        else if (!string.IsNullOrWhiteSpace(currencySymbol))
        {
            _currencySymbol = currencySymbol;
        }

        var today = _dateProvider.Today;
        _baselineIssueDate = (existingDraft?.IssueDate ?? today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        _baselineDueDate = (existingDraft?.DueDate ?? today.AddDays(14)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        _baselineStatus = CreateInvoiceStatus.Draft;
        _baselineItems = existingDraft is not null && existingDraft.Items.Count > 0
            ? existingDraft.Items.Select(i => new InvoiceItemInput
            {
                Description = i.Description,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
            : [new InvoiceItemInput { Description = string.Empty, Quantity = 1, UnitPrice = 0m }];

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
            Text = typography.FormatDisplayText(existingDraft is null ? "new invoice" : "edit draft invoice"),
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
            Dock = DockStyle.Right,
            AccessibleName = "Close invoice dialog"
        };
        closeBtn.ApplyTheme(palette, typography);
        closeBtn.Click += (_, _) => AttemptCancelClose();

        var headerPanel = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = palette.Background };
        headerPanel.Controls.Add(closeBtn);
        headerPanel.Controls.Add(titleLabel);

        _bannerLabel.Dock = DockStyle.Top;
        _bannerLabel.Height = 28;
        _bannerLabel.Font = typography.MicroLabel;
        _bannerLabel.ForeColor = palette.Ink;
        _bannerLabel.BackColor = palette.Gray50;
        _bannerLabel.Visible = false;
        _bannerLabel.TextAlign = ContentAlignment.MiddleLeft;
        _bannerLabel.Padding = new Padding(8, 0, 8, 0);

        var clientPanel = BuildComboContainer("CLIENT *", _clientSectionLabel, _clientBoxHost, _clientCombo, _clientErrorLabel);
        var projectPanel = BuildComboContainer("PROJECT (OPTIONAL)", _projectSectionLabel, _projectBoxHost, _projectCombo, _projectErrorLabel);
        var statusPanel = BuildComboContainer("SAVE AS STATUS *", _statusSectionLabel, _statusBoxHost, _statusCombo, _statusErrorLabel);

        PopulateClients(existingDraft?.ClientId ?? preselectedClientId);
        _baselineClientId = SelectedClientId;
        PopulateProjectsForClient(SelectedClientId, existingDraft?.ProjectId);
        _baselineProjectId = SelectedProjectId;

        _statusCombo.Items.Add(CreateInvoiceStatus.Draft.ToString());
        _statusCombo.Items.Add(CreateInvoiceStatus.Unpaid.ToString());
        _statusCombo.SelectedIndex = 0;

        _clientCombo.SelectedIndexChanged += (_, _) =>
        {
            ClearComboError(_clientErrorLabel, _clientBoxHost);
            ClearBanner();
            PopulateProjectsForClient(SelectedClientId, null);
        };
        _projectCombo.SelectedIndexChanged += (_, _) => ClearComboError(_projectErrorLabel, _projectBoxHost);

        foreach (var field in new[] { _issueDateField, _dueDateField })
        {
            field.Dock = DockStyle.Top;
            field.ApplyTheme(palette, typography);
            field.AttachErrorProvider(_errorProvider);
            field.InputTextChanged += (_, _) =>
            {
                if (_dirtyTrackingEnabled)
                {
                    field.ClearError();
                    ClearBanner();
                }
            };
        }

        _issueDateField.Value = _baselineIssueDate;
        _dueDateField.Value = _baselineDueDate;

        var itemsHeaderBar = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = palette.Background };
        _itemsHeaderLabel.Text = "LINE ITEMS *";
        _itemsHeaderLabel.Font = typography.MicroLabel;
        _itemsHeaderLabel.ForeColor = palette.TextMuted;
        _itemsHeaderLabel.Location = new Point(0, 10);
        _itemsHeaderLabel.AutoSize = true;

        _addLineBtn.Size = new Size(126, 28);
        _addLineBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _addLineBtn.Location = new Point(440, 4);
        _addLineBtn.ApplyTheme(palette, typography);
        _addLineBtn.Click += (_, _) =>
        {
            AddLineRow(new InvoiceItemInput { Description = string.Empty, Quantity = 1, UnitPrice = 0m });
            RecalculateSubtotal();
        };
        itemsHeaderBar.SizeChanged += (_, _) =>
            _addLineBtn.Location = new Point(Math.Max(220, itemsHeaderBar.Width - _addLineBtn.Width), 4);
        itemsHeaderBar.Controls.Add(_itemsHeaderLabel);
        itemsHeaderBar.Controls.Add(_addLineBtn);

        _itemsList.Dock = DockStyle.Top;
        _itemsList.AutoSize = true;
        _itemsList.FlowDirection = FlowDirection.TopDown;
        _itemsList.WrapContents = false;
        _itemsList.BackColor = palette.Background;

        foreach (var item in _baselineItems)
        {
            AddLineRow(item);
        }

        _itemsErrorLabel.Dock = DockStyle.Top;
        _itemsErrorLabel.Height = 20;
        _itemsErrorLabel.Font = typography.MicroLabel;
        _itemsErrorLabel.ForeColor = palette.Ink;
        _itemsErrorLabel.BackColor = palette.Background;
        _itemsErrorLabel.Visible = false;

        _subtotalLabel.Dock = DockStyle.Top;
        _subtotalLabel.Height = 28;
        _subtotalLabel.Font = typography.MicroLabelBold;
        _subtotalLabel.ForeColor = palette.Ink;
        _subtotalLabel.BackColor = palette.Gray50;
        _subtotalLabel.TextAlign = ContentAlignment.MiddleRight;
        _subtotalLabel.Padding = new Padding(0, 0, 10, 0);
        RecalculateSubtotal();

        _cancelButton.Text = "cancel";
        _cancelButton.Size = new Size(92, 36);
        _cancelButton.ApplyTheme(palette, typography);
        _cancelButton.Click += (_, _) => AttemptCancelClose();

        _saveButton.Text = existingDraft is null ? "save invoice" : "update draft";
        _saveButton.Size = new Size(136, 36);
        _saveButton.ApplyTheme(palette, typography);
        _saveButton.Click += (_, _) => TrySubmit();

        var footerPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 48,
            Padding = new Padding(0, 10, 0, 0),
            BackColor = palette.Background
        };
        footerPanel.Controls.Add(_saveButton);
        footerPanel.Controls.Add(_cancelButton);

        var bodyStack = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = palette.Background,
            Padding = new Padding(0, 8, 0, 0)
        };
        bodyStack.Controls.Add(footerPanel);
        bodyStack.Controls.Add(_subtotalLabel);
        bodyStack.Controls.Add(_itemsErrorLabel);
        bodyStack.Controls.Add(_itemsList);
        bodyStack.Controls.Add(itemsHeaderBar);
        bodyStack.Controls.Add(statusPanel);
        bodyStack.Controls.Add(_dueDateField);
        bodyStack.Controls.Add(_issueDateField);
        bodyStack.Controls.Add(projectPanel);
        bodyStack.Controls.Add(clientPanel);
        bodyStack.Controls.Add(_bannerLabel);

        Controls.Add(bodyStack);
        Controls.Add(headerPanel);

        _dirtyTrackingEnabled = true;
        ModalDialogHelper.ClampModalToWorkingArea(this, null, 620, 660);
    }

    public Invoice? SavedInvoice { get; private set; }

    public bool HasUnsavedChanges
    {
        get
        {
            if (SelectedClientId != _baselineClientId ||
                SelectedProjectId != _baselineProjectId ||
                !string.Equals(_issueDateField.Value, _baselineIssueDate, StringComparison.Ordinal) ||
                !string.Equals(_dueDateField.Value, _baselineDueDate, StringComparison.Ordinal) ||
                SelectedStatus != _baselineStatus ||
                _itemRows.Count != _baselineItems.Count)
            {
                return true;
            }

            for (var i = 0; i < _itemRows.Count; i++)
            {
                var row = _itemRows[i];
                var b = _baselineItems[i];
                if (!string.Equals(row.Description, b.Description, StringComparison.Ordinal) ||
                    !string.Equals(row.QuantityText, b.Quantity.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal) ||
                    !string.Equals(row.UnitPriceText, b.UnitPrice.ToString("0.00", CultureInfo.InvariantCulture), StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }

    private int SelectedClientId =>
        _clientCombo.SelectedIndex >= 0 && _clientCombo.SelectedIndex < _clients.Count
            ? _clients[_clientCombo.SelectedIndex].Id
            : 0;

    private int? SelectedProjectId =>
        _projectCombo.SelectedIndex >= 0 && _projectCombo.SelectedIndex < _projectOptions.Count
            ? _projectOptions[_projectCombo.SelectedIndex]?.Id
            : null;

    private CreateInvoiceStatus SelectedStatus =>
        _statusCombo.SelectedIndex == 1 ? CreateInvoiceStatus.Unpaid : CreateInvoiceStatus.Draft;

    internal void SetHeaderInputsForTest(
        int clientId,
        int? projectId,
        string issueDate,
        string dueDate,
        CreateInvoiceStatus status)
    {
        var clientIdx = _clients.FindIndex(c => c.Id == clientId);
        if (clientIdx >= 0)
        {
            _clientCombo.SelectedIndex = clientIdx;
        }

        if (projectId.HasValue)
        {
            var projIdx = _projectOptions.FindIndex(p => p?.Id == projectId.Value);
            if (projIdx >= 0)
            {
                _projectCombo.SelectedIndex = projIdx;
            }
        }
        else if (_projectCombo.Items.Count > 0)
        {
            _projectCombo.SelectedIndex = 0;
        }

        _issueDateField.Value = issueDate;
        _dueDateField.Value = dueDate;
        _statusCombo.SelectedIndex = status == CreateInvoiceStatus.Unpaid ? 1 : 0;
    }

    internal void SetItemsForTest(IReadOnlyList<InvoiceItemInput> items)
    {
        while (_itemRows.Count > 0)
        {
            var r = _itemRows[0];
            _itemRows.RemoveAt(0);
            _itemsList.Controls.Remove(r.RowPanel);
            r.RowPanel.Dispose();
        }

        foreach (var item in items)
        {
            AddLineRow(item);
        }

        RecalculateSubtotal();
    }

    internal string SubtotalTextForTest => _subtotalLabel.Text;

    internal string BannerTextForTest => _bannerLabel.Text;

    internal string? GetFieldErrorForTest(string field) => field switch
    {
        "clientId" => _clientErrorLabel.Visible ? _clientErrorLabel.Text : null,
        "projectId" => _projectErrorLabel.Visible ? _projectErrorLabel.Text : null,
        "issueDate" => _issueDateField.ErrorMessage,
        "dueDate" => _dueDateField.ErrorMessage,
        "items" => _itemsErrorLabel.Visible ? _itemsErrorLabel.Text : null,
        _ => null
    };

    public bool TrySubmit()
    {
        ClearErrors();

        var valid = true;
        if (SelectedClientId <= 0)
        {
            SetComboError(_clientErrorLabel, _clientBoxHost, "Active client selection is required.");
            valid = false;
        }

        if (!DateOnly.TryParseExact(_issueDateField.Value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var issueDate))
        {
            _issueDateField.SetError("Enter issue date as YYYY-MM-DD.");
            valid = false;
        }

        if (!DateOnly.TryParseExact(_dueDateField.Value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dueDate))
        {
            _dueDateField.SetError("Enter due date as YYYY-MM-DD.");
            valid = false;
        }

        var itemInputs = new List<InvoiceItemInput>();
        for (var i = 0; i < _itemRows.Count; i++)
        {
            var row = _itemRows[i];
            if (!int.TryParse(row.QuantityText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var qty))
            {
                ShowItemsError($"Line {i + 1}: enter a whole quantity (1–9999).");
                valid = false;
                continue;
            }

            if (!decimal.TryParse(row.UnitPriceText.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var price))
            {
                ShowItemsError($"Line {i + 1}: enter a valid decimal unit price.");
                valid = false;
                continue;
            }

            itemInputs.Add(new InvoiceItemInput
            {
                Description = row.Description,
                Quantity = qty,
                UnitPrice = price
            });
        }

        if (!valid)
        {
            ShowBanner("Check highlighted fields before saving.");
            return false;
        }

        var request = new CreateInvoiceRequest
        {
            ClientId = SelectedClientId,
            ProjectId = SelectedProjectId,
            IssueDate = issueDate,
            DueDate = dueDate,
            Status = SelectedStatus,
            Items = itemInputs
        };

        var result = _editingInvoiceId.HasValue
            ? _invoiceService.UpdateDraftInvoice(_editingInvoiceId.Value, request)
            : _invoiceService.CreateInvoice(request);

        if (result.IsSuccess && result.Data is not null)
        {
            SavedInvoice = result.Data;
            _dirtyTrackingEnabled = false;
            DialogResult = DialogResult.OK;
            Close();
            return true;
        }

        ApplyErrorResponse(result.Error);
        return false;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            AttemptCancelClose();
            return true;
        }

        if (keyData == Keys.Enter &&
            ActiveControl is not ButtonBase &&
            !_clientCombo.DroppedDown &&
            !_projectCombo.DroppedDown &&
            !_statusCombo.DroppedDown)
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

    private void AddLineRow(InvoiceItemInput item)
    {
        var rowPanel = new Panel
        {
            Width = 540,
            Height = 38,
            Margin = new Padding(0, 0, 0, 6),
            BackColor = _palette.Background
        };

        var descBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = _typography.InputMono,
            BackColor = _palette.Gray50,
            ForeColor = _palette.Ink,
            BorderStyle = BorderStyle.None,
            PlaceholderText = "Description (2–200 chars)",
            MaxLength = 200,
            Text = item.Description
        };
        var descHost = WrapLineInput(descBox, new Rectangle(0, 3, 280, 32));

        var qtyBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = _typography.InputMono,
            BackColor = _palette.Gray50,
            ForeColor = _palette.Ink,
            BorderStyle = BorderStyle.None,
            TextAlign = HorizontalAlignment.Right,
            MaxLength = 5,
            Text = item.Quantity.ToString(CultureInfo.InvariantCulture)
        };
        var qtyHost = WrapLineInput(qtyBox, new Rectangle(288, 3, 64, 32));

        var priceBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = _typography.InputMono,
            BackColor = _palette.Gray50,
            ForeColor = _palette.Ink,
            BorderStyle = BorderStyle.None,
            TextAlign = HorizontalAlignment.Right,
            MaxLength = 13,
            Text = item.UnitPrice.ToString("0.00", CultureInfo.InvariantCulture)
        };
        var priceHost = WrapLineInput(priceBox, new Rectangle(360, 3, 108, 32));

        var removeBtn = new MonochromeButton
        {
            Text = "×",
            Kind = MonochromeButtonKind.InlineLink,
            Location = new Point(474, 5),
            Size = new Size(34, 28),
            AccessibleName = "Remove line item"
        };
        removeBtn.ApplyTheme(_palette, _typography);

        var entry = new LineItemRow(rowPanel, descBox, qtyBox, priceBox, removeBtn);
        descBox.TextChanged += (_, _) => ClearItemsError();
        qtyBox.TextChanged += (_, _) =>
        {
            ClearItemsError();
            RecalculateSubtotal();
        };
        priceBox.TextChanged += (_, _) =>
        {
            ClearItemsError();
            RecalculateSubtotal();
        };

        removeBtn.Click += (_, _) =>
        {
            if (_itemRows.Count <= 1)
            {
                return;
            }

            _itemRows.Remove(entry);
            _itemsList.Controls.Remove(rowPanel);
            rowPanel.Dispose();
            UpdateRemoveButtonVisibility();
            RecalculateSubtotal();
        };

        rowPanel.Controls.Add(descHost);
        rowPanel.Controls.Add(qtyHost);
        rowPanel.Controls.Add(priceHost);
        rowPanel.Controls.Add(removeBtn);

        _itemRows.Add(entry);
        _itemsList.Controls.Add(rowPanel);
        UpdateRemoveButtonVisibility();
    }

    private Panel WrapLineInput(TextBox inner, Rectangle bounds)
    {
        var host = new Panel
        {
            Bounds = bounds,
            Padding = new Padding(8, 6, 8, 5),
            BackColor = _palette.Background
        };
        host.Paint += (_, e) =>
        {
            var border = inner.Focused ? _palette.Ink : _palette.ControlBorder;
            RoundedDrawing.FillAndDrawRounded(e.Graphics, host.ClientRectangle, 6, _palette.Gray50, border, 1f);
        };
        inner.GotFocus += (_, _) => host.Invalidate();
        inner.LostFocus += (_, _) => host.Invalidate();
        host.Controls.Add(inner);
        return host;
    }

    private void UpdateRemoveButtonVisibility()
    {
        var canRemove = _itemRows.Count > 1;
        foreach (var row in _itemRows)
        {
            row.RemoveButton.Visible = canRemove;
        }
    }

    private void RecalculateSubtotal()
    {
        var total = 0m;
        var overflowed = false;
        foreach (var row in _itemRows)
        {
            if (int.TryParse(row.QuantityText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var q) &&
                q is >= 1 and <= 9999 &&
                decimal.TryParse(row.UnitPriceText.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var p) &&
                p >= 0m &&
                p <= MoneyConverter.MaxItemOrRateMajor)
            {
                try
                {
                    var line = MoneyConverter.RoundCurrency(q * p);
                    total = MoneyConverter.RoundCurrency(total + line);
                    if (total > MoneyConverter.MaxInvoiceTotalMajor)
                    {
                        overflowed = true;
                        break;
                    }
                }
                catch (OverflowException)
                {
                    overflowed = true;
                    break;
                }
            }
        }

        _subtotalLabel.Text = overflowed
            ? "SUBTOTAL: EXCEEDS MAX"
            : $"SUBTOTAL: {_currencySymbol}{total.ToString("N2", CultureInfo.InvariantCulture)}";
    }

    private void PopulateClients(int? targetClientId)
    {
        _clients.Clear();
        _clientCombo.Items.Clear();

        var res = _clientService.ListClients(search: null, includeArchived: false);
        if (res.IsSuccess && res.Data is not null)
        {
            foreach (var c in res.Data)
            {
                _clients.Add(c);
                _clientCombo.Items.Add(string.IsNullOrWhiteSpace(c.CompanyName)
                    ? c.FullName
                    : $"{c.FullName} — {c.CompanyName}");
            }
        }

        if (targetClientId.HasValue && _clients.All(c => c.Id != targetClientId.Value))
        {
            var targetRes = _clientService.GetClientById(targetClientId.Value);
            if (targetRes.IsSuccess && targetRes.Data is not null)
            {
                _clients.Insert(0, targetRes.Data);
                _clientCombo.Items.Insert(0, $"{targetRes.Data.FullName} (Archived)");
            }
        }

        if (_clients.Count == 0)
        {
            _clientCombo.Items.Add("No active clients available");
            _clientCombo.SelectedIndex = 0;
            _clientCombo.Enabled = false;
            return;
        }

        var idx = targetClientId.HasValue ? _clients.FindIndex(c => c.Id == targetClientId.Value) : 0;
        _clientCombo.SelectedIndex = idx >= 0 ? idx : 0;
    }

    private void PopulateProjectsForClient(int clientId, int? targetProjectId)
    {
        _projectOptions.Clear();
        _projectCombo.Items.Clear();

        _projectOptions.Add(null);
        _projectCombo.Items.Add("(None — General Invoice)");

        if (clientId > 0)
        {
            var projRes = _projectService.ListProjects(status: null, clientId: clientId);
            if (projRes.IsSuccess && projRes.Data is not null)
            {
                foreach (var p in projRes.Data)
                {
                    _projectOptions.Add(p);
                    _projectCombo.Items.Add($"{p.Title} ({p.Status})");
                }
            }
        }

        var idx = targetProjectId.HasValue
            ? _projectOptions.FindIndex(p => p?.Id == targetProjectId.Value)
            : 0;
        _projectCombo.SelectedIndex = idx >= 0 ? idx : 0;
    }

    private Panel BuildComboContainer(
        string labelText,
        Label sectionLabel,
        Panel boxHost,
        ComboBox combo,
        Label errorLabel)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            Margin = new Padding(0, 0, 0, 8),
            Padding = new Padding(0, 0, 22, 0),
            BackColor = _palette.Background,
            Height = 58
        };

        sectionLabel.Text = labelText;
        sectionLabel.Dock = DockStyle.Top;
        sectionLabel.Height = Math.Max(16, _typography.MicroLabel.Height + 4);
        sectionLabel.Font = _typography.MicroLabel;
        sectionLabel.ForeColor = _palette.TextMuted;
        sectionLabel.BackColor = _palette.Background;
        sectionLabel.TextAlign = ContentAlignment.BottomLeft;
        sectionLabel.Padding = new Padding(0, 0, 0, 2);

        boxHost.Dock = DockStyle.Top;
        boxHost.Height = 32;
        boxHost.Padding = new Padding(8, 3, 8, 3);
        boxHost.BackColor = _palette.Background;
        boxHost.Paint += (_, e) =>
        {
            var border = (combo.Focused || errorLabel.Visible) ? _palette.Ink : _palette.ControlBorder;
            RoundedDrawing.FillAndDrawRounded(e.Graphics, boxHost.ClientRectangle, 6, _palette.Gray50, border, 1f);
        };

        combo.Dock = DockStyle.Fill;
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
        combo.FlatStyle = FlatStyle.Flat;
        combo.Font = _typography.InputMono;
        combo.BackColor = _palette.Gray50;
        combo.ForeColor = _palette.Ink;
        boxHost.Controls.Add(combo);
        _errorProvider.Inner.SetIconPadding(boxHost, 4);

        errorLabel.Dock = DockStyle.Top;
        errorLabel.Height = Math.Max(16, _typography.MicroLabel.Height + 4);
        errorLabel.Font = _typography.MicroLabel;
        errorLabel.ForeColor = _palette.Ink;
        errorLabel.BackColor = _palette.Background;
        errorLabel.Visible = false;

        panel.Controls.Add(errorLabel);
        panel.Controls.Add(boxHost);
        panel.Controls.Add(sectionLabel);
        panel.Height = sectionLabel.Height + boxHost.Height + 4;
        return panel;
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
        if (choice == DialogResult.Yes)
        {
            TrySubmit();
        }
        else if (choice == DialogResult.No)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private void ShowItemsError(string message)
    {
        _itemsErrorLabel.Text = $"! {message.ToUpperInvariant()}";
        _itemsErrorLabel.Visible = true;
    }

    private void ClearItemsError()
    {
        _itemsErrorLabel.Visible = false;
        _itemsErrorLabel.Text = string.Empty;
    }

    private void SetComboError(Label errorLabel, Panel boxHost, string message)
    {
        errorLabel.Text = $"! {message.ToUpperInvariant()}";
        errorLabel.Visible = true;
        _errorProvider.SetError(boxHost, message);
        if (errorLabel.Parent is Panel p && p.Controls[^1] is Label title)
        {
            p.Height = title.Height + boxHost.Height + errorLabel.Height + 4;
        }
        boxHost.Invalidate();
    }

    private void ClearComboError(Label errorLabel, Panel boxHost)
    {
        errorLabel.Visible = false;
        errorLabel.Text = string.Empty;
        _errorProvider.SetError(boxHost, null);
        if (errorLabel.Parent is Panel p && p.Controls[^1] is Label title)
        {
            p.Height = title.Height + boxHost.Height + 4;
        }
        boxHost.Invalidate();
    }

    private void ShowBanner(string message)
    {
        _bannerLabel.Text = $"! {message.ToUpperInvariant()}";
        _bannerLabel.Visible = true;
    }

    private void ClearBanner()
    {
        _bannerLabel.Visible = false;
        _bannerLabel.Text = string.Empty;
    }

    private void ClearErrors()
    {
        _errorProvider.Clear();
        ClearBanner();
        ClearItemsError();
        ClearComboError(_clientErrorLabel, _clientBoxHost);
        ClearComboError(_projectErrorLabel, _projectBoxHost);
        ClearComboError(_statusErrorLabel, _statusBoxHost);
        _issueDateField.ClearError();
        _dueDateField.ClearError();
    }

    private void ApplyErrorResponse(ErrorResponse? error)
    {
        if (error is null)
        {
            return;
        }

        if (error.FieldErrors is not null)
        {
            foreach (var fe in error.FieldErrors)
            {
                if (fe.Field == "clientId")
                {
                    SetComboError(_clientErrorLabel, _clientBoxHost, fe.Message);
                }
                else if (fe.Field == "projectId")
                {
                    SetComboError(_projectErrorLabel, _projectBoxHost, fe.Message);
                }
                else if (fe.Field == "dueDate")
                {
                    _dueDateField.SetError(fe.Message);
                }
                else if (fe.Field.StartsWith("items", StringComparison.Ordinal))
                {
                    ShowItemsError(fe.Message);
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(error.Message))
        {
            ShowBanner(error.Message);
        }
    }

    private sealed class LineItemRow
    {
        private readonly TextBox _descBox;
        private readonly TextBox _qtyBox;
        private readonly TextBox _priceBox;

        public LineItemRow(Panel rowPanel, TextBox descBox, TextBox qtyBox, TextBox priceBox, MonochromeButton removeButton)
        {
            RowPanel = rowPanel;
            _descBox = descBox;
            _qtyBox = qtyBox;
            _priceBox = priceBox;
            RemoveButton = removeButton;
        }

        public Panel RowPanel { get; }
        public MonochromeButton RemoveButton { get; }
        public string Description => _descBox.Text;
        public string QuantityText => _qtyBox.Text;
        public string UnitPriceText => _priceBox.Text;
    }
}
