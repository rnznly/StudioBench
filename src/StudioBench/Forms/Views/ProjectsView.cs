using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Forms.Modals;
using StudioBench.Models;
using StudioBench.Services.Validation;
using StudioBench.UI;

namespace StudioBench.Forms.Views;

/// <summary>
/// Stage 1 + Stage 2 Projects module (<c>Ctrl+3</c>, <c>CodeAnastasyaMinimal.md</c> §6.2):
/// master-detail project list, multi-status &amp; pending-deliverables filters, deliverables checklist,
/// and revision counter with <c>2px</c> <c>Ink</c>-bordered <c>! LIMIT EXCEEDED</c> alert.
/// </summary>
public sealed class ProjectsView : UserControl, IThemeableView
{
    private readonly IProjectService _projectService;
    private readonly IClientService _clientService;
    private readonly IStudioService _studioService;
    private readonly IEventBus _eventBus;
    private readonly IDisposable _subscription;

    private readonly Label _titleLabel = new();
    private readonly Label _workSectionLabel = new();
    private readonly Panel _workRule = new();
    private readonly Panel _toolbarPanel = new();
    private readonly FlowLayoutPanel _filterBar = new();
    private readonly MonochromeButton _newProjectButton = new() { Text = "new project", Kind = MonochromeButtonKind.Primary };
    private readonly Label _bannerLabel = new();

    private readonly SplitContainer _splitHost = new();
    private readonly DataGridView _grid = new();
    private readonly Label _emptyListLabel = new();

    private readonly Panel _detailPanel = new();
    private readonly Label _detailEmptyLabel = new();
    private readonly Panel _detailContent = new();
    private readonly Label _detailTitleLabel = new();
    private readonly Label _detailMetaLabel = new();
    private readonly StatusPillLabel _detailStatusPill = new();
    private readonly MonochromeButton _editProjectBtn = new() { Text = "edit project →", Kind = MonochromeButtonKind.InlineLink };
    private readonly FlowLayoutPanel _transitionBar = new();

