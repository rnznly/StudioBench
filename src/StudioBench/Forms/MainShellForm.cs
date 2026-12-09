using System.Drawing;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Forms.Modals;
using StudioBench.Forms.Views;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.UI;

namespace StudioBench.Forms;

/// <summary>
/// StudioBench host window implementing <c>CodeAnastasyaMinimal.md</c> responsive sidebar,
/// dual-theme / High Contrast live sync, <c>Ctrl+1..5</c> navigation, and dirty-form protection.
/// </summary>
public sealed class MainShellForm : Form
{
    public const int ExpandedSidebarWidth = 224;
    public const int CompactSidebarWidth = 60;
    public const int CompactBreakpointWidth = 1024;

    private readonly IStudioService _studioService;
    private readonly IClientService _clientService;
    private readonly IProjectService _projectService;
    private readonly IInvoiceService _invoiceService;
    private readonly IPdfExportService _pdfExportService;
    private readonly IReportExportService? _reportExportService;
    private readonly IAppDiagnosticsService? _appDiagnosticsService;
    private readonly IDatabaseHealthService? _databaseHealthService;
    private readonly IMigrationService? _migrationService;
    private readonly IDemoSeedService? _demoSeedService;
    private readonly IReleaseManifestService? _releaseManifestService;
    private readonly WorkspaceSession? _workspaceSession;
    private readonly IDashboardService _dashboardService;
    private readonly IAppBootstrapService _bootstrapService;
    private readonly IDateProvider _dateProvider;
    private readonly IEventBus _eventBus;
    private readonly IAppLogger _logger;
    private readonly ThemeManager _themeManager;
    private readonly bool _ownsThemeManager;
    private readonly Func<DialogResult>? _dirtyPromptOverride;
    private readonly Func<DomainEventEnvelope, DialogResult>? _migrationFailedPromptOverride;

    private readonly Panel _sidebarPanel = new();
    private readonly Panel _identityHeader = new();
    private readonly Panel _studioLogoBox = new();
    private readonly Label _studioNameLabel = new();
    private readonly Label _workspaceTagLabel = new();
    private readonly MonochromeButton _sidebarToggleBtn = new() { Kind = MonochromeButtonKind.InlineLink, Text = "⇆" };
    private readonly Panel _navScrollPanel = new();

    private readonly Label _groupWorkspaceLabel = new();
    private readonly Panel _navDividerRule = new();
    private readonly Label _groupStudioLabel = new();

    private readonly NavItemButton _navDashboard;
    private readonly NavItemButton _navClients;
    private readonly NavItemButton _navProjects;
    private readonly NavItemButton _navInvoices;
    private readonly NavItemButton _navSettings;

    private readonly Panel _sidebarFooter = new();
    private readonly MonochromeButton _themeCycleBtn = new() { Kind = MonochromeButtonKind.Secondary };
    private readonly Label _offlineStatusLabel = new();

    private readonly Panel _workspaceHost = new();
    private readonly Panel _demoBannerPanel = new();
    private readonly Label _demoBannerLabel = new();
    private readonly MonochromeButton _exitDemoBannerBtn = new() { Kind = MonochromeButtonKind.Secondary, Text = "exit demo mode →" };
    private readonly Panel _contentHost = new();
    private readonly ToolTip _toolTip = new();

    private readonly DashboardView _dashboardView;
    private readonly ClientsView _clientsView;
    private readonly ProjectsView _projectsView;
    private readonly InvoicesView _invoicesView;
    private readonly SettingsView _settingsView;

    private readonly Dictionary<string, (UserControl View, NavItemButton Nav)> _routes;
    private readonly IDisposable _profileSubscription;

    private string _activeViewKey = "dashboard";
    private bool? _manualCompactOverride;
    private bool _isCompact;
    private bool _isDemoBannerVisible;
    private Image? _studioLogoImage;
    private string _studioDisplayName = "my creative studio";
    private DomainEventEnvelope? _lastMigrationFailedEvent;

    public MainShellForm()
        : this(
            new FallbackStudioService(),
            new FallbackClientService(),
            new FallbackDashboardService(),
            new AppBootstrapService(),
            new InMemoryEventBus(new FallbackLogger()),
            new FallbackLogger(),
            themeManager: null,
            assetsDirectory: null,
            dirtyPromptOverride: null,
            projectService: null)
    {
    }

