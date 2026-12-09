using System.Drawing;
using System.Windows.Forms;
using System.Globalization;
using StudioBench.Contracts;
using StudioBench.Forms.Modals;
using StudioBench.Models;
using StudioBench.UI;

namespace StudioBench.Forms.Views;

/// <summary>
/// Stage 1 Clients directory supporting live search, <c>Show Archived</c> toggle,
/// <c>ActiveProjectsCount</c> display, inline archive/unarchive, and <see cref="ClientEditorModal"/>.
/// </summary>
public sealed class ClientsView : UserControl, IThemeableView
{
    private readonly IClientService _clientService;
    private readonly IStudioService? _studioService;
    private readonly IEventBus _eventBus;
    private readonly IDisposable _subscription;

    private readonly Label _titleLabel = new();
    private readonly Label _sectionLabel = new();
    private readonly Panel _sectionRule = new();
    private readonly Panel _toolbarPanel = new();
    private readonly MonochromeInputField _searchInput = new() { FieldLabel = string.Empty, PlaceholderText = "Search name, company, or email..." };
    private readonly CheckBox _showArchivedCheck = new();
    private readonly MonochromeButton _newClientButton = new() { Text = "new client", Kind = MonochromeButtonKind.Primary };
    private readonly Label _bannerLabel = new();
    private readonly DataGridView _grid = new();
    private readonly Label _emptyStateLabel = new();

    private readonly Panel _detailPanel = new();
    private readonly Panel _detailTopRule = new();
    private readonly Label _detailSectionLabel = new();
    private readonly Panel _detailRule = new();
    private readonly Label _detailEmptyLabel = new();
    private readonly Panel _detailContent = new();
    private readonly Label _detailTitleLabel = new();
    private readonly FlowLayoutPanel _detailMetricsFlow = new();
    private readonly List<(Label Caption, Label Value)> _metricCards = [];

    private readonly List<Client> _loadedClients = [];
    private int? _selectedClientId;
    private ClientFinancialSummary? _selectedSummary;
    private string _currencySymbol = "₱";
    private bool _suppressSelectionChange;
    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private TypographyRegistry? _typography;
    private int _hoveredRowIndex = -1;

    public ClientsView(IClientService clientService, IEventBus eventBus, IStudioService? studioService = null)
    {
        ArgumentNullException.ThrowIfNull(clientService);
        ArgumentNullException.ThrowIfNull(eventBus);

        _clientService = clientService;
        _studioService = studioService;
        _eventBus = eventBus;

        DoubleBuffered = true;
        AutoScroll = true;
        Dock = DockStyle.Fill;
        Padding = new Padding(24, 16, 24, 24);

        _titleLabel.Dock = DockStyle.Top;
        _titleLabel.Height = 52;
        _titleLabel.TextAlign = ContentAlignment.BottomLeft;

        _sectionLabel.Dock = DockStyle.Top;
        _sectionLabel.Height = 28;
        _sectionLabel.TextAlign = ContentAlignment.BottomLeft;

        _sectionRule.Dock = DockStyle.Top;
        _sectionRule.Height = 1;

        _toolbarPanel.Dock = DockStyle.Top;
        _toolbarPanel.Height = 64;
        _toolbarPanel.Padding = new Padding(0, 12, 0, 8);

        _searchInput.Width = 320;
        _searchInput.Location = new Point(0, 4);
        _searchInput.InputTextChanged += (_, _) => RefreshClients();

        _showArchivedCheck.Text = "show archived";
        _showArchivedCheck.AutoSize = true;
        _showArchivedCheck.Location = new Point(338, 28);
        _showArchivedCheck.Cursor = Cursors.Hand;
        _showArchivedCheck.CheckedChanged += (_, _) => RefreshClients();

        _newClientButton.Size = new Size(124, 36);
        _newClientButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _newClientButton.Location = new Point(_toolbarPanel.Width - _newClientButton.Width, 16);
        _newClientButton.Click += (_, _) => OpenNewClientModal();

        _toolbarPanel.SizeChanged += (_, _) =>
        {
            _newClientButton.Location = new Point(Math.Max(460, _toolbarPanel.Width - _newClientButton.Width), 16);
        };

        _toolbarPanel.Controls.Add(_searchInput);
        _toolbarPanel.Controls.Add(_showArchivedCheck);
        _toolbarPanel.Controls.Add(_newClientButton);

        _bannerLabel.Dock = DockStyle.Top;
        _bannerLabel.Height = 28;
        _bannerLabel.Visible = false;
        _bannerLabel.TextAlign = ContentAlignment.MiddleLeft;
        _bannerLabel.Padding = new Padding(8, 0, 8, 0);

        ConfigureGridColumns();
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AutoGenerateColumns = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.CellClick += OnGridCellClick;
        _grid.CellDoubleClick += OnGridCellDoubleClick;
        _grid.SelectionChanged += OnGridSelectionChanged;
        _grid.CellMouseEnter += OnGridCellMouseEnter;
        _grid.CellMouseLeave += OnGridCellMouseLeave;
        _grid.KeyDown += OnGridKeyDown;
        _grid.HandleCreated += (_, _) =>
        {
            if (_typography is not null)
            {
                HairlineGridStyler.Apply(_grid, _palette, _typography);
            }
        };

        _emptyStateLabel.Dock = DockStyle.Top;
        _emptyStateLabel.Height = 44;
        _emptyStateLabel.Visible = false;
        _emptyStateLabel.Text = "No clients found. Create a client record to begin.";
        _emptyStateLabel.TextAlign = ContentAlignment.MiddleLeft;

        var gridHost = new Panel { Dock = DockStyle.Fill };
        gridHost.Controls.Add(_grid);
        gridHost.Controls.Add(_emptyStateLabel);

        ConfigureDetailDrawer();

        Controls.Add(gridHost);
        Controls.Add(_detailPanel);
        Controls.Add(_bannerLabel);
        Controls.Add(_toolbarPanel);
        Controls.Add(_sectionRule);
        Controls.Add(_sectionLabel);
        Controls.Add(_titleLabel);

        _subscription = _eventBus.SubscribeAll(OnDomainEventReceived);
        RefreshClients();
    }

