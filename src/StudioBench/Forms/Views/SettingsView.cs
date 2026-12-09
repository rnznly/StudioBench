using System.Drawing;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Data;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.UI;

namespace StudioBench.Forms.Views;

/// <summary>
/// Stage 1 Studio Settings view constrained to <c>42rem</c> (<c>672px</c>) reading width
/// covering studio profile, logo asset import/clear, dual theme selector, and <c>.db</c>-only backup.
/// </summary>
public sealed class SettingsView : UserControl, IThemeableView
{
    private readonly IStudioService _studioService;
    private readonly IAppBootstrapService _bootstrapService;
    private readonly IAppDiagnosticsService? _appDiagnosticsService;
    private readonly IDatabaseHealthService? _databaseHealthService;
    private readonly IMigrationService? _migrationService;
    private readonly IDemoSeedService? _demoSeedService;
    private readonly IReleaseManifestService? _releaseManifestService;
    private readonly WorkspaceSession? _workspaceSession;
    private readonly Func<bool, bool>? _toggleDemoModeHandler;
    private Func<bool>? _confirmDemoResetOverride;
    private readonly IEventBus _eventBus;
    private readonly ThemeManager _themeManager;
    private readonly IAppLogger _logger;
    private readonly string _assetsDirectory;
    private readonly IDisposable _subscription;
    private readonly MonochromeErrorProvider _errorProvider = new();

    private readonly Panel _measureColumn = new();
    private readonly Label _titleLabel = new();

    private readonly Label _profileSectionLabel = new();
    private readonly Panel _profileRule = new();
    private readonly Panel _logoRow = new();
    private readonly Panel _logoPreviewBox = new();
    private readonly MonochromeButton _chooseLogoBtn = new() { Text = "choose logo →", Kind = MonochromeButtonKind.InlineLink };
    private readonly MonochromeButton _clearLogoBtn = new() { Text = "clear logo", Kind = MonochromeButtonKind.Secondary };
    private readonly Label _logoPathLabel = new();

    private readonly MonochromeInputField _studioNameField = new() { FieldLabel = "Studio Name *", PlaceholderText = "My Creative Studio", MaxInputLength = 100 };
    private readonly MonochromeInputField _ownerNameField = new() { FieldLabel = "Owner Name *", PlaceholderText = "e.g. Carla Mendoza", MaxInputLength = 100 };
    private readonly MonochromeInputField _emailField = new() { FieldLabel = "Email", PlaceholderText = "studio@example.com", MaxInputLength = 150 };
    private readonly MonochromeInputField _phoneField = new() { FieldLabel = "Phone", PlaceholderText = "+63 917 555 0100", MaxInputLength = 30 };
    private readonly MonochromeInputField _currencyField = new() { FieldLabel = "Currency Symbol *", PlaceholderText = "₱", MaxInputLength = 5 };
    private readonly MonochromeInputField _paymentNotesField = new() { FieldLabel = "Default Payment Instructions", PlaceholderText = "Bank / GCash / Maya details printed on invoices", IsMultiline = true, MaxInputLength = 500 };

    private readonly Label _statusBannerLabel = new();
    private readonly MonochromeButton _saveSettingsButton = new() { Text = "save settings", Kind = MonochromeButtonKind.Primary };