    public MainShellForm(
        IStudioService studioService,
        IClientService clientService,
        IDashboardService dashboardService,
        IAppBootstrapService bootstrapService,
        IEventBus eventBus,
        IAppLogger logger,
        ThemeManager? themeManager = null,
        string? assetsDirectory = null,
        Func<DialogResult>? dirtyPromptOverride = null,
        IProjectService? projectService = null,
        IInvoiceService? invoiceService = null,
        IPdfExportService? pdfExportService = null,
        IDateProvider? dateProvider = null,
        IReportExportService? reportExportService = null,
        IAppDiagnosticsService? appDiagnosticsService = null,
        IDatabaseHealthService? databaseHealthService = null,
        IMigrationService? migrationService = null,
        IDemoSeedService? demoSeedService = null,
        IReleaseManifestService? releaseManifestService = null,
        WorkspaceSession? workspaceSession = null,
        Func<DomainEventEnvelope, DialogResult>? migrationFailedPromptOverride = null)
    {
        ArgumentNullException.ThrowIfNull(studioService);
        ArgumentNullException.ThrowIfNull(clientService);
        ArgumentNullException.ThrowIfNull(dashboardService);
        ArgumentNullException.ThrowIfNull(bootstrapService);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(logger);

        _studioService = studioService;
        _clientService = clientService;
        _projectService = projectService ?? new FallbackProjectService();
        _invoiceService = invoiceService ?? new FallbackInvoiceService();
        _pdfExportService = pdfExportService ?? new FallbackPdfExportService();
        _reportExportService = reportExportService;
        _appDiagnosticsService = appDiagnosticsService;
        _databaseHealthService = databaseHealthService;
        _migrationService = migrationService;
        _demoSeedService = demoSeedService;
        _releaseManifestService = releaseManifestService;
        _workspaceSession = workspaceSession;
        _dashboardService = dashboardService;
        _bootstrapService = bootstrapService;
        _dateProvider = dateProvider ?? new SystemDateProvider();
        _eventBus = eventBus;
        _logger = logger;
        _ownsThemeManager = themeManager is null;
        _themeManager = themeManager ?? new ThemeManager(logger: logger, hookSystemEvents: false);
        _dirtyPromptOverride = dirtyPromptOverride;
        _migrationFailedPromptOverride = migrationFailedPromptOverride;

        Text = "StudioBench";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 440);
        AutoScroll = true;
        DoubleBuffered = true;
        KeyPreview = true;
        ClientSize = new Size(1280, 720);

        _sidebarPanel.Dock = DockStyle.Left;
        _sidebarPanel.Width = ExpandedSidebarWidth;
        _sidebarPanel.Paint += OnSidebarPaint;

        _identityHeader.Dock = DockStyle.Top;
        _identityHeader.Height = 84;
        _identityHeader.Padding = new Padding(16, 16, 12, 12);

        _studioLogoBox.Size = new Size(36, 36);
        _studioLogoBox.Location = new Point(16, 18);
        _studioLogoBox.Paint += OnStudioLogoPaint;

        _studioNameLabel.Location = new Point(60, 18);
        _studioNameLabel.Size = new Size(126, 20);
        _studioNameLabel.AutoEllipsis = true;
        _studioNameLabel.Text = _studioDisplayName;

        _workspaceTagLabel.Location = new Point(60, 40);
        _workspaceTagLabel.Size = new Size(126, 16);
        _workspaceTagLabel.Text = "STUDIO WORKSPACE";

        _sidebarToggleBtn.Size = new Size(26, 26);
        _sidebarToggleBtn.Location = new Point(190, 22);
        _sidebarToggleBtn.AccessibleName = "Toggle compact sidebar";
        _sidebarToggleBtn.Click += (_, _) =>
        {
            _manualCompactOverride = !_isCompact;
            UpdateResponsiveSidebarLayout();
        };
        _toolTip.SetToolTip(_sidebarToggleBtn, "Expand or collapse sidebar");

        _identityHeader.Controls.Add(_studioLogoBox);
        _identityHeader.Controls.Add(_studioNameLabel);
        _identityHeader.Controls.Add(_workspaceTagLabel);
        _identityHeader.Controls.Add(_sidebarToggleBtn);

        _groupWorkspaceLabel.Dock = DockStyle.Top;
        _groupWorkspaceLabel.Height = 26;
        _groupWorkspaceLabel.Padding = new Padding(18, 8, 8, 0);
        _groupWorkspaceLabel.Text = "01 — WORKSPACE";

        _navDashboard = CreateNavItem("dashboard", "DS", "Dashboard (Ctrl+1)", () => TryNavigateTo("dashboard"));
        _navClients = CreateNavItem("clients", "CL", "Clients (Ctrl+2)", () => TryNavigateTo("clients"));
        _navProjects = CreateNavItem("projects", "PR", "Projects (Ctrl+3)", () => TryNavigateTo("projects"));
        _navInvoices = CreateNavItem("invoices", "IN", "Invoices (Ctrl+4)", () => TryNavigateTo("invoices"));

        _navDividerRule.Dock = DockStyle.Top;
        _navDividerRule.Height = 13;
        _navDividerRule.Padding = new Padding(16, 6, 16, 6);
        _navDividerRule.Paint += OnDividerRulePaint;

        _groupStudioLabel.Dock = DockStyle.Top;
        _groupStudioLabel.Height = 26;
        _groupStudioLabel.Padding = new Padding(18, 6, 8, 0);
        _groupStudioLabel.Text = "02 — STUDIO";

        _navSettings = CreateNavItem("settings", "ST", "Studio Settings (Ctrl+5)", () => TryNavigateTo("settings"));

        _sidebarFooter.Dock = DockStyle.Bottom;
        _sidebarFooter.Height = 82;
        _sidebarFooter.Padding = new Padding(16, 8, 16, 12);

        _themeCycleBtn.Location = new Point(16, 8);
        _themeCycleBtn.Size = new Size(192, 32);
        _themeCycleBtn.Click += (_, _) => _themeManager.CycleMode();
        _toolTip.SetToolTip(_themeCycleBtn, "Cycle theme mode (System / Light / Dark)");

        _offlineStatusLabel.Location = new Point(16, 48);
        _offlineStatusLabel.Size = new Size(192, 18);
        _offlineStatusLabel.Text = "● OFFLINE LOCAL DB";

        _sidebarFooter.Controls.Add(_themeCycleBtn);
        _sidebarFooter.Controls.Add(_offlineStatusLabel);