    public bool HasUnsavedChanges => false;

    internal IReadOnlyList<Client> LoadedClients => _loadedClients;

    internal ClientFinancialSummary? SelectedClientSummaryForTest => _selectedSummary;

    internal void SetSearchForTest(string search, bool includeArchived)
    {
        _searchInput.Value = search;
        _showArchivedCheck.Checked = includeArchived;
        RefreshClients();
    }

    internal bool SelectClientByIdForTest(int clientId)
    {
        var idx = _loadedClients.FindIndex(c => c.Id == clientId);
        if (idx < 0)
        {
            return false;
        }

        _suppressSelectionChange = true;
        if (_grid.Rows.Count > idx)
        {
            _grid.ClearSelection();
            _grid.Rows[idx].Selected = true;
            if (_grid.Columns.Count > 0 && _grid.Visible)
            {
                _grid.CurrentCell = _grid.Rows[idx].Cells[0];
            }
        }
        _selectedClientId = clientId;
        _suppressSelectionChange = false;
        LoadSelectedClientDetail();
        return true;
    }

    internal bool ToggleArchiveClientByIdForTest(int clientId)
    {
        var target = _loadedClients.FirstOrDefault(c => c.Id == clientId);
        if (target is null)
        {
            return false;
        }

        return ExecuteArchiveToggle(target);
    }

    public void RefreshClients()
    {
        _bannerLabel.Visible = false;

        if (_studioService is not null)
        {
            var profileRes = _studioService.GetProfile();
            if (profileRes.IsSuccess && profileRes.Data is not null && !string.IsNullOrWhiteSpace(profileRes.Data.CurrencySymbol))
            {
                _currencySymbol = profileRes.Data.CurrencySymbol;
            }
        }

        var result = _clientService.ListClients(_searchInput.Value, _showArchivedCheck.Checked);
        if (!result.IsSuccess || result.Data is null)
        {
            ShowBanner(result.Error?.Message ?? "Unable to load clients.");
            return;
        }

        var previousSelectedId = _selectedClientId;

        _loadedClients.Clear();
        _loadedClients.AddRange(result.Data);

        _hoveredRowIndex = -1;
        _suppressSelectionChange = true;
        _grid.Rows.Clear();
        foreach (var client in _loadedClients)
        {
            _grid.Rows.Add(
                client.FullName,
                string.IsNullOrWhiteSpace(client.CompanyName) ? "—" : client.CompanyName,
                string.IsNullOrWhiteSpace(client.Email) ? "—" : client.Email,
                client.ActiveProjectsCount.ToString(),
                client.IsArchived ? "ARCHIVED" : "ACTIVE",
                "edit →",
                client.IsArchived ? "unarchive →" : "archive");
        }

        _emptyStateLabel.Visible = _loadedClients.Count == 0;
        _grid.Visible = _loadedClients.Count > 0;

        var selectedIdx = previousSelectedId.HasValue
            ? _loadedClients.FindIndex(c => c.Id == previousSelectedId.Value)
            : -1;
        if (selectedIdx < 0 && _loadedClients.Count > 0)
        {
            selectedIdx = 0;
        }

        if (selectedIdx >= 0 && _grid.Rows.Count > selectedIdx)
        {
            _grid.ClearSelection();
            _grid.Rows[selectedIdx].Selected = true;
            if (_grid.Columns.Count > 0 && _grid.Visible)
            {
                _grid.CurrentCell = _grid.Rows[selectedIdx].Cells[0];
            }
            _selectedClientId = _loadedClients[selectedIdx].Id;
        }
        else
        {
            _selectedClientId = null;
        }
        _suppressSelectionChange = false;

        LoadSelectedClientDetail();
    }