    private readonly Label _deliverablesHeader = new();
    private readonly Panel _deliverablesRule = new();
    private readonly Panel _addDeliverableHost = new();
    private readonly MonochromeInputField _addDeliverableField = new() { FieldLabel = string.Empty, PlaceholderText = "Add deliverable title...", MaxInputLength = 150 };
    private readonly MonochromeButton _addDeliverableBtn = new() { Text = "add →", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeErrorProvider _deliverableErrorProvider = new();
    private readonly FlowLayoutPanel _deliverablesList = new();
    private readonly Label _deliverablesEmptyLabel = new();

    private readonly Label _revisionsHeader = new();
    private readonly Panel _revisionsRule = new();
    private readonly Panel _revisionsCard = new();
    private readonly Label _revisionCounterLabel = new();
    private readonly MonochromeButton _logRevisionBtn = new() { Text = "+1 revision", Kind = MonochromeButtonKind.Secondary };
    private readonly StatusPillLabel _limitExceededPill = new()
    {
        Text = "! LIMIT EXCEEDED",
        Variant = StatusBadgeVariant.CriticalAlert,
        Visible = false,
        Width = 176,
        Height = 24
    };

    private readonly Dictionary<string, FilterPillButton> _filterButtons = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, string> _clientNameLookup = [];
    private readonly Dictionary<int, IReadOnlyList<Deliverable>> _deliverablesCache = [];
    private readonly List<Project> _allProjects = [];
    private readonly List<Project> _visibleProjects = [];
    private readonly List<Deliverable> _selectedDeliverables = [];

    private Project? _selectedProject;
    private string? _activePreset = "ALL";
    private string _currencySymbol = "₱";
    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private TypographyRegistry? _typography;
    private bool _reducedMotion;
    private bool _isRevisionLimitAlertActive;
    private int _hoveredRowIndex = -1;
    private bool _suppressSelectionChange;

    public ProjectsView(
        IProjectService projectService,
        IClientService clientService,
        IStudioService studioService,
        IEventBus eventBus)
    {
        ArgumentNullException.ThrowIfNull(projectService);
        ArgumentNullException.ThrowIfNull(clientService);
        ArgumentNullException.ThrowIfNull(studioService);
        ArgumentNullException.ThrowIfNull(eventBus);

        _projectService = projectService;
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

        _workSectionLabel.Dock = DockStyle.Top;
        _workSectionLabel.Height = 28;
        _workSectionLabel.TextAlign = ContentAlignment.BottomLeft;

        _workRule.Dock = DockStyle.Top;
        _workRule.Height = 1;

        _toolbarPanel.Dock = DockStyle.Top;
        _toolbarPanel.Height = 72;
        _toolbarPanel.Padding = new Padding(0, 10, 0, 8);

        _filterBar.Location = new Point(0, 10);
        _filterBar.Size = new Size(760, 56);
        _filterBar.FlowDirection = FlowDirection.LeftToRight;
        _filterBar.WrapContents = true;

        AddFilterPill("ALL", "ALL");
        AddFilterPill("ActiveOnly", "ACTIVE");
        AddFilterPill("HasPendingDeliverables", "PENDING DELIVERABLES");
        AddFilterPill("Lead", "LEAD");
        AddFilterPill("InProgress", "IN PROGRESS");
        AddFilterPill("ForReview", "FOR REVIEW");
        AddFilterPill("Completed", "COMPLETED");
        AddFilterPill("Archived", "ARCHIVED");

        _newProjectButton.Size = new Size(128, 36);
        _newProjectButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _newProjectButton.Location = new Point(Math.Max(640, _toolbarPanel.Width - _newProjectButton.Width), 14);
        _newProjectButton.Click += (_, _) => OpenNewProjectModal();

        _toolbarPanel.SizeChanged += (_, _) => LayoutToolbar();
        LayoutToolbar();

        _toolbarPanel.Controls.Add(_filterBar);
        _toolbarPanel.Controls.Add(_newProjectButton);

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
        _grid.KeyDown += OnGridKeyDown;
        _grid.HandleCreated += (_, _) =>
        {
            if (_typography is not null)
            {
                HairlineGridStyler.Apply(_grid, _palette, _typography);
            }
        };

        _emptyListLabel.Dock = DockStyle.Top;
        _emptyListLabel.Height = 44;
        _emptyListLabel.Text = "No projects match the selected filter.";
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
        Controls.Add(_workRule);
        Controls.Add(_workSectionLabel);
        Controls.Add(_titleLabel);

        _subscription = _eventBus.SubscribeAll(OnDomainEventReceived);
        RefreshProjects();
    }

    public bool HasUnsavedChanges => false;

    public string? ActivePreset => _activePreset;

    internal IReadOnlyList<Project> LoadedProjects => _visibleProjects;

    internal Project? SelectedProject => _selectedProject;

    internal IReadOnlyList<Deliverable> SelectedDeliverables => _selectedDeliverables;

    internal bool IsRevisionLimitBadgeVisibleForTest => _isRevisionLimitAlertActive;

    internal string RevisionCounterTextForTest => _revisionCounterLabel.Text;

    public void SetPresetFilter(string? preset)
    {
        _activePreset = string.IsNullOrWhiteSpace(preset) ? "ALL" : preset;
        UpdateFilterPillSelectionStates();
        ApplyFilterAndBind();
    }

    public void SetReducedMotion(bool reducedMotion)
    {
        _reducedMotion = reducedMotion;
        if (_typography is not null)
        {
            _limitExceededPill.ApplyTheme(_palette, _typography, _reducedMotion);
            _detailStatusPill.ApplyTheme(_palette, _typography, _reducedMotion);
        }
    }

    public void RefreshProjects()
    {
        _bannerLabel.Visible = false;
        _deliverablesCache.Clear();

        var profileResult = _studioService.GetProfile();
        if (profileResult.IsSuccess && profileResult.Data is not null && !string.IsNullOrWhiteSpace(profileResult.Data.CurrencySymbol))
        {
            _currencySymbol = profileResult.Data.CurrencySymbol;
        }

        _clientNameLookup.Clear();
        var clientsResult = _clientService.ListClients(search: null, includeArchived: true);
        if (clientsResult.IsSuccess && clientsResult.Data is not null)
        {
            foreach (var c in clientsResult.Data)
            {
                _clientNameLookup[c.Id] = c.FullName;
            }
        }

        var projectsResult = _projectService.ListProjects();
        if (!projectsResult.IsSuccess || projectsResult.Data is null)
        {
            ShowBanner(projectsResult.Error?.Message ?? "Unable to load projects.");
            return;
        }

        _allProjects.Clear();
        _allProjects.AddRange(projectsResult.Data);
        ApplyFilterAndBind();
    }

    public void OpenNewProjectModal()
    {
        if (_typography is null)
        {
            return;
        }

        using var modal = new ProjectEditorModal(_projectService, _clientService, _palette, _typography);
        ModalDialogHelper.ClampModalToWorkingArea(modal, FindForm(), 480, 620);
        if (ModalDialogHelper.ShowWithBackdrop(modal, FindForm()) == DialogResult.OK && modal.SavedProject is not null)
        {
            RefreshProjects();
            SelectProjectByIdForTest(modal.SavedProject.Id);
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
        _transitionBar.BackColor = palette.Background;
        _addDeliverableHost.BackColor = palette.Background;
        _deliverablesList.BackColor = palette.Background;
        _revisionsCard.BackColor = palette.Gray50;

        _titleLabel.Font = typography.PageTitle;
        _titleLabel.ForeColor = palette.Ink;
        _titleLabel.BackColor = palette.Background;
        _titleLabel.Text = typography.FormatDisplayText("projects");

        _workSectionLabel.Font = typography.SectionHeader;
        _workSectionLabel.ForeColor = palette.TextMuted;
        _workSectionLabel.BackColor = palette.Background;
        _workSectionLabel.Text = typography.FormatDisplayText("01 — active work");
        _workRule.BackColor = palette.Gray200;

        foreach (var pill in _filterButtons.Values)
        {
            pill.ApplyTheme(palette, typography);
        }

        _newProjectButton.ApplyTheme(palette, typography);
        LayoutToolbar();
        _bannerLabel.Font = typography.MicroLabel;
        _bannerLabel.ForeColor = palette.Ink;
        _bannerLabel.BackColor = palette.Gray50;

        _emptyListLabel.Font = typography.BodyUI;
        _emptyListLabel.ForeColor = palette.Gray500;
        _emptyListLabel.BackColor = palette.Background;

        _detailEmptyLabel.Font = typography.BodyUI;
        _detailEmptyLabel.ForeColor = palette.Gray500;
        _detailEmptyLabel.BackColor = palette.Background;

        _detailTitleLabel.Font = typography.Heading2;
        _detailTitleLabel.ForeColor = palette.Ink;
        _detailMetaLabel.Font = typography.MicroLabel;
        _detailMetaLabel.ForeColor = palette.TextMuted;
        _detailStatusPill.ApplyTheme(palette, typography, _reducedMotion);
        _editProjectBtn.ApplyTheme(palette, typography);

        _deliverablesHeader.Font = typography.SectionHeader;
        _deliverablesHeader.ForeColor = palette.TextMuted;
        _deliverablesHeader.Text = typography.FormatDisplayText("02 — deliverables");
        _deliverablesRule.BackColor = palette.Gray200;

        _deliverableErrorProvider.ApplyTheme(palette);
        _addDeliverableField.ApplyTheme(palette, typography);
        _addDeliverableBtn.ApplyTheme(palette, typography);
        _deliverablesEmptyLabel.Font = typography.SmallUI;
        _deliverablesEmptyLabel.ForeColor = palette.Gray500;

        _revisionsHeader.Font = typography.SectionHeader;
        _revisionsHeader.ForeColor = palette.TextMuted;
        _revisionsHeader.Text = typography.FormatDisplayText("03 — revisions");
        _revisionsRule.BackColor = palette.Gray200;
        _revisionCounterLabel.Font = typography.Heading2;
        _revisionCounterLabel.ForeColor = palette.Ink;
        _revisionCounterLabel.BackColor = palette.Gray50;
        _logRevisionBtn.ApplyTheme(palette, typography);
        _limitExceededPill.ApplyTheme(palette, typography, _reducedMotion);

        HairlineGridStyler.Apply(_grid, palette, typography);
        ApplyGridColumnTypography(palette, typography);
        RenderSelectedProjectDetail();
        _revisionsCard.Invalidate();
    }

    public bool TrySaveChanges() => true;

    public void DiscardChanges()
    {
    }

    internal bool SelectProjectByIdForTest(int projectId)
    {
        var idx = _visibleProjects.FindIndex(p => p.Id == projectId);
        if (idx < 0)
        {
            return false;
        }

        if (_grid.Rows.Count > idx)
        {
            _suppressSelectionChange = true;
            _grid.ClearSelection();
            _grid.Rows[idx].Selected = true;
            _suppressSelectionChange = false;
        }

        _selectedProject = _visibleProjects[idx];
        RenderSelectedProjectDetail();
        return true;
    }

    internal bool ClickLogRevisionForTest() => ExecuteLogRevision();

    internal bool AddDeliverableForTest(string title)
    {
        _addDeliverableField.Value = title;
        return ExecuteAddDeliverable();
    }

    internal bool ToggleDeliverableForTest(int deliverableId, bool isCompleted) =>
        ExecuteToggleDeliverable(deliverableId, isCompleted);

    internal bool DeleteDeliverableForTest(int deliverableId) =>
        ExecuteDeleteDeliverable(deliverableId);

    internal bool TransitionSelectedStatusForTest(ProjectStatus status) =>
        ExecuteStatusTransition(status);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _subscription.Dispose();
            _deliverableErrorProvider.Dispose();
        }
        base.Dispose(disposing);
    }