        _navScrollPanel.Dock = DockStyle.Fill;
        _navScrollPanel.AutoScroll = true;

        // Add Dock = Top items inside _navScrollPanel in reverse visual order.
        _navScrollPanel.Controls.Add(_navSettings);
        _navScrollPanel.Controls.Add(_groupStudioLabel);
        _navScrollPanel.Controls.Add(_navDividerRule);
        _navScrollPanel.Controls.Add(_navInvoices);
        _navScrollPanel.Controls.Add(_navProjects);
        _navScrollPanel.Controls.Add(_navClients);
        _navScrollPanel.Controls.Add(_navDashboard);
        _navScrollPanel.Controls.Add(_groupWorkspaceLabel);

        // Add Dock = Fill first (index 0) so Top/Bottom dock cleanly without overlapping at 440px height.
        _sidebarPanel.Controls.Add(_navScrollPanel);
        _sidebarPanel.Controls.Add(_sidebarFooter);
        _sidebarPanel.Controls.Add(_identityHeader);

        _workspaceHost.Dock = DockStyle.Fill;

        _demoBannerPanel.Dock = DockStyle.Top;
        _demoBannerPanel.Height = 38;
        _demoBannerPanel.Padding = new Padding(16, 4, 16, 4);
        _demoBannerPanel.Visible = false;

        _demoBannerLabel.Dock = DockStyle.Fill;
        _demoBannerLabel.TextAlign = ContentAlignment.MiddleLeft;
        _demoBannerLabel.Text = "DEMO MODE ACTIVE — USING ISOLATED demo.db (LIVE studio.db IS UNTOUCHED)";
        _demoBannerLabel.AutoEllipsis = true;

        _exitDemoBannerBtn.Dock = DockStyle.Right;
        _exitDemoBannerBtn.Size = new Size(164, 28);
        _exitDemoBannerBtn.AccessibleName = "Exit demo mode";
        _exitDemoBannerBtn.Click += (_, _) => _ = TrySetDemoMode(false);

        _demoBannerPanel.Controls.Add(_demoBannerLabel);
        _demoBannerPanel.Controls.Add(_exitDemoBannerBtn);

        _contentHost.Dock = DockStyle.Fill;
        _contentHost.AutoScroll = true;

        _dashboardView = new DashboardView(_dashboardService, _studioService, _eventBus, _invoiceService);
        _clientsView = new ClientsView(_clientService, _eventBus, _studioService);
        _projectsView = new ProjectsView(_projectService, _clientService, _studioService, _eventBus);
        _invoicesView = new InvoicesView(
            _invoiceService,
            _pdfExportService,
            _clientService,
            _projectService,
            _eventBus,
            _dateProvider,
            _studioService,
            _reportExportService);
        _settingsView = new SettingsView(
            _studioService,
            _bootstrapService,
            _eventBus,
            _themeManager,
            _logger,
            assetsDirectory,
            _appDiagnosticsService,
            _databaseHealthService,
            _migrationService,
            _demoSeedService,
            _releaseManifestService,
            _workspaceSession,
            TrySetDemoMode);

        _dashboardView.DrillDownRequested += (_, target) => TryNavigateTo(target.ViewKey, target.Preset);
        _dashboardView.QuickAddClientRequested += (_, _) =>
        {
            if (TryNavigateTo("clients"))
            {
                _clientsView.OpenNewClientModal();
            }
        };
        _dashboardView.QuickAddProjectRequested += (_, _) =>
        {
            if (TryNavigateTo("projects"))
            {
                _projectsView.OpenNewProjectModal();
            }
        };
        _dashboardView.QuickAddInvoiceRequested += (_, _) =>
        {
            if (TryNavigateTo("invoices"))
            {
                _invoicesView.OpenNewInvoiceModal();
            }
        };

        _routes = new Dictionary<string, (UserControl, NavItemButton)>(StringComparer.OrdinalIgnoreCase)
        {
            ["dashboard"] = (_dashboardView, _navDashboard),
            ["clients"] = (_clientsView, _navClients),
            ["projects"] = (_projectsView, _navProjects),
            ["invoices"] = (_invoicesView, _navInvoices),
            ["settings"] = (_settingsView, _navSettings)
        };

        foreach (var entry in _routes.Values)
        {
            entry.View.Visible = false;
            _contentHost.Controls.Add(entry.View);
        }

        _workspaceHost.Controls.Add(_contentHost);
        _workspaceHost.Controls.Add(_demoBannerPanel);

        Controls.Add(_workspaceHost);
        Controls.Add(_sidebarPanel);

        _themeManager.ThemeChanged += OnThemeChanged;
        _profileSubscription = _eventBus.SubscribeAll(OnWorkspaceEventReceived);
        if (_workspaceSession is not null)
        {
            _workspaceSession.ModeChanged += OnWorkspaceModeChanged;
        }