    public void OpenNewClientModal()
    {
        if (_typography is null)
        {
            return;
        }

        using var modal = new ClientEditorModal(_clientService, _palette, _typography);
        ModalDialogHelper.ClampModalToWorkingArea(modal, FindForm(), 460, 520);
        if (ModalDialogHelper.ShowWithBackdrop(modal, FindForm()) == DialogResult.OK)
        {
            RefreshClients();
        }
    }

    public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        _palette = palette;
        _typography = typography;
        BackColor = palette.Background;
        _toolbarPanel.BackColor = palette.Background;

        _titleLabel.Font = typography.PageTitle;
        _titleLabel.ForeColor = palette.Ink;
        _titleLabel.BackColor = palette.Background;
        _titleLabel.Text = typography.FormatDisplayText("clients");

        _sectionLabel.Font = typography.SectionHeader;
        _sectionLabel.ForeColor = palette.TextMuted;
        _sectionLabel.BackColor = palette.Background;
        _sectionLabel.Text = typography.FormatDisplayText("01 — directory");
        _sectionRule.BackColor = palette.Gray200;

        _searchInput.ApplyTheme(palette, typography);
        _showArchivedCheck.Font = typography.SmallUI;
        _showArchivedCheck.ForeColor = palette.Ink;
        _showArchivedCheck.BackColor = palette.Background;
        _newClientButton.ApplyTheme(palette, typography);

        _bannerLabel.Font = typography.MicroLabel;
        _bannerLabel.ForeColor = palette.Ink;
        _bannerLabel.BackColor = palette.Gray50;

        _emptyStateLabel.Font = typography.BodyUI;
        _emptyStateLabel.ForeColor = palette.Gray500;
        _emptyStateLabel.BackColor = palette.Background;