    private void AddFilterPill(string key, string label)
    {
        var pill = new FilterPillButton(label, () => SetPresetFilter(key));
        _filterButtons[key] = pill;
        _filterBar.Controls.Add(pill);
        UpdateFilterPillSelectionStates();
    }

    private void LayoutToolbar()
    {
        var ctaX = Math.Max(180, _toolbarPanel.Width - _newProjectButton.Width);
        _newProjectButton.Location = new Point(ctaX, 14);
        var filterWidth = Math.Max(160, ctaX - 16);
        _filterBar.MaximumSize = new Size(filterWidth, 0);
        var preferred = _filterBar.GetPreferredSize(new Size(filterWidth, 0));
        _filterBar.Size = new Size(filterWidth, Math.Max(34, preferred.Height));
        var targetHeight = Math.Max(64, _filterBar.Bottom + 8);
        if (_toolbarPanel.Height != targetHeight)
        {
            _toolbarPanel.Height = targetHeight;
        }
    }

    private void UpdateFilterPillSelectionStates()
    {
        foreach (var (key, btn) in _filterButtons)
        {
            btn.SetSelected(string.Equals(key, _activePreset ?? "ALL", StringComparison.OrdinalIgnoreCase));
        }
    }

    private void ConfigureGridColumns()
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColTitle",
            HeaderText = "PROJECT",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 34
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColClient",
            HeaderText = "CLIENT",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 22
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColStatus",
            HeaderText = "STATUS",
            Width = 114
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColRevisions",
            HeaderText = "REV",
            Width = 78
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColDue",
            HeaderText = "DUE",
            Width = 96
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ColRate",
            HeaderText = "RATE",
            Width = 104
        });
    }

    private void ApplyGridColumnTypography(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        if (_grid.Columns["ColStatus"] is { } statusCol)
        {
            statusCol.DefaultCellStyle.Font = typography.MicroLabel;
            statusCol.DefaultCellStyle.ForeColor = palette.Ink;
        }
        if (_grid.Columns["ColRevisions"] is { } revCol)
        {
            revCol.DefaultCellStyle.Font = typography.InputMono;
            revCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        if (_grid.Columns["ColDue"] is { } dueCol)
        {
            dueCol.DefaultCellStyle.Font = typography.InputMono;
            dueCol.DefaultCellStyle.ForeColor = palette.TextMuted;
        }
        if (_grid.Columns["ColRate"] is { } rateCol)
        {
            rateCol.DefaultCellStyle.Font = typography.InputMono;
            rateCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
    }

    private void BuildDetailPane()
    {
        _detailPanel.Dock = DockStyle.Fill;
        _detailPanel.AutoScroll = true;
        _detailPanel.Padding = new Padding(18, 4, 4, 16);

        _detailEmptyLabel.Dock = DockStyle.Top;
        _detailEmptyLabel.Height = 48;
        _detailEmptyLabel.Text = "Select a project to manage deliverables and revisions.";
        _detailEmptyLabel.TextAlign = ContentAlignment.MiddleLeft;

        _detailContent.Dock = DockStyle.Fill;
        _detailContent.AutoScroll = true;

        var headerRow = new Panel { Dock = DockStyle.Top, Height = 58 };
        _detailTitleLabel.Location = new Point(0, 0);
        _detailTitleLabel.Size = new Size(280, 30);
        _detailTitleLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _detailTitleLabel.AutoEllipsis = true;

        _editProjectBtn.Size = new Size(106, 26);
        _editProjectBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _editProjectBtn.Location = new Point(290, 2);
        _editProjectBtn.Click += (_, _) => OpenEditSelectedProjectModal();

        headerRow.SizeChanged += (_, _) =>
        {
            _editProjectBtn.Location = new Point(Math.Max(180, headerRow.Width - _editProjectBtn.Width), 2);
            _detailTitleLabel.Width = Math.Max(120, _editProjectBtn.Left - 8);
        };

        _detailStatusPill.Location = new Point(0, 32);
        _detailStatusPill.Width = 114;

        _detailMetaLabel.Location = new Point(124, 35);
        _detailMetaLabel.Size = new Size(260, 18);
        _detailMetaLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _detailMetaLabel.AutoEllipsis = true;

        headerRow.Controls.Add(_detailTitleLabel);
        headerRow.Controls.Add(_editProjectBtn);
        headerRow.Controls.Add(_detailStatusPill);
        headerRow.Controls.Add(_detailMetaLabel);

        _transitionBar.Dock = DockStyle.Top;
        _transitionBar.AutoSize = true;
        _transitionBar.MaximumSize = new Size(640, 0);
        _transitionBar.Padding = new Padding(0, 4, 0, 10);
        _transitionBar.FlowDirection = FlowDirection.LeftToRight;
        _transitionBar.WrapContents = true;

        _deliverablesHeader.Dock = DockStyle.Top;
        _deliverablesHeader.Height = 28;
        _deliverablesHeader.TextAlign = ContentAlignment.BottomLeft;
        _deliverablesRule.Dock = DockStyle.Top;
        _deliverablesRule.Height = 1;

        _addDeliverableHost.Dock = DockStyle.Top;
        _addDeliverableHost.Height = 64;
        _addDeliverableHost.Padding = new Padding(0, 8, 0, 4);

        _deliverableErrorProvider.Inner.ContainerControl = this;
        _addDeliverableField.AttachErrorProvider(_deliverableErrorProvider);
        _addDeliverableField.Location = new Point(0, 4);
        _addDeliverableField.Width = 260;
        _addDeliverableField.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _addDeliverableField.InputTextChanged += (_, _) => _addDeliverableField.ClearError();
        _addDeliverableField.InnerTextBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ExecuteAddDeliverable();
            }
        };

        _addDeliverableBtn.Size = new Size(78, 34);
        _addDeliverableBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _addDeliverableBtn.Location = new Point(268, 22);
        _addDeliverableBtn.Click += (_, _) => ExecuteAddDeliverable();

        _addDeliverableHost.SizeChanged += (_, _) =>
        {
            var btnX = Math.Max(180, _addDeliverableHost.Width - _addDeliverableBtn.Width);
            _addDeliverableBtn.Location = new Point(btnX, 22);
            _addDeliverableField.Width = Math.Max(140, btnX - 8);
        };

        _addDeliverableHost.Controls.Add(_addDeliverableField);
        _addDeliverableHost.Controls.Add(_addDeliverableBtn);

        _deliverablesList.Dock = DockStyle.Top;
        _deliverablesList.AutoSize = true;
        _deliverablesList.FlowDirection = FlowDirection.TopDown;
        _deliverablesList.WrapContents = false;
        _deliverablesList.Padding = new Padding(0, 4, 0, 12);

        _deliverablesEmptyLabel.AutoSize = true;
        _deliverablesEmptyLabel.Text = "No deliverables added yet.";

        _revisionsHeader.Dock = DockStyle.Top;
        _revisionsHeader.Height = 28;
        _revisionsHeader.TextAlign = ContentAlignment.BottomLeft;
        _revisionsRule.Dock = DockStyle.Top;
        _revisionsRule.Height = 1;

        _revisionsCard.Dock = DockStyle.Top;
        _revisionsCard.Height = 86;
        _revisionsCard.Padding = new Padding(14);
        _revisionsCard.Paint += (_, e) =>
            RoundedDrawing.FillAndDrawRounded(e.Graphics, _revisionsCard.ClientRectangle, 10, _palette.Gray50, _palette.Gray200, 1f);

        _revisionCounterLabel.Location = new Point(14, 14);
        _revisionCounterLabel.Size = new Size(140, 32);
        _revisionCounterLabel.Text = "0 / 3";

        _logRevisionBtn.Location = new Point(164, 14);
        _logRevisionBtn.Size = new Size(116, 32);
        _logRevisionBtn.Click += (_, _) => ExecuteLogRevision();

        _limitExceededPill.Location = new Point(14, 52);

        _revisionsCard.Controls.Add(_revisionCounterLabel);
        _revisionsCard.Controls.Add(_logRevisionBtn);
        _revisionsCard.Controls.Add(_limitExceededPill);

        // Reverse visual order for Dock = Top.
        _detailContent.Controls.Add(_revisionsCard);
        _detailContent.Controls.Add(_revisionsRule);
        _detailContent.Controls.Add(_revisionsHeader);
        _detailContent.Controls.Add(_deliverablesList);
        _detailContent.Controls.Add(_addDeliverableHost);
        _detailContent.Controls.Add(_deliverablesRule);
        _detailContent.Controls.Add(_deliverablesHeader);
        _detailContent.Controls.Add(_transitionBar);
        _detailContent.Controls.Add(headerRow);

        _detailPanel.Controls.Add(_detailContent);
        _detailPanel.Controls.Add(_detailEmptyLabel);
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
        var filterKey = _activePreset ?? "ALL";
        IEnumerable<Project> query = _allProjects;

        if (string.Equals(filterKey, "ActiveOnly", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(p => p.Status is ProjectStatus.InProgress or ProjectStatus.ForReview);
        }
        else if (string.Equals(filterKey, "HasPendingDeliverables", StringComparison.OrdinalIgnoreCase))
        {
            // CodeAnastasyaMinimal §6.3.A: load complete ListDeliverables(projectId) across active/open projects.
            query = query.Where(p =>
                p.Status is ProjectStatus.InProgress or ProjectStatus.ForReview &&
                HasIncompleteDeliverable(p.Id));
        }
        else if (!string.Equals(filterKey, "ALL", StringComparison.OrdinalIgnoreCase) &&
                 Enum.TryParse<ProjectStatus>(filterKey, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(p => p.Status == parsedStatus);
        }

        _visibleProjects.Clear();
        _visibleProjects.AddRange(query);

        var prevSelectedId = _selectedProject?.Id;
        _hoveredRowIndex = -1;
        _suppressSelectionChange = true;
        _grid.Rows.Clear();
        foreach (var project in _visibleProjects)
        {
            var clientName = _clientNameLookup.TryGetValue(project.ClientId, out var name)
                ? name
                : $"Client #{project.ClientId}";
            var revText = project.RevisionsUsed > project.MaxRevisions
                ? $"{project.RevisionsUsed} / {project.MaxRevisions} !"
                : $"{project.RevisionsUsed} / {project.MaxRevisions}";
            _grid.Rows.Add(
                project.Title,
                clientName,
                FormatStatusBadgeText(project.Status),
                revText,
                project.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "—",
                $"{_currencySymbol}{project.AgreedRate:N2}");
        }

        _emptyListLabel.Visible = _visibleProjects.Count == 0;
        _grid.Visible = _visibleProjects.Count > 0;

        if (_visibleProjects.Count > 0)
        {
            var matchIdx = prevSelectedId.HasValue
                ? _visibleProjects.FindIndex(p => p.Id == prevSelectedId.Value)
                : 0;
            var targetIdx = matchIdx >= 0 ? matchIdx : 0;
            if (_grid.Rows.Count > targetIdx)
            {
                _grid.ClearSelection();
                _grid.Rows[targetIdx].Selected = true;
            }
            _selectedProject = _visibleProjects[targetIdx];
        }
        else
        {
            _selectedProject = null;
        }
        _suppressSelectionChange = false;

        RenderSelectedProjectDetail();
    }

    private bool HasIncompleteDeliverable(int projectId)
    {
        if (!_deliverablesCache.TryGetValue(projectId, out var list))
        {
            var result = _projectService.ListDeliverables(projectId);
            list = result.IsSuccess && result.Data is not null
                ? result.Data
                : Array.Empty<Deliverable>();
            _deliverablesCache[projectId] = list;
        }

        return list.Any(d => !d.IsCompleted);
    }

    private void RenderSelectedProjectDetail()
    {
        if (_selectedProject is null)
        {
            _isRevisionLimitAlertActive = false;
            _limitExceededPill.Visible = false;
            _detailContent.Visible = false;
            _detailEmptyLabel.Visible = true;
            _selectedDeliverables.Clear();
            return;
        }

        _detailEmptyLabel.Visible = false;
        _detailContent.Visible = true;

        var clientName = _clientNameLookup.TryGetValue(_selectedProject.ClientId, out var name)
            ? name
            : $"Client #{_selectedProject.ClientId}";

        _detailTitleLabel.Text = _selectedProject.Title;
        _detailMetaLabel.Text = string.IsNullOrWhiteSpace(_selectedProject.Category)
            ? $"{clientName} · {_currencySymbol}{_selectedProject.AgreedRate:N2}"
            : $"{clientName} · {_selectedProject.Category} · {_currencySymbol}{_selectedProject.AgreedRate:N2}";

        _detailStatusPill.Text = FormatStatusBadgeText(_selectedProject.Status);
        _detailStatusPill.Variant = _selectedProject.Status is ProjectStatus.InProgress or ProjectStatus.ForReview
            ? StatusBadgeVariant.ClientActive
            : _selectedProject.Status == ProjectStatus.Archived
                ? StatusBadgeVariant.ClientArchived
                : StatusBadgeVariant.Neutral;

        RebuildTransitionButtons();
        LoadAndRenderDeliverables();

        var overLimit = _selectedProject.RevisionsUsed > _selectedProject.MaxRevisions;
        _revisionCounterLabel.Text = $"{_selectedProject.RevisionsUsed} / {_selectedProject.MaxRevisions}";
        _isRevisionLimitAlertActive = overLimit;
        _limitExceededPill.Visible = overLimit;
        if (_typography is not null)
        {
            _detailStatusPill.ApplyTheme(_palette, _typography, _reducedMotion);
            _limitExceededPill.ApplyTheme(_palette, _typography, _reducedMotion);
        }
    }

    private void RebuildTransitionButtons()
    {
        _transitionBar.SuspendLayout();
        while (_transitionBar.Controls.Count > 0)
        {
            var ctrl = _transitionBar.Controls[0];
            _transitionBar.Controls.RemoveAt(0);
            ctrl.Dispose();
        }

        if (_selectedProject is not null)
        {
            foreach (var candidate in Enum.GetValues<ProjectStatus>())
            {
                if (!ProjectValidators.IsTransitionAllowed(_selectedProject.Status, candidate))
                {
                    continue;
                }

                var targetStatus = candidate;
                var btn = new MonochromeButton
                {
                    Text = $"→ {FormatStatusActionLabel(targetStatus)}",
                    Kind = MonochromeButtonKind.Secondary,
                    Size = new Size(116, 28),
                    Margin = new Padding(0, 0, 6, 4)
                };
                if (_typography is not null)
                {
                    btn.ApplyTheme(_palette, _typography);
                }
                btn.Click += (_, _) => ExecuteStatusTransition(targetStatus);
                _transitionBar.Controls.Add(btn);
            }
        }

        _transitionBar.ResumeLayout();
    }

    private void LoadAndRenderDeliverables()
    {
        if (_selectedProject is null)
        {
            return;
        }

        if (!_deliverablesCache.TryGetValue(_selectedProject.Id, out var items))
        {
            var res = _projectService.ListDeliverables(_selectedProject.Id);
            if (!res.IsSuccess || res.Data is null)
            {
                ShowBanner(res.Error?.Message ?? "Unable to load deliverables.");
                items = Array.Empty<Deliverable>();
            }
            else
            {
                items = res.Data;
                _deliverablesCache[_selectedProject.Id] = items;
            }
        }

        _selectedDeliverables.Clear();
        _selectedDeliverables.AddRange(items);

        _deliverablesList.SuspendLayout();
        for (var i = _deliverablesList.Controls.Count - 1; i >= 0; i--)
        {
            var child = _deliverablesList.Controls[i];
            if (ReferenceEquals(child, _deliverablesEmptyLabel))
            {
                continue;
            }

            _deliverablesList.Controls.RemoveAt(i);
            child.Dispose();
        }
        _deliverablesList.Controls.Clear();

        if (_selectedDeliverables.Count == 0)
        {
            _deliverablesList.Controls.Add(_deliverablesEmptyLabel);
        }
        else
        {
            foreach (var d in _selectedDeliverables)
            {
                _deliverablesList.Controls.Add(CreateDeliverableRow(d));
            }
        }
        _deliverablesList.ResumeLayout();
    }

    private Panel CreateDeliverableRow(Deliverable deliverable)
    {
        var width = Math.Max(220, _detailPanel.ClientSize.Width - 40);
        var row = new Panel
        {
            Width = width,
            Height = 36,
            Margin = new Padding(0),
            BackColor = _palette.Background
        };
        row.Paint += (_, e) =>
        {
            using var pen = new Pen(_palette.Gray200, 1f);
            e.Graphics.DrawLine(pen, 0, row.Height - 1, row.Width - 1, row.Height - 1);
        };

        var check = new CheckBox
        {
            Checked = deliverable.IsCompleted,
            AutoSize = false,
            Width = Math.Max(140, width - 86),
            Height = 28,
            Location = new Point(0, 4),
            Text = deliverable.Title,
            Cursor = Cursors.Hand,
            BackColor = _palette.Background,
            ForeColor = deliverable.IsCompleted ? _palette.TextMuted : _palette.Ink
        };
        if (_typography is not null)
        {
            var baseFont = _typography.BodyUI;
            if (deliverable.IsCompleted)
            {
                var strikeFont = new Font(baseFont, FontStyle.Strikeout);
                check.Font = strikeFont;
                check.Disposed += (_, _) => strikeFont.Dispose();
            }
            else
            {
                check.Font = baseFont;
            }
        }
        check.CheckedChanged += (_, _) => ExecuteToggleDeliverable(deliverable.Id, check.Checked);

        var deleteBtn = new MonochromeButton
        {
            Text = "remove",
            Kind = MonochromeButtonKind.InlineLink,
            Size = new Size(72, 26),
            Location = new Point(Math.Max(150, width - 74), 4),
            AccessibleName = $"Remove deliverable {deliverable.Title}"
        };
        if (_typography is not null)
        {
            deleteBtn.ApplyTheme(_palette, _typography);
        }
        deleteBtn.Click += (_, _) => ExecuteDeleteDeliverable(deliverable.Id);

        row.Controls.Add(check);
        row.Controls.Add(deleteBtn);
        return row;
    }

    private void OnGridSelectionChanged(object? sender, EventArgs e)
    {
        if (_suppressSelectionChange || _grid.CurrentRow is null)
        {
            return;
        }

        var idx = _grid.CurrentRow.Index;
        if (idx >= 0 && idx < _visibleProjects.Count)
        {
            _selectedProject = _visibleProjects[idx];
            RenderSelectedProjectDetail();
        }
    }

    private void OnGridCellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0 && e.RowIndex < _visibleProjects.Count)
        {
            _selectedProject = _visibleProjects[e.RowIndex];
            OpenEditSelectedProjectModal();
        }
    }

    private void OnGridKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && _grid.CurrentRow is { Index: >= 0 } row && row.Index < _visibleProjects.Count)
        {
            e.Handled = true;
            _selectedProject = _visibleProjects[row.Index];
            OpenEditSelectedProjectModal();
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

    private void OpenEditSelectedProjectModal()
    {
        if (_typography is null || _selectedProject is null)
        {
            return;
        }

        using var modal = new ProjectEditorModal(_projectService, _clientService, _palette, _typography, _selectedProject);
        ModalDialogHelper.ClampModalToWorkingArea(modal, FindForm(), 480, 620);
        if (ModalDialogHelper.ShowWithBackdrop(modal, FindForm()) == DialogResult.OK && modal.SavedProject is not null)
        {
            RefreshProjects();
            SelectProjectByIdForTest(modal.SavedProject.Id);
        }
    }

    private bool ExecuteStatusTransition(ProjectStatus status)
    {
        if (_selectedProject is null)
        {
            return false;
        }

        _bannerLabel.Visible = false;
        var res = _projectService.UpdateProjectStatus(_selectedProject.Id, status);
        if (!res.IsSuccess || res.Data is null)
        {
            ShowBanner(res.Error?.Message ?? "Unable to change project status.");
            return false;
        }

        var id = res.Data.Id;
        RefreshProjects();
        SelectProjectByIdForTest(id);
        return true;
    }

    private bool ExecuteLogRevision()
    {
        if (_selectedProject is null)
        {
            return false;
        }

        _bannerLabel.Visible = false;
        var res = _projectService.LogRevision(_selectedProject.Id);
        if (!res.IsSuccess || res.Data is null)
        {
            ShowBanner(res.Error?.Message ?? "Unable to log project revision.");
            return false;
        }

        var id = res.Data.Id;
        RefreshProjects();
        SelectProjectByIdForTest(id);
        return true;
    }

    private bool ExecuteAddDeliverable()
    {
        if (_selectedProject is null)
        {
            return false;
        }

        var projectId = _selectedProject.Id;
        _bannerLabel.Visible = false;
        _addDeliverableField.ClearError();
        var res = _projectService.AddDeliverable(projectId, _addDeliverableField.Value);
        if (!res.IsSuccess)
        {
            var titleErr = res.Error?.FieldErrors?.FirstOrDefault(e => e.Field == "title")?.Message;
            if (!string.IsNullOrWhiteSpace(titleErr))
            {
                _addDeliverableField.SetError(titleErr);
            }
            ShowBanner(res.Error?.Message ?? "Unable to add deliverable.");
            return false;
        }

        _addDeliverableField.Value = string.Empty;
        _deliverablesCache.Remove(projectId);
        RefreshProjects();
        return true;
    }

    private bool ExecuteToggleDeliverable(int deliverableId, bool isCompleted)
    {
        if (_selectedProject is null)
        {
            return false;
        }

        var projectId = _selectedProject.Id;
        _bannerLabel.Visible = false;
        var res = _projectService.ToggleDeliverable(deliverableId, isCompleted);
        if (!res.IsSuccess)
        {
            ShowBanner(res.Error?.Message ?? "Unable to update deliverable.");
            return false;
        }

        _deliverablesCache.Remove(projectId);
        RefreshProjects();
        return true;
    }

    private bool ExecuteDeleteDeliverable(int deliverableId)
    {
        if (_selectedProject is null)
        {
            return false;
        }

        var projectId = _selectedProject.Id;
        _bannerLabel.Visible = false;
        var res = _projectService.DeleteDeliverable(deliverableId);
        if (!res.IsSuccess)
        {
            ShowBanner(res.Error?.Message ?? "Unable to delete deliverable.");
            return false;
        }

        _deliverablesCache.Remove(projectId);
        RefreshProjects();
        return true;
    }

    private void ShowBanner(string message)
    {
        _bannerLabel.Text = $"! {message.ToUpperInvariant()}";
        _bannerLabel.Visible = true;
    }

    private static string FormatStatusBadgeText(ProjectStatus status) => status switch
    {
        ProjectStatus.Lead => "LEAD",
        ProjectStatus.InProgress => "IN PROGRESS",
        ProjectStatus.ForReview => "FOR REVIEW",
        ProjectStatus.Completed => "✓ COMPLETED",
        ProjectStatus.Archived => "ARCHIVED",
        _ => status.ToString().ToUpperInvariant()
    };

    private static string FormatStatusActionLabel(ProjectStatus status) => status switch
    {
        ProjectStatus.Lead => "lead",
        ProjectStatus.InProgress => "in progress",
        ProjectStatus.ForReview => "for review",
        ProjectStatus.Completed => "completed",
        ProjectStatus.Archived => "archive",
        _ => status.ToString().ToLowerInvariant()
    };

    private void OnDomainEventReceived(DomainEventEnvelope envelope)
    {
        if (IsDisposed)
        {
            return;
        }

        if (envelope.EventType is not (
            DomainEventTypes.StudioProfileUpdated or
            DomainEventTypes.SystemDatabaseInitialized or
            DomainEventTypes.ClientRecordCreated or
            DomainEventTypes.ClientRecordUpdated or
            DomainEventTypes.ClientRecordArchived or
            DomainEventTypes.ClientRecordUnarchived or
            DomainEventTypes.ProjectRecordCreated or
            DomainEventTypes.ProjectRecordUpdated or
            DomainEventTypes.ProjectStatusChanged or
            DomainEventTypes.ProjectRevisionLogged or
            DomainEventTypes.ProjectDeliverableCreated or
            DomainEventTypes.ProjectDeliverableToggled or
            DomainEventTypes.ProjectDeliverableDeleted))
        {
            return;
        }

        if (IsHandleCreated && InvokeRequired)
        {
            try
            {
                BeginInvoke(RefreshProjects);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            return;
        }

        RefreshProjects();
    }

    private sealed class FilterPillButton : Button
    {
        private readonly string _label;
        private readonly Action _onClick;
        private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
        private TypographyRegistry? _typography;
        private bool _selected;
        private bool _hovered;

        public FilterPillButton(string label, Action onClick)
        {
            _label = label;
            _onClick = onClick;
            Text = label;
            AccessibleName = $"{label} filter";
            AccessibleDescription = $"Filter projects by {label}";
            AutoSize = false;
            Height = 26;
            Width = Math.Max(54, (label.Length * 7) + 22);
            Margin = new Padding(0, 0, 6, 4);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = false;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            if (_typography is not null)
            {
                Font = _selected ? _typography.MicroLabelBold : _typography.MicroLabel;
            }
            Invalidate();
        }

        public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
        {
            _palette = palette;
            _typography = typography;
            Font = _selected ? typography.MicroLabelBold : typography.MicroLabel;
            UpdatePillDimensions(typography);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        private void UpdatePillDimensions(TypographyRegistry typography)
        {
            var measured = TextRenderer.MeasureText(
                _label.ToUpperInvariant(),
                typography.MicroLabelBold,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            Width = Math.Max(54, measured.Width + 24);
            Height = Math.Max(26, measured.Height + 12);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            _onClick();
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            var g = pevent.Graphics;
            g.Clear(Parent?.BackColor ?? _palette.Background);

            var fill = _selected ? _palette.Gray100 : (_hovered ? _palette.Gray50 : _palette.Background);
            var border = _selected || Focused ? _palette.Ink : _palette.ControlBorder;
            var fg = _selected || _hovered ? _palette.Ink : _palette.TextMuted;
            RoundedDrawing.FillAndDrawRounded(g, ClientRectangle, Math.Max(4, Height / 2), fill, border, 1f);

            TextRenderer.DrawText(
                g,
                _label,
                Font,
                ClientRectangle,
                fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