    private readonly Label _appearanceSectionLabel = new();
    private readonly Panel _appearanceRule = new();
    private readonly FlowLayoutPanel _themeButtonsRow = new();
    private readonly MonochromeButton _themeSystemBtn = new() { Text = "SYSTEM", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _themeLightBtn = new() { Text = "LIGHT", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _themeDarkBtn = new() { Text = "DARK", Kind = MonochromeButtonKind.Secondary };
    private readonly Label _highContrastNoteLabel = new();

    private readonly Label _dbSectionLabel = new();
    private readonly Panel _dbRule = new();
    private readonly Label _dbPathLabel = new();
    private readonly Label _dbScopeNoteLabel = new();
    private readonly Label _appVersionLabel = new();
    private readonly Label _selfCheckResultLabel = new();
    private readonly Label _diagnosticsResultLabel = new();
    private readonly MonochromeButton _backupDbBtn = new() { Text = "backup database ↗", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _restoreDbBtn = new() { Text = "restore database →", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _exportDiagnosticsBtn = new() { Text = "export diagnostics ↗", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _firstLaunchCheckBtn = new() { Text = "run first-launch check", Kind = MonochromeButtonKind.Secondary };
    private readonly Label _backupResultLabel = new();
    private readonly Label _releaseManifestLabel = new();
    private readonly Label _migrationStatusLabel = new();
    private readonly MonochromeButton _applyMigrationsBtn = new() { Text = "apply migrations →", Kind = MonochromeButtonKind.Secondary };
    private readonly Label _migrationResultLabel = new();
    private readonly MonochromeButton _demoModeToggleBtn = new() { Text = "enter demo mode →", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _seedDemoBtn = new() { Text = "seed demo data", Kind = MonochromeButtonKind.Secondary };
    private readonly MonochromeButton _clearDemoBtn = new() { Text = "clear demo data", Kind = MonochromeButtonKind.Secondary };
    private readonly Label _demoStatusLabel = new();

    private CodeAnastasyaPalette _palette = CodeAnastasyaPalette.CreateLight();
    private TypographyRegistry? _typography;
    private StudioProfile _loadedBaseline = new();
    private string? _stagedLogoPath;
    private Image? _logoImage;
    private bool _loadingProfile;
    private string? _diagnosticsOutputPathOverride;

    public SettingsView(
        IStudioService studioService,
        IAppBootstrapService bootstrapService,
        IEventBus eventBus,
        ThemeManager themeManager,
        IAppLogger logger,
        string? assetsDirectory = null,
        IAppDiagnosticsService? appDiagnosticsService = null,
        IDatabaseHealthService? databaseHealthService = null,
        IMigrationService? migrationService = null,
        IDemoSeedService? demoSeedService = null,
        IReleaseManifestService? releaseManifestService = null,
        WorkspaceSession? workspaceSession = null,
        Func<bool, bool>? toggleDemoModeHandler = null,
        Func<bool>? confirmDemoResetOverride = null)
    {
        ArgumentNullException.ThrowIfNull(studioService);
        ArgumentNullException.ThrowIfNull(bootstrapService);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(themeManager);
        ArgumentNullException.ThrowIfNull(logger);

        _studioService = studioService;
        _bootstrapService = bootstrapService;
        _appDiagnosticsService = appDiagnosticsService;
        _databaseHealthService = databaseHealthService;
        _migrationService = migrationService;
        _demoSeedService = demoSeedService;
        _releaseManifestService = releaseManifestService;
        _workspaceSession = workspaceSession;
        _toggleDemoModeHandler = toggleDemoModeHandler;
        _confirmDemoResetOverride = confirmDemoResetOverride;
        _eventBus = eventBus;
        _themeManager = themeManager;
        _logger = logger;
        _assetsDirectory = string.IsNullOrWhiteSpace(assetsDirectory)
            ? LogoAssetHelper.GetDefaultAssetsDirectory()
            : Path.GetFullPath(assetsDirectory);

        DoubleBuffered = true;
        AutoScroll = true;
        Dock = DockStyle.Fill;
        Padding = new Padding(24, 16, 24, 32);

        _errorProvider.Inner.ContainerControl = this;

        _measureColumn.Location = new Point(24, 16);
        _measureColumn.Width = 672;
        _measureColumn.AutoSize = true;

        _titleLabel.Dock = DockStyle.Top;
        _titleLabel.Height = 52;
        _titleLabel.TextAlign = ContentAlignment.BottomLeft;

        _profileSectionLabel.Dock = DockStyle.Top;
        _profileSectionLabel.Height = 32;
        _profileSectionLabel.TextAlign = ContentAlignment.BottomLeft;
        _profileRule.Dock = DockStyle.Top;
        _profileRule.Height = 1;

        _logoRow.Dock = DockStyle.Top;
        _logoRow.Height = 84;
        _logoRow.Padding = new Padding(0, 12, 0, 8);

        _logoPreviewBox.Size = new Size(60, 60);
        _logoPreviewBox.Location = new Point(0, 12);
        _logoPreviewBox.Paint += OnLogoPreviewPaint;

        _chooseLogoBtn.Size = new Size(124, 30);
        _chooseLogoBtn.Location = new Point(76, 14);
        _chooseLogoBtn.Click += (_, _) => BrowseAndImportLogo();

        _clearLogoBtn.Size = new Size(96, 30);
        _clearLogoBtn.Location = new Point(208, 14);
        _clearLogoBtn.Click += (_, _) => ClearLogo();

        _logoPathLabel.Location = new Point(76, 48);
        _logoPathLabel.Size = new Size(580, 20);
        _logoPathLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _logoPathLabel.AutoEllipsis = true;

        _logoRow.Controls.Add(_logoPreviewBox);
        _logoRow.Controls.Add(_chooseLogoBtn);
        _logoRow.Controls.Add(_clearLogoBtn);
        _logoRow.Controls.Add(_logoPathLabel);

        var profileFields = new MonochromeInputField[]
        {
            _studioNameField,
            _ownerNameField,
            _emailField,
            _phoneField,
            _currencyField,
            _paymentNotesField
        };
        foreach (var field in profileFields)
        {
            field.Dock = DockStyle.Top;
            field.AttachErrorProvider(_errorProvider);
            field.InputTextChanged += (_, _) =>
            {
                if (!_loadingProfile)
                {
                    field.ClearError();
                    _statusBannerLabel.Visible = false;
                }
            };
        }

        _statusBannerLabel.Dock = DockStyle.Top;
        _statusBannerLabel.Height = 30;
        _statusBannerLabel.Visible = false;
        _statusBannerLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusBannerLabel.Padding = new Padding(8, 0, 8, 0);

        var saveBar = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 8, 0, 8) };
        _saveSettingsButton.Size = new Size(148, 36);
        _saveSettingsButton.Location = new Point(0, 8);
        _saveSettingsButton.Click += (_, _) => TrySaveChanges();
        saveBar.Controls.Add(_saveSettingsButton);

        var appearanceSpacer = new Panel { Dock = DockStyle.Top, Height = 24 };
        _appearanceSectionLabel.Dock = DockStyle.Top;
        _appearanceSectionLabel.Height = 28;
        _appearanceSectionLabel.TextAlign = ContentAlignment.BottomLeft;
        _appearanceRule.Dock = DockStyle.Top;
        _appearanceRule.Height = 1;

        _themeButtonsRow.Dock = DockStyle.Top;
        _themeButtonsRow.Height = 48;
        _themeButtonsRow.Padding = new Padding(0, 10, 0, 4);
        _themeSystemBtn.Size = new Size(92, 32);
        _themeLightBtn.Size = new Size(92, 32);
        _themeDarkBtn.Size = new Size(92, 32);
        _themeSystemBtn.Click += (_, _) => _themeManager.SetMode(ThemeMode.System);
        _themeLightBtn.Click += (_, _) => _themeManager.SetMode(ThemeMode.Light);
        _themeDarkBtn.Click += (_, _) => _themeManager.SetMode(ThemeMode.Dark);
        _themeButtonsRow.Controls.Add(_themeSystemBtn);
        _themeButtonsRow.Controls.Add(_themeLightBtn);
        _themeButtonsRow.Controls.Add(_themeDarkBtn);

        _highContrastNoteLabel.Dock = DockStyle.Top;
        _highContrastNoteLabel.Height = 22;
        _highContrastNoteLabel.Visible = false;
        _highContrastNoteLabel.Text = "Windows High Contrast is active — OS SystemColors override applied.";

        var dbSpacer = new Panel { Dock = DockStyle.Top, Height = 24 };
        _dbSectionLabel.Dock = DockStyle.Top;
        _dbSectionLabel.Height = 28;
        _dbSectionLabel.TextAlign = ContentAlignment.BottomLeft;
        _dbRule.Dock = DockStyle.Top;
        _dbRule.Height = 1;

        var dbPanel = new Panel { Dock = DockStyle.Top, Height = 472, Padding = new Padding(0, 10, 0, 8) };
        _dbPathLabel.Location = new Point(0, 10);
        _dbPathLabel.Size = new Size(650, 20);
        _dbPathLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _dbPathLabel.AutoEllipsis = true;

        _dbScopeNoteLabel.Location = new Point(0, 32);
        _dbScopeNoteLabel.Size = new Size(650, 34);
        _dbScopeNoteLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _dbScopeNoteLabel.Text = "Note: .db database backups export SQLite records only and do not bundle ui-prefs.json or external logo asset files.";

        _appVersionLabel.Location = new Point(0, 68);
        _appVersionLabel.Size = new Size(650, 20);
        _appVersionLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _appVersionLabel.AutoEllipsis = true;
        _appVersionLabel.Text = "APP VERSION: unavailable";

        _exportDiagnosticsBtn.Size = new Size(176, 34);
        _exportDiagnosticsBtn.AccessibleName = "Export diagnostics";
        _exportDiagnosticsBtn.Location = new Point(0, 94);
        _exportDiagnosticsBtn.Enabled = _appDiagnosticsService is not null;
        _exportDiagnosticsBtn.Click += (_, _) => PromptAndExportDiagnostics();

        _firstLaunchCheckBtn.Size = new Size(190, 34);
        _firstLaunchCheckBtn.AccessibleName = "Run first-launch self-check";
        _firstLaunchCheckBtn.Location = new Point(190, 94);
        _firstLaunchCheckBtn.Enabled = _databaseHealthService is not null;
        _firstLaunchCheckBtn.Click += (_, _) => ExecuteFirstLaunchCheck();

        _selfCheckResultLabel.Location = new Point(0, 132);
        _selfCheckResultLabel.Size = new Size(650, 42);
        _selfCheckResultLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _selfCheckResultLabel.AutoEllipsis = true;
        _selfCheckResultLabel.Visible = false;

        _diagnosticsResultLabel.Location = new Point(0, 176);
        _diagnosticsResultLabel.Size = new Size(650, 22);
        _diagnosticsResultLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _diagnosticsResultLabel.AutoEllipsis = true;
        _diagnosticsResultLabel.Visible = false;

        _backupDbBtn.Size = new Size(176, 34);
        _backupDbBtn.Location = new Point(0, 204);
        _backupDbBtn.Click += (_, _) => PromptAndExportBackup();

        _restoreDbBtn.Size = new Size(176, 34);
        _restoreDbBtn.Location = new Point(190, 204);
        _restoreDbBtn.Click += (_, _) => PromptAndRestoreBackup();

        _backupResultLabel.Location = new Point(0, 244);
        _backupResultLabel.Size = new Size(650, 22);
        _backupResultLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _backupResultLabel.AutoEllipsis = true;
        _backupResultLabel.Visible = false;

        _releaseManifestLabel.Location = new Point(0, 274);
        _releaseManifestLabel.Size = new Size(650, 20);
        _releaseManifestLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _releaseManifestLabel.AutoEllipsis = true;
        _releaseManifestLabel.Text = "RELEASE MANIFEST: standalone / unavailable";

        _migrationStatusLabel.Location = new Point(0, 298);
        _migrationStatusLabel.Size = new Size(650, 20);
        _migrationStatusLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _migrationStatusLabel.AutoEllipsis = true;
        _migrationStatusLabel.Text = "SCHEMA MIGRATIONS: unavailable";

        _applyMigrationsBtn.Size = new Size(190, 34);
        _applyMigrationsBtn.AccessibleName = "Apply pending schema migrations";
        _applyMigrationsBtn.Location = new Point(0, 324);
        _applyMigrationsBtn.Enabled = _migrationService is not null;
        _applyMigrationsBtn.Click += (_, _) => _ = ExecuteApplyMigrations();

        _migrationResultLabel.Location = new Point(0, 364);
        _migrationResultLabel.Size = new Size(650, 22);
        _migrationResultLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _migrationResultLabel.AutoEllipsis = true;
        _migrationResultLabel.Visible = false;

        _demoModeToggleBtn.Size = new Size(176, 34);
        _demoModeToggleBtn.AccessibleName = "Toggle isolated demo mode";
        _demoModeToggleBtn.Location = new Point(0, 394);
        _demoModeToggleBtn.Enabled = _workspaceSession is not null || _toggleDemoModeHandler is not null;
        _demoModeToggleBtn.Click += (_, _) => ToggleDemoMode();

        _seedDemoBtn.Size = new Size(156, 34);
        _seedDemoBtn.AccessibleName = "Seed isolated demo workspace";
        _seedDemoBtn.Location = new Point(186, 394);
        _seedDemoBtn.Enabled = _demoSeedService is not null;
        _seedDemoBtn.Click += (_, _) => _ = ExecuteSeedDemo();

        _clearDemoBtn.Size = new Size(156, 34);
        _clearDemoBtn.AccessibleName = "Clear isolated demo workspace";
        _clearDemoBtn.Location = new Point(352, 394);
        _clearDemoBtn.Enabled = _demoSeedService is not null;
        _clearDemoBtn.Click += (_, _) => _ = ExecuteClearDemo();

        _demoStatusLabel.Location = new Point(0, 434);
        _demoStatusLabel.Size = new Size(650, 24);
        _demoStatusLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _demoStatusLabel.AutoEllipsis = true;
        _demoStatusLabel.Visible = false;

        dbPanel.Controls.Add(_dbPathLabel);
        dbPanel.Controls.Add(_dbScopeNoteLabel);
        dbPanel.Controls.Add(_appVersionLabel);
        dbPanel.Controls.Add(_exportDiagnosticsBtn);
        dbPanel.Controls.Add(_firstLaunchCheckBtn);
        dbPanel.Controls.Add(_selfCheckResultLabel);
        dbPanel.Controls.Add(_diagnosticsResultLabel);
        dbPanel.Controls.Add(_backupDbBtn);
        dbPanel.Controls.Add(_restoreDbBtn);
        dbPanel.Controls.Add(_backupResultLabel);
        dbPanel.Controls.Add(_releaseManifestLabel);
        dbPanel.Controls.Add(_migrationStatusLabel);
        dbPanel.Controls.Add(_applyMigrationsBtn);
        dbPanel.Controls.Add(_migrationResultLabel);
        dbPanel.Controls.Add(_demoModeToggleBtn);
        dbPanel.Controls.Add(_seedDemoBtn);
        dbPanel.Controls.Add(_clearDemoBtn);
        dbPanel.Controls.Add(_demoStatusLabel);

        // Reverse visual order for Dock = Top.
        _measureColumn.Controls.Add(dbPanel);
        _measureColumn.Controls.Add(_dbRule);
        _measureColumn.Controls.Add(_dbSectionLabel);
        _measureColumn.Controls.Add(dbSpacer);
        _measureColumn.Controls.Add(_highContrastNoteLabel);
        _measureColumn.Controls.Add(_themeButtonsRow);
        _measureColumn.Controls.Add(_appearanceRule);
        _measureColumn.Controls.Add(_appearanceSectionLabel);
        _measureColumn.Controls.Add(appearanceSpacer);
        _measureColumn.Controls.Add(saveBar);
        _measureColumn.Controls.Add(_statusBannerLabel);
        _measureColumn.Controls.Add(_paymentNotesField);
        _measureColumn.Controls.Add(_currencyField);
        _measureColumn.Controls.Add(_phoneField);
        _measureColumn.Controls.Add(_emailField);
        _measureColumn.Controls.Add(_ownerNameField);
        _measureColumn.Controls.Add(_studioNameField);
        _measureColumn.Controls.Add(_logoRow);
        _measureColumn.Controls.Add(_profileRule);
        _measureColumn.Controls.Add(_profileSectionLabel);
        _measureColumn.Controls.Add(_titleLabel);

        Controls.Add(_measureColumn);

        SizeChanged += (_, _) =>
        {
            var available = Math.Max(300, ClientSize.Width - 48);
            _measureColumn.Width = Math.Min(672, available);
        };

        _subscription = _eventBus.SubscribeAll(OnDomainEventReceived);
        LoadFromBackend();
    }

    public bool HasUnsavedChanges =>
        !string.Equals(_studioNameField.Value, _loadedBaseline.StudioName, StringComparison.Ordinal)
        || !string.Equals(_ownerNameField.Value, _loadedBaseline.OwnerName, StringComparison.Ordinal)
        || !string.Equals(_emailField.Value, _loadedBaseline.Email ?? string.Empty, StringComparison.Ordinal)
        || !string.Equals(_phoneField.Value, _loadedBaseline.Phone ?? string.Empty, StringComparison.Ordinal)
        || !string.Equals(_currencyField.Value, _loadedBaseline.CurrencySymbol, StringComparison.Ordinal)
        || !string.Equals(_paymentNotesField.Value, _loadedBaseline.PaymentInstructions ?? string.Empty, StringComparison.Ordinal)
        || !string.Equals(_stagedLogoPath, _loadedBaseline.LogoPath, StringComparison.Ordinal);

    internal int MeasureWidth => _measureColumn.Width;

    internal string? StagedLogoPath => _stagedLogoPath;

    internal bool HasLoadedLogoBitmap => _logoImage is not null;

    internal string StatusBannerText => _statusBannerLabel.Text;

    internal string? CurrencyErrorMessage => _currencyField.ErrorMessage;

    internal void SetProfileInputsForTest(
        string studioName,
        string ownerName,
        string currencySymbol = "₱",
        string? email = null,
        string? phone = null,
        string? paymentInstructions = null)
    {
        _studioNameField.Value = studioName;
        _ownerNameField.Value = ownerName;
        _currencyField.Value = currencySymbol;
        _emailField.Value = email ?? string.Empty;
        _phoneField.Value = phone ?? string.Empty;
        _paymentNotesField.Value = paymentInstructions ?? string.Empty;
    }

    internal string? ImportLogoFile(string sourcePath)
    {
        var copied = LogoAssetHelper.CopyLogoIntoWorkspaceAssets(sourcePath, _assetsDirectory, _logger);
        if (copied is null)
        {
            ShowBanner("Unable to load or import the selected PNG/JPG image file.");
            return null;
        }

        _stagedLogoPath = copied;
        ReloadLogoPreview();
        return copied;
    }

    public void ClearLogo()
    {
        _stagedLogoPath = null;
        ReloadLogoPreview();
    }

    internal ServiceResult<ExportResult> ExecuteBackupForTest(string destinationPath)
    {
        if (_workspaceSession?.IsDemoMode == true)
        {
            var blocked = ServiceResult<ExportResult>.Fail(
                ErrorCodes.InvalidStateTransition,
                "Backup and restore are disabled while Demo Mode is active.");
            _backupResultLabel.Text = "! BACKUP AND RESTORE ARE DISABLED IN DEMO MODE";
            _backupResultLabel.Visible = true;
            return blocked;
        }

        return ApplyBackupResult(_studioService.ExportBackup(destinationPath));
    }

    public void LoadFromBackend()
    {
        RefreshSystemStatusOnly();

        var result = _studioService.GetProfile();
        if (!result.IsSuccess || result.Data is null)
        {
            ShowBanner(result.Error?.Message ?? "Unable to load studio profile.");
            return;
        }

        PopulateFromProfile(result.Data);
    }

    public void RefreshSystemStatusOnly()
    {
        LoadAppVersion();
        LoadReleaseManifest();
        LoadMigrationStatus();
        UpdateDatabaseModeControls();

        var runtimeInfo = _bootstrapService.GetRuntimeInfo();
        var activePath = _workspaceSession?.ActiveDatabasePath
                         ?? (runtimeInfo.IsSuccess && runtimeInfo.Data is not null ? runtimeInfo.Data.DatabasePath : string.Empty);
        if (!string.IsNullOrWhiteSpace(activePath))
        {
            _dbPathLabel.Text = $"DB PATH: {activePath}";
        }
    }

    public bool TrySaveChanges()
    {
        ClearErrors();

        var request = new UpdateStudioProfileRequest
        {
            StudioName = _studioNameField.Value,
            OwnerName = _ownerNameField.Value,
            Email = _emailField.Value,
            Phone = _phoneField.Value,
            LogoPath = _stagedLogoPath,
            PaymentInstructions = _paymentNotesField.Value,
            CurrencySymbol = _currencyField.Value
        };

        var result = _studioService.UpdateProfile(request);
        if (result.IsSuccess && result.Data is not null)
        {
            PopulateFromProfile(result.Data);
            ShowBanner("Settings saved.", isError: false);
            return true;
        }

        ApplyErrorResponse(result.Error);
        return false;
    }

    public void DiscardChanges()
    {
        ClearErrors();
        PopulateFromProfile(_loadedBaseline);
    }

    public void ApplyTheme(CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        _palette = palette;
        _typography = typography;
        BackColor = palette.Background;
        _measureColumn.BackColor = palette.Background;
        _errorProvider.ApplyTheme(palette);

        _titleLabel.Font = typography.PageTitle;
        _titleLabel.ForeColor = palette.Ink;
        _titleLabel.BackColor = palette.Background;
        _titleLabel.Text = typography.FormatDisplayText("settings");

        _profileSectionLabel.Font = typography.SectionHeader;
        _profileSectionLabel.ForeColor = palette.TextMuted;
        _profileSectionLabel.Text = typography.FormatDisplayText("01 — studio profile");
        _profileRule.BackColor = palette.Gray200;

        _logoRow.BackColor = palette.Background;
        _logoPreviewBox.BackColor = palette.Background;
        _chooseLogoBtn.ApplyTheme(palette, typography);
        _clearLogoBtn.ApplyTheme(palette, typography);
        _logoPathLabel.Font = typography.MicroLabel;
        _logoPathLabel.ForeColor = palette.TextMuted;

        _studioNameField.ApplyTheme(palette, typography);
        _ownerNameField.ApplyTheme(palette, typography);
        _emailField.ApplyTheme(palette, typography);
        _phoneField.ApplyTheme(palette, typography);
        _currencyField.ApplyTheme(palette, typography);
        _paymentNotesField.ApplyTheme(palette, typography);

        _statusBannerLabel.Font = typography.MicroLabel;
        _statusBannerLabel.ForeColor = palette.Ink;
        _statusBannerLabel.BackColor = palette.Gray50;
        _saveSettingsButton.ApplyTheme(palette, typography);

        _appearanceSectionLabel.Font = typography.SectionHeader;
        _appearanceSectionLabel.ForeColor = palette.TextMuted;
        _appearanceSectionLabel.Text = typography.FormatDisplayText("02 — appearance");
        _appearanceRule.BackColor = palette.Gray200;
        _themeButtonsRow.BackColor = palette.Background;
        ApplyThemeModeSelection(_themeManager.CurrentMode, palette, typography);

        _highContrastNoteLabel.Font = typography.MicroLabel;
        _highContrastNoteLabel.ForeColor = palette.Ink;
        _highContrastNoteLabel.Visible = palette.IsHighContrast;

        _dbSectionLabel.Font = typography.SectionHeader;
        _dbSectionLabel.ForeColor = palette.TextMuted;
        _dbSectionLabel.Text = typography.FormatDisplayText("03 — local database");
        _dbRule.BackColor = palette.Gray200;
        _dbPathLabel.Font = typography.InputMono;
        _dbPathLabel.ForeColor = palette.Ink;
        _dbScopeNoteLabel.Font = typography.SmallUI;
        _dbScopeNoteLabel.ForeColor = palette.Gray500;
        _appVersionLabel.Font = typography.MicroLabel;
        _appVersionLabel.ForeColor = palette.Ink;
        _appVersionLabel.BackColor = palette.Background;
        _selfCheckResultLabel.Font = typography.MicroLabel;
        _selfCheckResultLabel.ForeColor = palette.Ink;
        _selfCheckResultLabel.BackColor = palette.Background;
        _diagnosticsResultLabel.Font = typography.MicroLabel;
        _diagnosticsResultLabel.ForeColor = palette.Ink;
        _diagnosticsResultLabel.BackColor = palette.Background;
        _exportDiagnosticsBtn.ApplyTheme(palette, typography);
        _firstLaunchCheckBtn.ApplyTheme(palette, typography);
        _backupDbBtn.ApplyTheme(palette, typography);
        _restoreDbBtn.ApplyTheme(palette, typography);
        _backupResultLabel.Font = typography.MicroLabel;
        _backupResultLabel.ForeColor = palette.Ink;
        _releaseManifestLabel.Font = typography.MicroLabel;
        _releaseManifestLabel.ForeColor = palette.TextMuted;
        _releaseManifestLabel.BackColor = palette.Background;
        _migrationStatusLabel.Font = typography.MicroLabel;
        _migrationStatusLabel.ForeColor = palette.Ink;
        _migrationStatusLabel.BackColor = palette.Background;
        _applyMigrationsBtn.ApplyTheme(palette, typography);
        _migrationResultLabel.Font = typography.MicroLabel;
        _migrationResultLabel.ForeColor = palette.Ink;
        _migrationResultLabel.BackColor = palette.Background;
        _demoModeToggleBtn.ApplyTheme(palette, typography);
        _seedDemoBtn.ApplyTheme(palette, typography);
        _clearDemoBtn.ApplyTheme(palette, typography);
        _demoStatusLabel.Font = typography.MicroLabel;
        _demoStatusLabel.ForeColor = palette.Ink;
        _demoStatusLabel.BackColor = palette.Background;

        _logoPreviewBox.Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _subscription.Dispose();
            _errorProvider.Dispose();
            _logoImage?.Dispose();
            _logoImage = null;
        }
        base.Dispose(disposing);
    }

    private void ApplyThemeModeSelection(ThemeMode mode, CodeAnastasyaPalette palette, TypographyRegistry typography)
    {
        _themeSystemBtn.Kind = mode == ThemeMode.System ? MonochromeButtonKind.Primary : MonochromeButtonKind.Secondary;
        _themeLightBtn.Kind = mode == ThemeMode.Light ? MonochromeButtonKind.Primary : MonochromeButtonKind.Secondary;
        _themeDarkBtn.Kind = mode == ThemeMode.Dark ? MonochromeButtonKind.Primary : MonochromeButtonKind.Secondary;

        _themeSystemBtn.ApplyTheme(palette, typography);
        _themeLightBtn.ApplyTheme(palette, typography);
        _themeDarkBtn.ApplyTheme(palette, typography);
    }

    private void PopulateFromProfile(StudioProfile profile)
    {
        _loadingProfile = true;
        try
        {
            _loadedBaseline = profile;
            _studioNameField.Value = profile.StudioName;
            _ownerNameField.Value = profile.OwnerName;
            _emailField.Value = profile.Email ?? string.Empty;
            _phoneField.Value = profile.Phone ?? string.Empty;
            _currencyField.Value = profile.CurrencySymbol;
            _paymentNotesField.Value = profile.PaymentInstructions ?? string.Empty;
            _stagedLogoPath = profile.LogoPath;
            ReloadLogoPreview();
        }
        finally
        {
            _loadingProfile = false;
        }
    }

    private void ReloadLogoPreview()
    {
        var previous = _logoImage;
        _logoImage = LogoAssetHelper.TryLoadNonLockingBitmap(_stagedLogoPath, _logger);
        previous?.Dispose();

        _logoPathLabel.Text = string.IsNullOrWhiteSpace(_stagedLogoPath)
            ? "NO LOGO SELECTED (MONOGRAM FALLBACK)"
            : _logoImage is not null
                ? _stagedLogoPath
                : $"MISSING/UNREADABLE FILE (MONOGRAM FALLBACK): {Path.GetFileName(_stagedLogoPath)}";

        _logoPreviewBox.Invalidate();
    }

    private void OnLogoPreviewPaint(object? sender, PaintEventArgs e)
    {
        if (_typography is null)
        {
            return;
        }

        LogoAssetHelper.PaintLogoOrMonogram(
            e.Graphics,
            _logoPreviewBox.ClientRectangle,
            _logoImage,
            _studioNameField.Value,
            _palette,
            _typography);
    }

    private void BrowseAndImportLogo()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Choose Studio Logo",
            Filter = "PNG or JPEG images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            _ = ImportLogoFile(dialog.FileName);
        }
    }

    internal ServiceResult<SystemHealth> RestoreBackupForTest(string sourceBackupPath) =>
        RestoreBackupInternal(sourceBackupPath);

    internal ServiceResult<FirstLaunchVerificationResult> ExecuteFirstLaunchCheckForTest() =>
        ExecuteFirstLaunchCheck();

    internal string AppVersionTextForTest => _appVersionLabel.Text;

    internal string SelfCheckResultTextForTest => _selfCheckResultLabel.Text;

    internal string DiagnosticsResultTextForTest => _diagnosticsResultLabel.Text;

    internal string MigrationStatusTextForTest => _migrationStatusLabel.Text;

    internal string MigrationResultTextForTest => _migrationResultLabel.Text;

    internal string ReleaseManifestTextForTest => _releaseManifestLabel.Text;

    internal string DemoStatusTextForTest => _demoStatusLabel.Text;

    internal bool IsBackupEnabledForTest => _backupDbBtn.Enabled;

    internal bool IsRestoreEnabledForTest => _restoreDbBtn.Enabled;

    internal void SetConfirmDemoResetOverrideForTest(Func<bool>? callback) =>
        _confirmDemoResetOverride = callback;

    internal void SetDiagnosticsOutputPathOverrideForTest(string? path) =>
        _diagnosticsOutputPathOverride = path;

    internal void TriggerDiagnosticsExportFromAlert() => PromptAndExportDiagnostics();

    internal void TriggerApplyMigrationsForTest()
    {
        if (_applyMigrationsBtn.CanSelect)
        {
            _applyMigrationsBtn.PerformClick();
        }
        else
        {
            _ = ExecuteApplyMigrations();
        }
    }

    internal void TriggerSeedDemoForTest()
    {
        if (_seedDemoBtn.CanSelect)
        {
            _seedDemoBtn.PerformClick();
        }
        else
        {
            _ = ExecuteSeedDemo();
        }
    }

    internal void TriggerClearDemoForTest()
    {
        if (_clearDemoBtn.CanSelect)
        {
            _clearDemoBtn.PerformClick();
        }
        else
        {
            _ = ExecuteClearDemo();
        }
    }

    internal void TriggerToggleDemoModeForTest()
    {
        if (_demoModeToggleBtn.CanSelect)
        {
            _demoModeToggleBtn.PerformClick();
        }
        else
        {
            ToggleDemoMode();
        }
    }

    internal void TriggerFirstLaunchCheckForTest() => _firstLaunchCheckBtn.PerformClick();

    internal void TriggerDiagnosticsExportForTest(string outputPath)
    {
        _diagnosticsOutputPathOverride = outputPath;
        try
        {
            _exportDiagnosticsBtn.PerformClick();
        }
        finally
        {
            _diagnosticsOutputPathOverride = null;
        }
    }

    internal ServiceResult<ExportResult> ExecuteDiagnosticsExportForTest(string outputPath) =>
        ApplyDiagnosticsExportResult(_appDiagnosticsService?.ExportDiagnosticsBundle(new ExportDiagnosticsBundleRequest
        {
            OutputPath = outputPath
        }) ?? ServiceResult<ExportResult>.Fail(
            ErrorCodes.StorageIo,
            "Diagnostics service is unavailable."));

    private void LoadAppVersion()
    {
        if (_appDiagnosticsService is null)
        {
            return;
        }

        var result = _appDiagnosticsService.GetAppVersionInfo();
        if (!result.IsSuccess || result.Data is null)
        {
            _appVersionLabel.Text = $"APP VERSION UNAVAILABLE: {result.Error?.Message}";
            return;
        }

        _appVersionLabel.Text =
            $"APP VERSION {result.Data.AppVersion} · {result.Data.RuntimeTarget} · " +
            $"{result.Data.DeploymentMode} · DB SCHEMA {result.Data.SchemaVersion}";
    }

    private void LoadReleaseManifest()
    {
        if (_releaseManifestService is null)
        {
            return;
        }

        var result = _releaseManifestService.GetReleaseManifest();
        if (!result.IsSuccess || result.Data is null)
        {
            _releaseManifestLabel.Text = string.Equals(result.Error?.ErrorCode, ErrorCodes.NotFound, StringComparison.Ordinal)
                ? "RELEASE MANIFEST: standalone (not installed via Setup)"
                : $"RELEASE MANIFEST INVALID: {result.Error?.Message ?? "malformed manifest"}";
            return;
        }

        var digestPrefix = result.Data.Sha256Checksum.Length >= 12
            ? result.Data.Sha256Checksum[..12]
            : result.Data.Sha256Checksum;
        _releaseManifestLabel.Text =
            $"RELEASE MANIFEST {result.Data.ReleaseTag} · {result.Data.InstallerFileName} · SHA256 {digestPrefix}…";
    }

    private void LoadMigrationStatus()
    {
        if (_migrationService is null)
        {
            return;
        }

        var result = _migrationService.ListSchemaMigrations();
        if (!result.IsSuccess || result.Data is null)
        {
            _migrationStatusLabel.Text = $"SCHEMA MIGRATIONS UNAVAILABLE: {result.Error?.Message}";
            return;
        }

        _migrationStatusLabel.Text =
            $"SCHEMA VERSION v{result.Data.CurrentSchemaVersion} · {result.Data.AppliedMigrations.Count} APPLIED · {result.Data.PendingCount} PENDING";
    }

    private void UpdateDatabaseModeControls()
    {
        var inDemo = _workspaceSession?.IsDemoMode == true;
        _backupDbBtn.Enabled = !inDemo;
        _restoreDbBtn.Enabled = !inDemo;
        _demoModeToggleBtn.Text = inDemo ? "exit demo mode →" : "enter demo mode →";
    }

    private ServiceResult<MigrationStatusResponse> ExecuteApplyMigrations()
    {
        if (_migrationService is null)
        {
            return ServiceResult<MigrationStatusResponse>.Fail(
                ErrorCodes.StorageIo,
                "Migration service is unavailable.");
        }

        var result = _migrationService.ApplyPendingMigrations();
        if (!result.IsSuccess || result.Data is null)
        {
            _migrationResultLabel.Text = $"MIGRATION FAILED: {result.Error?.Message}";
        }
        else
        {
            LoadMigrationStatus();
            LoadAppVersion();
            _migrationResultLabel.Text =
                $"MIGRATIONS AT v{result.Data.CurrentSchemaVersion} ({result.Data.AppliedMigrations.Count} APPLIED)";
        }

        _migrationResultLabel.Visible = true;
        return result;
    }

    private void ToggleDemoMode()
    {
        var target = _workspaceSession?.IsDemoMode != true;
        var switched = _toggleDemoModeHandler?.Invoke(target) ??
                       (_workspaceSession is not null && (target
                           ? _workspaceSession.EnterDemoMode().IsSuccess
                           : _workspaceSession.ExitDemoMode().IsSuccess));

        if (!switched)
        {
            _demoStatusLabel.Text = "DEMO MODE SWITCH CANCELED OR FAILED";
            _demoStatusLabel.Visible = true;
            return;
        }

        UpdateDatabaseModeControls();
        _demoStatusLabel.Text = target
            ? "DEMO MODE ACTIVE (demo.db)"
            : "LIVE WORKSPACE ACTIVE (studio.db)";
        _demoStatusLabel.Visible = true;
    }

    private ServiceResult<SeedDemoResult> ExecuteSeedDemo()
    {
        if (_demoSeedService is null)
        {
            return ServiceResult<SeedDemoResult>.Fail(
                ErrorCodes.StorageIo,
                "Demo seed service is unavailable.");
        }

        var result = _demoSeedService.SeedDemoWorkspace(new SeedDemoRequest
        {
            ForceReset = false,
            IncludeOverdueSample = true
        });

        if (!result.IsSuccess &&
            string.Equals(result.Error?.ErrorCode, ErrorCodes.WorkspaceNotEmpty, StringComparison.Ordinal))
        {
            var confirmed = _confirmDemoResetOverride?.Invoke() ??
                            MessageBox.Show(
                                FindForm(),
                                "The isolated demo database (demo.db) already contains records. Replace its sample data? Your live studio.db stays untouched.",
                                "Reset Demo Workspace",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Question) == DialogResult.Yes;

            if (!confirmed)
            {
                _demoStatusLabel.Text = "DEMO SEED CANCELED — EXISTING DEMO DATA KEPT";
                _demoStatusLabel.Visible = true;
                return result;
            }

            result = _demoSeedService.SeedDemoWorkspace(new SeedDemoRequest
            {
                ForceReset = true,
                IncludeOverdueSample = true
            });
        }

        if (!result.IsSuccess || result.Data is null)
        {
            _demoStatusLabel.Text = $"DEMO SEED FAILED: {result.Error?.Message}";
        }
        else
        {
            _demoStatusLabel.Text =
                $"DEMO SEEDED (demo.db): {result.Data.ClientsSeeded} CLIENTS · {result.Data.ProjectsSeeded} PROJECTS · {result.Data.InvoicesSeeded} INVOICES";
        }

        _demoStatusLabel.Visible = true;
        return result;
    }

    private ServiceResult<ClearDemoResult> ExecuteClearDemo()
    {
        if (_demoSeedService is null)
        {
            return ServiceResult<ClearDemoResult>.Fail(
                ErrorCodes.StorageIo,
                "Demo seed service is unavailable.");
        }

        var result = _demoSeedService.ClearDemoWorkspace();
        _demoStatusLabel.Text = result.IsSuccess && result.Data is not null
            ? $"DEMO CLEARED (demo.db): {result.Data.ClientsDeleted} CLIENTS · {result.Data.InvoicesDeleted} INVOICES REMOVED"
            : $"DEMO CLEAR FAILED: {result.Error?.Message}";
        _demoStatusLabel.Visible = true;
        return result;
    }

    private ServiceResult<FirstLaunchVerificationResult> ExecuteFirstLaunchCheck()
    {
        if (_databaseHealthService is null)
        {
            return ServiceResult<FirstLaunchVerificationResult>.Fail(
                ErrorCodes.StorageIo,
                "Database verification service is unavailable.");
        }

        var result = _databaseHealthService.VerifyFirstLaunchSetup();
        if (!result.IsSuccess || result.Data is null)
        {
            _selfCheckResultLabel.Text = $"SELF-CHECK FAILED: {result.Error?.Message}";
        }
        else if (result.Data.Passed)
        {
            _selfCheckResultLabel.Text = "FIRST-LAUNCH SELF-CHECK PASSED · DATABASE READY";
        }
        else
        {
            var checks = new[]
            {
                result.Data.DatabaseFileCreated ? null : "database file",
                result.Data.ForeignKeysEnabled ? null : "foreign keys",
                result.Data.IntegrityCheckOk ? null : "integrity",
                result.Data.TableCount == ReferenceSchemaValidator.ExpectedTableCount ? null : "table count",
                result.Data.StudioProfileSeeded ? null : "studio profile"
            }.Where(check => check is not null);
            _selfCheckResultLabel.Text = $"SELF-CHECK NEEDS ATTENTION: {string.Join(", ", checks)}";
        }

        _selfCheckResultLabel.Visible = true;
        return result;
    }

    private void PromptAndExportDiagnostics()
    {
        if (_diagnosticsOutputPathOverride is not null)
        {
            var testResult = _appDiagnosticsService?.ExportDiagnosticsBundle(new ExportDiagnosticsBundleRequest
            {
                OutputPath = _diagnosticsOutputPathOverride
            }) ?? ServiceResult<ExportResult>.Fail(
                ErrorCodes.StorageIo,
                "Diagnostics service is unavailable.");
            _ = ApplyDiagnosticsExportResult(testResult);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Export StudioBench Diagnostics",
            Filter = "Diagnostics bundle (*.zip)|*.zip|Text report (*.txt)|*.txt|Log report (*.log)|*.log",
            DefaultExt = "zip",
            FileName = $"StudioBench-Diagnostics-{DateTime.Now:yyyyMMdd}.zip",
            AddExtension = true,
            OverwritePrompt = true
        };

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            var result = _appDiagnosticsService?.ExportDiagnosticsBundle(new ExportDiagnosticsBundleRequest
            {
                OutputPath = dialog.FileName
            }) ?? ServiceResult<ExportResult>.Fail(
                ErrorCodes.StorageIo,
                "Diagnostics service is unavailable.");
            _ = ApplyDiagnosticsExportResult(result);
        }
    }