        HairlineGridStyler.Apply(_grid, palette, typography);
        ApplyColumnSpecificTypography(palette, typography);
        ApplyDetailDrawerTheme(palette, typography);
    }

    public bool TrySaveChanges() => true;

    public void DiscardChanges()
    {
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _subscription.Dispose();
        }
        base.Dispose(disposing);
    }

    private void ConfigureGridColumns()
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColName",
            HeaderText = "CLIENT",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 28
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColCompany",
            HeaderText = "COMPANY",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 20
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColEmail",
            HeaderText = "EMAIL",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 24
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColActiveProjects",
            HeaderText = "ACTIVE PROJECTS",
            Width = 124
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColStatus",
            HeaderText = "STATUS",
            Width = 98
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColEdit",
            HeaderText = string.Empty,
            Width = 68
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColArchive",
            HeaderText = string.Empty,
            Width = 96
        });
    }

    private void ApplyColumnSpecificTypography(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        if (_grid.Columns["ColEmail"] is { } emailCol)
        {
            emailCol.DefaultCellStyle.Font = typography.InputMono;
            emailCol.DefaultCellStyle.ForeColor = palette.Gray500;
        }
        if (_grid.Columns["ColActiveProjects"] is { } projCol)
        {
            projCol.DefaultCellStyle.Font = typography.InputMono;
            projCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        if (_grid.Columns["ColStatus"] is { } statusCol)
        {
            statusCol.DefaultCellStyle.Font = typography.MicroLabel;
            statusCol.DefaultCellStyle.ForeColor = palette.TextMuted;
        }
        if (_grid.Columns["ColEdit"] is { } editCol)
        {
            editCol.DefaultCellStyle.Font = typography.ButtonMono;
            editCol.DefaultCellStyle.ForeColor = palette.Ink;
        }
        if (_grid.Columns["ColArchive"] is { } archiveCol)
        {
            archiveCol.DefaultCellStyle.Font = typography.ButtonMono;
            archiveCol.DefaultCellStyle.ForeColor = palette.TextMuted;
        }
    }

    private void OnGridCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _loadedClients.Count)
        {
            return;
        }

        var client = _loadedClients[e.RowIndex];
        var colName = _grid.Columns[e.ColumnIndex].Name;
        if (colName == "ColEdit")
        {
            OpenEditClientModal(client);
        }
        else if (colName == "ColArchive")
        {
            _ = ExecuteArchiveToggle(client);
        }
        else
        {
            _selectedClientId = client.Id;
            LoadSelectedClientDetail();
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
        if (idx < 0 || idx >= _loadedClients.Count)
        {
            return;
        }

        var nextId = _loadedClients[idx].Id;
        if (nextId != _selectedClientId)
        {
            _selectedClientId = nextId;
            LoadSelectedClientDetail();
        }
    }

    private void ConfigureDetailDrawer()
    {
        _detailPanel.Dock = DockStyle.Bottom;
        _detailPanel.Height = 148;
        _detailPanel.Padding = new Padding(0, 8, 0, 0);
        _detailPanel.SizeChanged += (_, _) =>
        {
            var availW = Math.Max(220, _detailPanel.ClientSize.Width);
            _detailContent.Width = availW;
            _detailMetricsFlow.Width = availW;
            var prefH = Math.Max(68, _detailMetricsFlow.GetPreferredSize(new Size(availW, 0)).Height);
            _detailMetricsFlow.Height = prefH;
            _detailContent.Height = 32 + prefH;
            var desiredDrawerH = Math.Max(148, 44 + 32 + prefH);
            if (_detailPanel.Height != desiredDrawerH)
            {
                _detailPanel.Height = desiredDrawerH;
            }
        };

        _detailTopRule.Dock = DockStyle.Top;
        _detailTopRule.Height = 1;

        _detailSectionLabel.Location = new Point(0, 10);
        _detailSectionLabel.AutoSize = true;

        _detailRule.Location = new Point(0, 32);
        _detailRule.Size = new Size(900, 1);
        _detailRule.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        _detailEmptyLabel.Location = new Point(0, 48);
        _detailEmptyLabel.AutoSize = true;
        _detailEmptyLabel.Text = "Select a client row to inspect project counts, billed totals, and unpaid balance.";

        _detailContent.Location = new Point(0, 40);
        _detailContent.Size = new Size(920, 100);
        _detailContent.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _detailContent.Visible = false;

        _detailTitleLabel.Location = new Point(0, 0);
        _detailTitleLabel.AutoSize = true;

        _detailMetricsFlow.Location = new Point(0, 28);
        _detailMetricsFlow.Size = new Size(920, 68);
        _detailMetricsFlow.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _detailMetricsFlow.FlowDirection = FlowDirection.LeftToRight;
        _detailMetricsFlow.WrapContents = true;

        string[] captions = ["PROJECTS (ACTIVE / TOTAL)", "TOTAL BILLED", "TOTAL PAID", "UNPAID BALANCE"];
        foreach (var caption in captions)
        {
            var card = new Panel
            {
                Size = new Size(204, 60),
                Margin = new Padding(0, 0, 14, 0),
                Padding = new Padding(10, 6, 10, 6)
            };
            var capLabel = new Label
            {
                Location = new Point(10, 6),
                AutoSize = true,
                Text = caption
            };
            var valLabel = new Label
            {
                Location = new Point(10, 26),
                AutoSize = true,
                Text = "—"
            };
            card.Controls.Add(capLabel);
            card.Controls.Add(valLabel);
            _metricCards.Add((capLabel, valLabel));
            _detailMetricsFlow.Controls.Add(card);
        }

        _detailContent.Controls.Add(_detailTitleLabel);
        _detailContent.Controls.Add(_detailMetricsFlow);

        _detailPanel.Controls.Add(_detailContent);
        _detailPanel.Controls.Add(_detailEmptyLabel);
        _detailPanel.Controls.Add(_detailRule);
        _detailPanel.Controls.Add(_detailSectionLabel);
        _detailPanel.Controls.Add(_detailTopRule);
    }

    private void ApplyDetailDrawerTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        _detailPanel.BackColor = palette.Background;
        _detailTopRule.BackColor = palette.Gray200;
        _detailSectionLabel.Font = typography.SectionHeader;
        _detailSectionLabel.ForeColor = palette.TextMuted;
        _detailSectionLabel.BackColor = palette.Background;
        _detailSectionLabel.Text = typography.FormatDisplayText("02 — client detail");
        _detailRule.BackColor = palette.Gray200;

        _detailEmptyLabel.Font = typography.SmallUI;
        _detailEmptyLabel.ForeColor = palette.Gray500;
        _detailEmptyLabel.BackColor = palette.Background;

        _detailContent.BackColor = palette.Background;
        _detailTitleLabel.Font = typography.Heading2;
        _detailTitleLabel.ForeColor = palette.Ink;
        _detailTitleLabel.BackColor = palette.Background;

        _detailMetricsFlow.BackColor = palette.Background;
        foreach (var (caption, value) in _metricCards)
        {
            if (caption.Parent is Panel card)
            {
                card.BackColor = palette.Gray50;
            }
            caption.Font = typography.MicroLabel;
            caption.ForeColor = palette.TextMuted;
            caption.BackColor = palette.Gray50;

            value.Font = typography.Heading2;
            value.ForeColor = palette.Ink;
            value.BackColor = palette.Gray50;
        }
    }

    private void LoadSelectedClientDetail()
    {
        if (!_selectedClientId.HasValue)
        {
            _selectedSummary = null;
            _detailContent.Visible = false;
            _detailEmptyLabel.Visible = true;
            return;
        }

        var summaryRes = _clientService.GetClientSummary(_selectedClientId.Value);
        if (!summaryRes.IsSuccess || summaryRes.Data is null)
        {
            _selectedSummary = null;
            _detailContent.Visible = false;
            _detailEmptyLabel.Visible = true;
            return;
        }

        var summary = summaryRes.Data;
        _selectedSummary = summary;
        _detailEmptyLabel.Visible = false;
        _detailContent.Visible = true;

        _detailTitleLabel.Text = string.IsNullOrWhiteSpace(summary.CompanyName)
            ? summary.FullName
            : $"{summary.FullName} · {summary.CompanyName}";

        _metricCards[0].Value.Text = $"{summary.ActiveProjectsCount} / {summary.TotalProjectsCount}";
        _metricCards[1].Value.Text = $"{_currencySymbol}{summary.TotalBilledAmount.ToString("N2", CultureInfo.InvariantCulture)}";
        _metricCards[2].Value.Text = $"{_currencySymbol}{summary.TotalPaidAmount.ToString("N2", CultureInfo.InvariantCulture)}";
        _metricCards[3].Value.Text = $"{_currencySymbol}{summary.TotalUnpaidBalance.ToString("N2", CultureInfo.InvariantCulture)}";
    }

    private void OnGridCellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0 && e.RowIndex < _loadedClients.Count)
        {
            OpenEditClientModal(_loadedClients[e.RowIndex]);
        }
    }

    private void OnGridKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && _grid.CurrentRow is { Index: >= 0 } row && row.Index < _loadedClients.Count)
        {
            e.Handled = true;
            OpenEditClientModal(_loadedClients[row.Index]);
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

        var isAction = e.RowIndex >= 0 && e.ColumnIndex >= 0 &&
                       _grid.Columns[e.ColumnIndex].Name is "ColEdit" or "ColArchive";
        _grid.Cursor = isAction ? Cursors.Hand : Cursors.Default;
    }

    private void OnGridCellMouseLeave(object? sender, DataGridViewCellEventArgs e)
    {
        if (_hoveredRowIndex >= 0 && _hoveredRowIndex < _grid.Rows.Count)
        {
            _grid.Rows[_hoveredRowIndex].DefaultCellStyle.BackColor = _palette.Background;
        }
        _hoveredRowIndex = -1;
        _grid.Cursor = Cursors.Default;
    }

    private void OpenEditClientModal(Client client)
    {
        if (_typography is null)
        {
            return;
        }

        using var modal = new ClientEditorModal(_clientService, _palette, _typography, client);
        ModalDialogHelper.ClampModalToWorkingArea(modal, FindForm(), 460, 520);
        if (ModalDialogHelper.ShowWithBackdrop(modal, FindForm()) == DialogResult.OK)
        {
            RefreshClients();
        }
    }

    private bool ExecuteArchiveToggle(Client client)
    {
        var result = client.IsArchived
            ? _clientService.UnarchiveClient(client.Id)
            : _clientService.ArchiveClient(client.Id);

        if (!result.IsSuccess)
        {
            ShowBanner(result.Error?.Message ?? "Unable to update client archive state.");
            return false;
        }

        RefreshClients();
        return true;
    }

    private void ShowBanner(string message)
    {
        _bannerLabel.Text = $"! {message.ToUpperInvariant()}";
        _bannerLabel.Visible = true;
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
                BeginInvoke(RefreshClients);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            return;
        }

        RefreshClients();
    }
}
