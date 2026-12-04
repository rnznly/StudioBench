using System.Drawing;
using System.Windows.Forms;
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

    private readonly List<Client> _loadedClients = [];
    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private TypographyRegistry? _typography;
    private int _hoveredRowIndex = -1;

    public ClientsView(IClientService clientService, IEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(clientService);
        ArgumentNullException.ThrowIfNull(eventBus);

        _clientService = clientService;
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
        _grid.CellClick += OnGridCellClick;
        _grid.CellDoubleClick += OnGridCellDoubleClick;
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

        Controls.Add(gridHost);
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

    internal void SetSearchForTest(string search, bool includeArchived)
    {
        _searchInput.Value = search;
        _showArchivedCheck.Checked = includeArchived;
        RefreshClients();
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
        var result = _clientService.ListClients(_searchInput.Value, _showArchivedCheck.Checked);
        if (!result.IsSuccess || result.Data is null)
        {
            ShowBanner(result.Error?.Message ?? "Unable to load clients.");
            return;
        }

        _loadedClients.Clear();
        _loadedClients.AddRange(result.Data);

        _hoveredRowIndex = -1;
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
            DomainEventTypes.ClientRecordCreated or
            DomainEventTypes.ClientRecordUpdated or
            DomainEventTypes.ClientRecordArchived or
            DomainEventTypes.ClientRecordUnarchived or
            DomainEventTypes.ProjectRecordCreated or
            DomainEventTypes.ProjectRecordUpdated or
            DomainEventTypes.ProjectStatusChanged))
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