    private ServiceResult<ExportResult> ApplyDiagnosticsExportResult(ServiceResult<ExportResult> result)
    {
        _diagnosticsResultLabel.Text = result.IsSuccess && result.Data is not null
            ? $"DIAGNOSTICS EXPORTED: {result.Data.OutputPath} ({result.Data.BytesWritten:N0} BYTES)"
            : $"DIAGNOSTICS EXPORT FAILED: {result.Error?.Message}";
        _diagnosticsResultLabel.Visible = true;
        return result;
    }

    private void PromptAndExportBackup()
    {
        if (_workspaceSession?.IsDemoMode == true)
        {
            _backupResultLabel.Text = "! BACKUP AND RESTORE ARE DISABLED IN DEMO MODE";
            _backupResultLabel.Visible = true;
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Backup StudioBench Database",
            Filter = "SQLite database (*.db;*.sqlite)|*.db;*.sqlite",
            DefaultExt = "db",
            FileName = $"StudioBench-Backup-{DateTime.Now:yyyyMMdd}.db",
            AddExtension = true,
            OverwritePrompt = true
        };

        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            _ = ApplyBackupResult(_studioService.ExportBackup(dialog.FileName));
        }
    }

    private void PromptAndRestoreBackup()
    {
        if (_workspaceSession?.IsDemoMode == true)
        {
            _backupResultLabel.Text = "! BACKUP AND RESTORE ARE DISABLED IN DEMO MODE";
            _backupResultLabel.Visible = true;
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Title = "Restore StudioBench Database",
            Filter = "SQLite database (*.db;*.sqlite)|*.db;*.sqlite",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        var confirm = MessageBox.Show(
            FindForm(),
            "Restoring a backup replaces your current StudioBench workspace database and reloads all views. Any unsaved Settings changes will be discarded. Continue?",
            "Confirm Database Restore",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm == DialogResult.Yes)
        {
            _ = RestoreBackupInternal(dialog.FileName);
        }
    }

    private ServiceResult<SystemHealth> RestoreBackupInternal(string sourceBackupPath)
    {
        if (_workspaceSession?.IsDemoMode == true)
        {
            _backupResultLabel.Text = "! BACKUP AND RESTORE ARE DISABLED IN DEMO MODE";
            _backupResultLabel.Visible = true;
            return ServiceResult<SystemHealth>.Fail(
                ErrorCodes.InvalidStateTransition,
                "Backup and restore are disabled while Demo Mode is active.");
        }

        var result = _studioService.RestoreDatabaseBackup(sourceBackupPath);
        if (result.IsSuccess && result.Data is not null)
        {
            LoadFromBackend();
            _backupResultLabel.Text =
                $"DATABASE RESTORED ({result.Data.TableCount} TABLES · SCHEMA v{result.Data.SchemaVersion})";
            _backupResultLabel.Visible = true;
            return result;
        }

        var message = result.Error?.FieldErrors?.FirstOrDefault()?.Message
                      ?? result.Error?.Message
                      ?? "Database restore failed.";
        _backupResultLabel.Text = $"! {message.ToUpperInvariant()}";
        _backupResultLabel.Visible = true;
        return result;
    }

    private ServiceResult<ExportResult> ApplyBackupResult(ServiceResult<ExportResult> result)
    {
        if (result.IsSuccess && result.Data is not null)
        {
            _backupResultLabel.Text = $"BACKUP WRITTEN: {result.Data.OutputPath} ({result.Data.BytesWritten:N0} BYTES)";
            _backupResultLabel.Visible = true;
            return result;
        }

        var message = result.Error?.FieldErrors?.FirstOrDefault()?.Message
                      ?? result.Error?.Message
                      ?? "Database backup failed.";
        _backupResultLabel.Text = $"! {message.ToUpperInvariant()}";
        _backupResultLabel.Visible = true;
        return result;
    }

    private void ClearErrors()
    {
        _errorProvider.Clear();
        _statusBannerLabel.Visible = false;
        _studioNameField.ClearError();
        _ownerNameField.ClearError();
        _emailField.ClearError();
        _phoneField.ClearError();
        _currencyField.ClearError();
        _paymentNotesField.ClearError();
    }

    private void ApplyErrorResponse(ErrorResponse? error)
    {
        if (error is null)
        {
            return;
        }

        if (string.Equals(error.ErrorCode, ErrorCodes.InvalidStateTransition, StringComparison.Ordinal))
        {
            _currencyField.SetError(error.Message);
            ShowBanner(error.Message, isError: true);
            return;
        }

        if (error.FieldErrors is not null)
        {
            foreach (var fieldError in error.FieldErrors)
            {
                switch (fieldError.Field)
                {
                    case "studioName":
                        _studioNameField.SetError(fieldError.Message);
                        break;
                    case "ownerName":
                        _ownerNameField.SetError(fieldError.Message);
                        break;
                    case "email":
                        _emailField.SetError(fieldError.Message);
                        break;
                    case "phone":
                        _phoneField.SetError(fieldError.Message);
                        break;
                    case "currencySymbol":
                        _currencyField.SetError(fieldError.Message);
                        break;
                    case "paymentInstructions":
                        _paymentNotesField.SetError(fieldError.Message);
                        break;
                    case "logoPath":
                        ShowBanner(fieldError.Message, isError: true);
                        break;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(error.Message))
        {
            ShowBanner(error.Message, isError: true);
        }
    }

    private void ShowBanner(string message, bool isError = true)
    {
        _statusBannerLabel.Text = isError ? $"! {message.ToUpperInvariant()}" : message.ToUpperInvariant();
        _statusBannerLabel.Visible = true;
    }

    private void OnDomainEventReceived(DomainEventEnvelope envelope)
    {
        if (IsDisposed)
        {
            return;
        }

        var isDatabaseRestored = string.Equals(envelope.EventType, DomainEventTypes.StudioDatabaseRestored, StringComparison.Ordinal);
        var isStatusRefreshEvent = envelope.EventType is
            DomainEventTypes.SystemMigrationApplied or
            DomainEventTypes.SystemDemoDataSeeded or
            DomainEventTypes.SystemDemoDataCleared;
        var isProfileUpdated = string.Equals(envelope.EventType, DomainEventTypes.StudioProfileUpdated, StringComparison.Ordinal);

        if (!isDatabaseRestored && !isStatusRefreshEvent && !isProfileUpdated)
        {
            return;
        }

        if (isProfileUpdated && HasUnsavedChanges)
        {
            return;
        }

        Action refreshAction = isDatabaseRestored || !HasUnsavedChanges
            ? LoadFromBackend
            : RefreshSystemStatusOnly;

        if (IsHandleCreated && InvokeRequired)
        {
            try
            {
                BeginInvoke(refreshAction);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            return;
        }

        refreshAction();
    }
}