        RefreshStudioIdentity();
        UpdateDemoModeBanner();
        ApplyCurrentTheme();
        ActivateRoute("dashboard", preset: null);
        UpdateResponsiveSidebarLayout();
        ClampBoundsToWorkingArea();
    }

    public string ActiveViewKey => _activeViewKey;

    public bool IsSidebarCompact => _isCompact;

    public int SidebarWidth => _sidebarPanel.Width;

    public ThemeMode CurrentThemeMode => _themeManager.CurrentMode;

    internal SettingsView SettingsViewInstance => _settingsView;

    internal ClientsView ClientsViewInstance => _clientsView;

    internal DashboardView DashboardViewInstance => _dashboardView;

    internal ProjectsView ProjectsViewInstance => _projectsView;

    internal InvoicesView InvoicesViewInstance => _invoicesView;

    internal string StudioHeaderTitle => _studioDisplayName;

    internal bool HasLoadedStudioLogoForTest => _studioLogoImage is not null;

    internal string ThemeCycleButtonTextForTest => _themeCycleBtn.Text;

    internal bool IsDemoModeActive => _workspaceSession?.IsDemoMode == true;

    internal bool IsDemoBannerVisibleForTest =>
        _isDemoBannerVisible && ReferenceEquals(_demoBannerPanel.Parent, _workspaceHost) && _demoBannerPanel.Dock == DockStyle.Top;

    internal string OfflineStatusTextForTest => _offlineStatusLabel.Text;

    internal DomainEventEnvelope? LastMigrationFailedEventForTest => _lastMigrationFailedEvent;

    internal string DemoBannerTextForTest => _demoBannerLabel.Text;

    internal bool TrySetDemoModeForTest(bool enabled) => TrySetDemoMode(enabled);

    internal IReadOnlyList<Control> NavControlsForTest =>
        [_navDashboard, _navClients, _navProjects, _navInvoices, _navSettings];

    internal bool DoesFooterOverlapLastNavForTest()
    {
        if (!_navSettings.IsHandleCreated || !_sidebarFooter.IsHandleCreated)
        {
            CreateControl();
        }
        var navBottom = _navSettings.RectangleToScreen(_navSettings.ClientRectangle).Bottom;
        var footerTop = _sidebarFooter.RectangleToScreen(_sidebarFooter.ClientRectangle).Top;
        return navBottom > footerTop && !_navScrollPanel.AutoScroll;
    }

    internal bool IsNavInsideScrollableHostForTest() =>
        ReferenceEquals(_navSettings.Parent, _navScrollPanel) && _navScrollPanel.AutoScroll;

    public bool TryNavigateTo(string viewKey, string? preset = null)
    {
        if (!_routes.ContainsKey(viewKey))
        {
            return false;
        }

        if (string.Equals(viewKey, _activeViewKey, StringComparison.OrdinalIgnoreCase))
        {
            ApplyRoutePreset(viewKey, preset);
            return true;
        }

        if (!ResolveDirtyChangesOnSwitch())
        {
            return false;
        }

        ActivateRoute(viewKey, preset);
        return true;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        ClampBoundsToWorkingArea();
        UpdateResponsiveSidebarLayout();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateResponsiveSidebarLayout();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.D1:
            case Keys.Control | Keys.NumPad1:
                _ = TryNavigateTo("dashboard");
                return true;
            case Keys.Control | Keys.D2:
            case Keys.Control | Keys.NumPad2:
                _ = TryNavigateTo("clients");
                return true;
            case Keys.Control | Keys.D3:
            case Keys.Control | Keys.NumPad3:
                _ = TryNavigateTo("projects");
                return true;
            case Keys.Control | Keys.D4:
            case Keys.Control | Keys.NumPad4:
                _ = TryNavigateTo("invoices");
                return true;
            case Keys.Control | Keys.D5:
            case Keys.Control | Keys.NumPad5:
                _ = TryNavigateTo("settings");
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_routes.TryGetValue(_activeViewKey, out var current) && current.View is IThemeableView themeable && themeable.HasUnsavedChanges)
        {
            var choice = _dirtyPromptOverride is not null
                ? _dirtyPromptOverride()
                : DirtyChangesPrompt.ShowPrompt(this, _themeManager.CurrentPalette, _themeManager.Typography);

            if (choice == DialogResult.Cancel)
            {
                e.Cancel = true;
                return;
            }

            if (choice == DialogResult.Yes && !themeable.TrySaveChanges())
            {
                e.Cancel = true;
                return;
            }

            if (choice == DialogResult.No)
            {
                themeable.DiscardChanges();
            }
        }

        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _profileSubscription.Dispose();
            if (_workspaceSession is not null)
            {
                _workspaceSession.ModeChanged -= OnWorkspaceModeChanged;
            }
            _themeManager.ThemeChanged -= OnThemeChanged;
            if (_ownsThemeManager)
            {
                _themeManager.Dispose();
            }
            _toolTip.Dispose();
            _studioLogoImage?.Dispose();
            _studioLogoImage = null;
        }
        base.Dispose(disposing);
    }

    private NavItemButton CreateNavItem(string routeKey, string shortCode, string tooltipText, Func<bool> onClick)
    {
        var button = new NavItemButton(routeKey, shortCode, onClick);
        _toolTip.SetToolTip(button, tooltipText);
        return button;
    }

    private void ActivateRoute(string viewKey, string? preset)
    {
        _contentHost.SuspendLayout();
        foreach (var (key, entry) in _routes)
        {
            var isTarget = string.Equals(key, viewKey, StringComparison.OrdinalIgnoreCase);
            entry.View.Visible = isTarget;
            entry.Nav.SetActive(isTarget);
            if (isTarget)
            {
                entry.View.BringToFront();
            }
        }
        _contentHost.ResumeLayout();

        _activeViewKey = viewKey;
        ApplyRoutePreset(viewKey, preset);
    }

    private void ApplyRoutePreset(string viewKey, string? preset)
    {
        if (string.Equals(viewKey, "projects", StringComparison.OrdinalIgnoreCase))
        {
            _projectsView.RefreshProjects();
            _projectsView.SetPresetFilter(preset);
        }
        else if (string.Equals(viewKey, "invoices", StringComparison.OrdinalIgnoreCase))
        {
            _invoicesView.RefreshInvoices();
            _invoicesView.SetPresetFilter(preset);
        }
        else if (string.Equals(viewKey, "dashboard", StringComparison.OrdinalIgnoreCase))
        {
            _dashboardView.RefreshData();
        }
        else if (string.Equals(viewKey, "clients", StringComparison.OrdinalIgnoreCase))
        {
            _clientsView.RefreshClients();
        }
        else if (string.Equals(viewKey, "settings", StringComparison.OrdinalIgnoreCase) && !_settingsView.HasUnsavedChanges)
        {
            _settingsView.LoadFromBackend();
        }
    }

    private void UpdateResponsiveSidebarLayout()
    {
        if (_routes is null)
        {
            return;
        }

        var shouldCompact = ClientSize.Width < CompactBreakpointWidth || (_manualCompactOverride == true);
        if (ClientSize.Width >= CompactBreakpointWidth && _manualCompactOverride != true)
        {
            shouldCompact = false;
        }

        _isCompact = shouldCompact;
        _sidebarPanel.Width = _isCompact ? CompactSidebarWidth : ExpandedSidebarWidth;

        _studioNameLabel.Visible = !_isCompact;
        _workspaceTagLabel.Visible = !_isCompact;
        _groupWorkspaceLabel.Visible = !_isCompact;
        _groupStudioLabel.Visible = !_isCompact;
        _offlineStatusLabel.Visible = !_isCompact;

        _studioLogoBox.Location = _isCompact ? new Point(12, 16) : new Point(16, 18);
        _sidebarToggleBtn.Location = _isCompact ? new Point(17, 56) : new Point(190, 22);
        _themeCycleBtn.Location = _isCompact ? new Point(8, 12) : new Point(16, 8);
        _themeCycleBtn.Size = _isCompact ? new Size(44, 30) : new Size(192, 32);
        _themeCycleBtn.Text = _isCompact ? _themeManager.CompactPaletteButtonLabel : _themeManager.PaletteButtonLabel;

        foreach (var entry in _routes.Values)
        {
            entry.Nav.SetCompact(_isCompact);
        }

        var viewPad = _isCompact ? new Padding(16, 12, 16, 20) : new Padding(24, 16, 24, 24);
        foreach (var entry in _routes.Values)
        {
            entry.View.Padding = viewPad;
        }
    }

    private void ApplyCurrentTheme()
    {
        var palette = _themeManager.CurrentPalette;
        var typography = _themeManager.Typography;

        BackColor = palette.Background;
        ForeColor = palette.Ink;
        _sidebarPanel.BackColor = palette.Background;
        _identityHeader.BackColor = palette.Background;
        _navScrollPanel.BackColor = palette.Background;
        _workspaceHost.BackColor = palette.Background;
        _demoBannerPanel.BackColor = palette.Ink;
        _demoBannerLabel.Font = typography.MicroLabel;
        _demoBannerLabel.ForeColor = palette.Background;
        _demoBannerLabel.BackColor = palette.Ink;
        _exitDemoBannerBtn.ApplyTheme(palette, typography);
        _contentHost.BackColor = palette.Background;
        _sidebarFooter.BackColor = palette.Background;

        _studioNameLabel.Font = typography.BodySemiBold;
        _studioNameLabel.ForeColor = palette.Ink;
        _workspaceTagLabel.Font = typography.MicroLabel;
        _workspaceTagLabel.ForeColor = palette.TextMuted;
        _sidebarToggleBtn.ApplyTheme(palette, typography);

        _groupWorkspaceLabel.Font = typography.MicroLabel;
        _groupWorkspaceLabel.ForeColor = palette.TextMuted;
        _groupStudioLabel.Font = typography.MicroLabel;
        _groupStudioLabel.ForeColor = palette.TextMuted;

        _themeCycleBtn.ApplyTheme(palette, typography);
        _themeCycleBtn.Text = _isCompact ? _themeManager.CompactPaletteButtonLabel : _themeManager.PaletteButtonLabel;
        _offlineStatusLabel.Font = typography.MicroLabel;
        _offlineStatusLabel.ForeColor = palette.TextMuted;

        foreach (var entry in _routes.Values)
        {
            entry.Nav.ApplyTheme(palette, typography);
            if (entry.View is IThemeableView view)
            {
                view.ApplyTheme(palette, typography);
            }
        }

        _dashboardView.SetReducedMotion(_themeManager.ReducedMotion);
        _projectsView.SetReducedMotion(_themeManager.ReducedMotion);
        _invoicesView.SetReducedMotion(_themeManager.ReducedMotion);
        _sidebarPanel.Invalidate();
        _studioLogoBox.Invalidate();
    }

    private void RefreshStudioIdentity()
    {
        var result = _studioService.GetProfile();
        if (!result.IsSuccess || result.Data is null)
        {
            return;
        }

        _studioDisplayName = string.IsNullOrWhiteSpace(result.Data.StudioName)
            ? "my creative studio"
            : result.Data.StudioName.Trim().ToLowerInvariant();
        _studioNameLabel.Text = _studioDisplayName;

        var previous = _studioLogoImage;
        _studioLogoImage = LogoAssetHelper.TryLoadNonLockingBitmap(result.Data.LogoPath, _logger);
        previous?.Dispose();
        _studioLogoBox.Invalidate();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        if (IsHandleCreated && InvokeRequired)
        {
            try
            {
                BeginInvoke(ApplyCurrentTheme);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            return;
        }

        ApplyCurrentTheme();
    }

    private void ReloadWorkspace(bool overwriteUnsavedSettings)
    {
        RefreshStudioIdentity();
        _dashboardView.RefreshData();
        _clientsView.RefreshClients();
        _projectsView.RefreshProjects();
        _invoicesView.RefreshInvoices();
        if (overwriteUnsavedSettings || !_settingsView.HasUnsavedChanges)
        {
            _settingsView.LoadFromBackend();
        }
        else
        {
            _settingsView.RefreshSystemStatusOnly();
        }
    }

    private void OnWorkspaceEventReceived(DomainEventEnvelope envelope)
    {
        if (IsDisposed)
        {
            return;
        }

        Action? action = envelope.EventType switch
        {
            DomainEventTypes.StudioProfileUpdated => RefreshStudioIdentity,
            DomainEventTypes.StudioDatabaseRestored => () => ReloadWorkspace(overwriteUnsavedSettings: true),
            DomainEventTypes.SystemDemoDataSeeded => () => ReloadWorkspace(overwriteUnsavedSettings: false),
            DomainEventTypes.SystemDemoDataCleared => () => ReloadWorkspace(overwriteUnsavedSettings: false),
            DomainEventTypes.SystemMigrationApplied => () => ReloadWorkspace(overwriteUnsavedSettings: false),
            DomainEventTypes.SystemMigrationFailed => () => HandleMigrationFailedEvent(envelope),
            _ => null
        };

        if (action is null)
        {
            return;
        }

        if (IsHandleCreated && InvokeRequired)
        {
            try
            {
                BeginInvoke(action);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            return;
        }

        action();
    }

    private void HandleMigrationFailedEvent(DomainEventEnvelope envelope)
    {
        _lastMigrationFailedEvent = envelope;

        var migrationName = ReadPayloadString(envelope.Payload, "failedMigrationName", "unknown migration");
        var backupPath = ReadPayloadString(envelope.Payload, "preMigrationBackupPath", "pre-migration backup unavailable");
        var errorMessage = ReadPayloadString(envelope.Payload, "errorMessage", "Migration step failed cleanly.");
        var fromVersion = ReadPayloadInt(envelope.Payload, "fromVersion");
        var rolledBack = ReadPayloadBool(envelope.Payload, "rolledBack", defaultValue: true);

        DialogResult choice;
        if (_migrationFailedPromptOverride is not null)
        {
            choice = _migrationFailedPromptOverride(envelope);
        }
        else if (Visible)
        {
            choice = MigrationFailedModal.ShowModal(
                this,
                _themeManager.CurrentPalette,
                _themeManager.Typography,
                migrationName,
                fromVersion,
                backupPath,
                rolledBack,
                errorMessage,
                canExportDiagnostics: _appDiagnosticsService is not null);
        }
        else
        {
            choice = DialogResult.Cancel;
        }

        if (choice == DialogResult.Yes && _appDiagnosticsService is not null)
        {
            if (TryNavigateTo("settings"))
            {
                _settingsView.TriggerDiagnosticsExportFromAlert();
            }
        }
    }

    private static string ReadPayloadString(IReadOnlyDictionary<string, object?> payload, string key, string fallback) =>
        payload.TryGetValue(key, out var raw) && raw?.ToString() is { Length: > 0 } value
            ? value
            : fallback;

    private static int ReadPayloadInt(IReadOnlyDictionary<string, object?> payload, string key) =>
        payload.TryGetValue(key, out var raw) && raw is not null
            ? Convert.ToInt32(raw, System.Globalization.CultureInfo.InvariantCulture)
            : 0;

    private static bool ReadPayloadBool(IReadOnlyDictionary<string, object?> payload, string key, bool defaultValue) =>
        payload.TryGetValue(key, out var raw) && raw is not null
            ? Convert.ToBoolean(raw, System.Globalization.CultureInfo.InvariantCulture)
            : defaultValue;

    private bool TrySetDemoMode(bool enabled)
    {
        if (_workspaceSession is null)
        {
            return false;
        }

        if (_workspaceSession.IsDemoMode == enabled)
        {
            UpdateDemoModeBanner();
            return true;
        }

        if (!ResolveDirtyChangesOnSwitch())
        {
            return false;
        }

        var result = enabled ? _workspaceSession.EnterDemoMode() : _workspaceSession.ExitDemoMode();
        if (!result.IsSuccess)
        {
            MessageBox.Show(
                this,
                result.Error?.Message ?? "Unable to switch workspace database mode.",
                "Workspace Mode Switch Failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return false;
        }

        return true;
    }

    private void OnWorkspaceModeChanged(object? sender, EventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        void ApplyModeChange()
        {
            UpdateDemoModeBanner();
            ReloadWorkspace(overwriteUnsavedSettings: true);
        }

        if (IsHandleCreated && InvokeRequired)
        {
            try
            {
                BeginInvoke(ApplyModeChange);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            return;
        }

        ApplyModeChange();
    }

    private void UpdateDemoModeBanner()
    {
        var inDemo = _workspaceSession?.IsDemoMode == true;
        _isDemoBannerVisible = inDemo;
        _demoBannerPanel.Visible = inDemo;
        _offlineStatusLabel.Text = inDemo ? "● DEMO MODE (demo.db)" : "● OFFLINE LOCAL DB";
    }

    private bool ResolveDirtyChangesOnSwitch()
    {
        if (!_routes.TryGetValue(_activeViewKey, out var current) ||
            current.View is not IThemeableView themeable ||
            !themeable.HasUnsavedChanges)
        {
            return true;
        }

        var choice = _dirtyPromptOverride is not null
            ? _dirtyPromptOverride()
            : DirtyChangesPrompt.ShowPrompt(this, _themeManager.CurrentPalette, _themeManager.Typography);

        if (choice == DialogResult.Cancel)
        {
            return false;
        }

        if (choice == DialogResult.Yes)
        {
            return themeable.TrySaveChanges();
        }

        if (choice == DialogResult.No)
        {
            themeable.DiscardChanges();
        }

        return true;
    }

    private void OnSidebarPaint(object? sender, PaintEventArgs e)
    {
        using var pen = new Pen(_themeManager.CurrentPalette.Gray200, 1f);
        e.Graphics.DrawLine(pen, _sidebarPanel.Width - 1, 0, _sidebarPanel.Width - 1, _sidebarPanel.Height);
    }

    private void OnDividerRulePaint(object? sender, PaintEventArgs e)
    {
        using var pen = new Pen(_themeManager.CurrentPalette.Gray200, 1f);
        e.Graphics.DrawLine(pen, 16, 6, _navDividerRule.Width - 16, 6);
    }

    private void OnStudioLogoPaint(object? sender, PaintEventArgs e)
    {
        LogoAssetHelper.PaintLogoOrMonogram(
            e.Graphics,
            _studioLogoBox.ClientRectangle,
            _studioLogoImage,
            _studioDisplayName,
            _themeManager.CurrentPalette,
            _themeManager.Typography);
    }

    private void ClampBoundsToWorkingArea()
    {
        var workingArea = Screen.FromControl(this).WorkingArea;
        if (workingArea.Width <= 0 || workingArea.Height <= 0)
        {
            return;
        }

        var minWidth = Math.Min(MinimumSize.Width, workingArea.Width);
        var minHeight = Math.Min(MinimumSize.Height, workingArea.Height);
        if (minWidth != MinimumSize.Width || minHeight != MinimumSize.Height)
        {
            MinimumSize = new Size(minWidth, minHeight);
        }

        var clampedWidth = Math.Clamp(Width, minWidth, workingArea.Width);
        var clampedHeight = Math.Clamp(Height, minHeight, workingArea.Height);
        var maxX = workingArea.Right - clampedWidth;
        var maxY = workingArea.Bottom - clampedHeight;
        var clampedX = Math.Clamp(Left, workingArea.Left, Math.Max(workingArea.Left, maxX));
        var clampedY = Math.Clamp(Top, workingArea.Top, Math.Max(workingArea.Top, maxY));

        Bounds = new Rectangle(clampedX, clampedY, clampedWidth, clampedHeight);
    }

    private sealed class NavItemButton : Control
    {
        private readonly string _expandedLabel;
        private readonly string _compactCode;
        private readonly Func<bool> _onClick;
        private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
        private bool _active;
        private bool _compact;
        private bool _hovered;

        public NavItemButton(string expandedLabel, string compactCode, Func<bool> onClick)
        {
            _expandedLabel = expandedLabel;
            _compactCode = compactCode;
            _onClick = onClick;
            Dock = DockStyle.Top;
            Height = 32;
            TabStop = true;
            AccessibleName = expandedLabel;
            AccessibleRole = AccessibleRole.PushButton;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        }

        public void SetActive(bool active)
        {
            _active = active;
            Invalidate();
        }

        public void SetCompact(bool compact)
        {
            _compact = compact;
            Invalidate();
        }

        public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
        {
            _palette = palette;
            Font = typography.BodyUI;
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                e.Handled = true;
                _ = _onClick();
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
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
            Focus();
            _ = _onClick();
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_palette.Background);

            var color = _active || _hovered || Focused ? _palette.Ink : _palette.Gray500;
            var text = _compact
                ? (_active ? $"→{_compactCode}" : _compactCode)
                : (_active ? $"→ {_expandedLabel}" : $"  {_expandedLabel}");

            var flags = _compact
                ? TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix
                : TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

            var bounds = _compact ? ClientRectangle : new Rectangle(16, 0, Math.Max(1, Width - 20), Height);
            TextRenderer.DrawText(g, text, Font, bounds, color, flags);

            if (Focused)
            {
                using var focusPen = new Pen(_palette.ControlBorder, 1f);
                g.DrawRectangle(focusPen, 4, 2, Math.Max(1, Width - 9), Math.Max(1, Height - 5));
            }
        }
    }

    private sealed class FallbackLogger : IAppLogger
    {
        public string LogFilePath => string.Empty;
        public void LogInfo(string message) { }
        public void LogWarning(string message) { }
        public void LogError(string message, Exception? exception = null) { }
    }

    private sealed class FallbackStudioService : IStudioService
    {
        public ServiceResult<StudioProfile> GetProfile() => ServiceResult<StudioProfile>.Ok(new StudioProfile { StudioName = "My Creative Studio" });
        public ServiceResult<StudioProfile> UpdateProfile(UpdateStudioProfileRequest request) => ServiceResult<StudioProfile>.Ok(new StudioProfile());
        public ServiceResult<ExportResult> ExportBackup(string destinationPath) => ServiceResult<ExportResult>.Ok(new ExportResult());
        public ServiceResult<SystemHealth> RestoreDatabaseBackup(string sourceBackupPath) => ServiceResult<SystemHealth>.Ok(new SystemHealth());
    }

    private sealed class FallbackClientService : IClientService
    {
        public ServiceResult<IReadOnlyList<Client>> ListClients(string? search = null, bool includeArchived = false) =>
            ServiceResult<IReadOnlyList<Client>>.Ok(Array.Empty<Client>());
        public ServiceResult<Client> CreateClient(CreateClientRequest request) => ServiceResult<Client>.Ok(new Client());
        public ServiceResult<Client> GetClientById(int clientId) => ServiceResult<Client>.Fail(ErrorCodes.NotFound, "Not found.");
        public ServiceResult<Client> UpdateClient(int clientId, CreateClientRequest request) => ServiceResult<Client>.Ok(new Client());
        public ServiceResult<ClientFinancialSummary> GetClientSummary(int clientId) => ServiceResult<ClientFinancialSummary>.Fail(ErrorCodes.NotFound, "Not found.");
        public ServiceResult<Client> ArchiveClient(int clientId) => ServiceResult<Client>.Ok(new Client());
        public ServiceResult<Client> UnarchiveClient(int clientId) => ServiceResult<Client>.Ok(new Client());
    }

    private sealed class FallbackDashboardService : IDashboardService
    {
        public ServiceResult<DashboardSummary> GetSummary() => ServiceResult<DashboardSummary>.Ok(new DashboardSummary());
    }

    private sealed class FallbackProjectService : IProjectService
    {
        public ServiceResult<IReadOnlyList<Project>> ListProjects(ProjectStatus? status = null, int? clientId = null) =>
            ServiceResult<IReadOnlyList<Project>>.Ok(Array.Empty<Project>());
        public ServiceResult<Project> CreateProject(CreateProjectRequest request) => ServiceResult<Project>.Ok(new Project());
        public ServiceResult<Project> GetProjectById(int projectId) => ServiceResult<Project>.Fail(ErrorCodes.NotFound, "Not found.");
        public ServiceResult<Project> UpdateProject(int projectId, CreateProjectRequest request) => ServiceResult<Project>.Ok(new Project());
        public ServiceResult<Project> UpdateProjectStatus(int projectId, ProjectStatus status) => ServiceResult<Project>.Ok(new Project());
        public ServiceResult<Project> LogRevision(int projectId) => ServiceResult<Project>.Ok(new Project());
        public ServiceResult<IReadOnlyList<Deliverable>> ListDeliverables(int projectId) =>
            ServiceResult<IReadOnlyList<Deliverable>>.Ok(Array.Empty<Deliverable>());
        public ServiceResult<Deliverable> AddDeliverable(int projectId, string title) => ServiceResult<Deliverable>.Ok(new Deliverable());
        public ServiceResult<Deliverable> ToggleDeliverable(int deliverableId, bool isCompleted) => ServiceResult<Deliverable>.Ok(new Deliverable());
        public ServiceResult DeleteDeliverable(int deliverableId) => ServiceResult.Ok();
    }

    private sealed class FallbackInvoiceService : IInvoiceService
    {
        public ServiceResult<IReadOnlyList<Invoice>> ListInvoices(InvoiceStatus? status = null, int? clientId = null) =>
            ServiceResult<IReadOnlyList<Invoice>>.Ok(Array.Empty<Invoice>());
        public ServiceResult<Invoice> CreateInvoice(CreateInvoiceRequest request) => ServiceResult<Invoice>.Ok(new Invoice());
        public ServiceResult<Invoice> GetInvoiceById(int invoiceId) => ServiceResult<Invoice>.Fail(ErrorCodes.NotFound, "Not found.");
        public ServiceResult<Invoice> UpdateDraftInvoice(int invoiceId, CreateInvoiceRequest request) => ServiceResult<Invoice>.Ok(new Invoice());
        public ServiceResult<Invoice> IssueInvoice(int invoiceId) => ServiceResult<Invoice>.Ok(new Invoice());
        public ServiceResult<Invoice> VoidInvoice(int invoiceId, string? reason = null) => ServiceResult<Invoice>.Ok(new Invoice());
        public ServiceResult<IReadOnlyList<Payment>> ListInvoicePayments(int invoiceId) =>
            ServiceResult<IReadOnlyList<Payment>>.Ok(Array.Empty<Payment>());
        public ServiceResult<Invoice> RecordPayment(int invoiceId, RecordPaymentRequest request) => ServiceResult<Invoice>.Ok(new Invoice());
        public ServiceResult<int> RefreshOverdueStatuses() => ServiceResult<int>.Ok(0);
    }

    private sealed class FallbackPdfExportService : IPdfExportService
    {
        public ServiceResult<ExportResult> ExportInvoicePdf(int invoiceId, string outputPath) =>
            ServiceResult<ExportResult>.Ok(new ExportResult { OutputPath = outputPath });
    }
}
