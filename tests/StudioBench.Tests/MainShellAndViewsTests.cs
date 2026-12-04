using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using StudioBench.Contracts;
using StudioBench.Forms;
using StudioBench.Forms.Modals;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.UI;
using Xunit;

namespace StudioBench.Tests;

public sealed class MainShellAndViewsTests
{
    [Fact]
    public void MainShellForm_CollapsesSidebarBelow1024_RoutesShortcuts_AndEnforcesDirtyFormGuard()
    {
        using var workspace = new TestWorkspace();
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var prefsPath = Path.Combine(workspace.RootDirectory, "ui-prefs.json");
        var assetsDir = Path.Combine(workspace.RootDirectory, "assets");
        var promptChoice = DialogResult.Cancel;

        using var themeManager = new ThemeManager(
            new UiPrefsStore(prefsPath, workspace.Logger),
            logger: workspace.Logger,
            isHighContrastOverride: () => false,
            isOsLightThemeOverride: () => true,
            hookSystemEvents: false);

        var bootstrapService = new AppBootstrapService(
            localDataDirectory: workspace.RootDirectory,
            eventBus: workspace.EventBus,
            isP2BBackendWired: true);

        using var shell = new MainShellForm(
            workspace.CreateStudioService(),
            workspace.CreateClientService(),
            workspace.CreateDashboardService(),
            bootstrapService,
            workspace.EventBus,
            workspace.Logger,
            themeManager,
            assetsDir,
            dirtyPromptOverride: () => promptChoice);

        Assert.True(bootstrapService.GetRuntimeInfo().Data!.IsP2BBackendWired);
        Assert.Equal("dashboard", shell.ActiveViewKey);

        shell.ClientSize = new Size(1280, 720);
        if (shell.ClientSize.Width >= MainShellForm.CompactBreakpointWidth)
        {
            Assert.False(shell.IsSidebarCompact);
            Assert.Equal(MainShellForm.ExpandedSidebarWidth, shell.SidebarWidth);
        }

        shell.ClientSize = new Size(900, 560);
        Assert.True(shell.IsSidebarCompact);
        Assert.InRange(shell.SidebarWidth, 56, 64);

        // Navigate across views and verify dirty-form guard blocks/saves/discards cleanly.
        Assert.True(shell.TryNavigateTo("settings"));
        Assert.Equal("settings", shell.ActiveViewKey);
        Assert.True(shell.SettingsViewInstance.MeasureWidth <= 672);

        shell.SettingsViewInstance.SetProfileInputsForTest("Kamunggay Studio", "Reenznly", "₱");
        Assert.True(shell.SettingsViewInstance.HasUnsavedChanges);

        promptChoice = DialogResult.Cancel;
        Assert.False(shell.TryNavigateTo("clients"));
        Assert.Equal("settings", shell.ActiveViewKey);

        promptChoice = DialogResult.No; // Discard
        Assert.True(shell.TryNavigateTo("clients"));
        Assert.Equal("clients", shell.ActiveViewKey);
        Assert.False(shell.SettingsViewInstance.HasUnsavedChanges);

        // Save via dirty prompt -> persists to SQLite & refreshes studio identity header.
        Assert.True(shell.TryNavigateTo("settings"));
        shell.SettingsViewInstance.SetProfileInputsForTest("Anastasya Atelier", "Reenznly", "₱");
        promptChoice = DialogResult.Yes; // Save
        Assert.True(shell.TryNavigateTo("dashboard"));
        Assert.Equal("anastasya atelier", shell.StudioHeaderTitle);
    }

    [Fact]
    public void SettingsView_ImportsAndClearsLogo_ToleratesCorruptFiles_Handles409CurrencyLock_AndExportsBackup()
    {
        using var workspace = new TestWorkspace();
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var prefsPath = Path.Combine(workspace.RootDirectory, "ui-prefs.json");
        var assetsDir = Path.Combine(workspace.RootDirectory, "assets");
        var sourcePng = Path.Combine(workspace.RootDirectory, "external-logo.png");
        CreateSamplePng(sourcePng);

        using var themeManager = new ThemeManager(
            new UiPrefsStore(prefsPath, workspace.Logger),
            logger: workspace.Logger,
            isHighContrastOverride: () => false,
            isOsLightThemeOverride: () => true,
            hookSystemEvents: false);

        var studioService = workspace.CreateStudioService();
        var bootstrapService = new AppBootstrapService(workspace.RootDirectory, eventBus: workspace.EventBus, isP2BBackendWired: true);

        using var shell = new MainShellForm(
            studioService,
            workspace.CreateClientService(),
            workspace.CreateDashboardService(),
            bootstrapService,
            workspace.EventBus,
            workspace.Logger,
            themeManager,
            assetsDir);

        var settings = shell.SettingsViewInstance;

        // Import PNG logo -> copies into assets/, tolerates deleting source file, saves path.
        var importedPath = settings.ImportLogoFile(sourcePng);
        Assert.NotNull(importedPath);
        Assert.StartsWith(assetsDir, importedPath!, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(importedPath));
        Assert.True(settings.HasLoadedLogoBitmap);

        File.Delete(sourcePng);
        settings.SetProfileInputsForTest("Northwind Creative", "Sam", "₱");
        Assert.True(settings.TrySaveChanges());
        Assert.Equal(importedPath, studioService.GetProfile().Data!.LogoPath);

        // Clear Logo resets LogoPath = null cleanly.
        settings.ClearLogo();
        Assert.Null(settings.StagedLogoPath);
        Assert.False(settings.HasLoadedLogoBitmap);
        Assert.True(settings.TrySaveChanges());
        Assert.Null(studioService.GetProfile().Data!.LogoPath);

        // Corrupt image file degrades gracefully without crashing.
        var badImage = Path.Combine(workspace.RootDirectory, "corrupt.png");
        File.WriteAllText(badImage, "not a png");
        Assert.Null(settings.ImportLogoFile(badImage));
        Assert.False(settings.HasLoadedLogoBitmap);

        // Lock workspace currency via a Project row -> editing currencySymbol surfaces 409 inline error.
        SeedProjectRow(workspace.ConnectionFactory, "Branding Project", workspace.DateProvider.Today.AddDays(3));
        settings.SetProfileInputsForTest("Northwind Creative", "Sam", "USD");
        Assert.False(settings.TrySaveChanges());
        Assert.NotNull(settings.CurrencyErrorMessage);

        // Live DB backup path is blocked; valid external backup path succeeds.
        var liveFail = settings.ExecuteBackupForTest(workspace.DatabasePath);
        Assert.False(liveFail.IsSuccess);

        var validBackup = Path.Combine(workspace.RootDirectory, "backup-copy.db");
        var backupOk = settings.ExecuteBackupForTest(validBackup);
        Assert.True(backupOk.IsSuccess);
        Assert.True(File.Exists(validBackup));
        Assert.True(backupOk.Data!.BytesWritten > 0);
    }

    [Fact]
    public void ClientsViewAndEditorModal_SupportsCrudSearchArchiveUnarchiveAndInlineValidation()
    {
        using var workspace = new TestWorkspace();
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var clientService = workspace.CreateClientService();
        var theme = CodeAnastasyaPalette.CreateLight();
        using var typography = new TypographyRegistry();

        using var clientsView = new StudioBench.Forms.Views.ClientsView(clientService, workspace.EventBus);
        clientsView.ApplyTheme(theme, typography);

        // Validation errors inside ClientEditorModal render inline without crashing.
        using (var modal = new ClientEditorModal(clientService, theme, typography))
        {
            modal.SetInputsForTest("A", null, "bad-email");
            Assert.False(modal.TrySubmit());
            Assert.NotNull(modal.GetFieldErrorForTest("fullName"));
            Assert.NotNull(modal.GetFieldErrorForTest("email"));

            modal.SetInputsForTest("Elena Reyes", "Atelier Manila", "elena@atelier.ph", "+63 917 000 0000");
            Assert.True(modal.TrySubmit());
            Assert.NotNull(modal.SavedClient);
        }

        // EventBus refreshed the ClientsView list automatically.
        Assert.Single(clientsView.LoadedClients);
        var createdId = clientsView.LoadedClients[0].Id;

        Assert.True(clientsView.ToggleArchiveClientByIdForTest(createdId));
        Assert.Empty(clientsView.LoadedClients);

        clientsView.SetSearchForTest("elena", includeArchived: true);
        Assert.Single(clientsView.LoadedClients);
        Assert.True(clientsView.LoadedClients[0].IsArchived);

        Assert.True(clientsView.ToggleArchiveClientByIdForTest(createdId));
        clientsView.SetSearchForTest(string.Empty, includeArchived: false);
        Assert.Single(clientsView.LoadedClients);
        Assert.False(clientsView.LoadedClients[0].IsArchived);
    }

    [Fact]
    public void DashboardView_RendersZeroStateAndSummary_ReflowsBelow960_AndRoutesDrillDownPresets()
    {
        using var workspace = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var prefsPath = Path.Combine(workspace.RootDirectory, "ui-prefs.json");
        using var themeManager = new ThemeManager(
            new UiPrefsStore(prefsPath, workspace.Logger),
            logger: workspace.Logger,
            isHighContrastOverride: () => false,
            isOsLightThemeOverride: () => true,
            hookSystemEvents: false);

        var studioService = workspace.CreateStudioService();
        var clientService = workspace.CreateClientService();
        var dashboardService = workspace.CreateDashboardService();
        var projectService = workspace.CreateProjectService();
        var invoiceService = workspace.CreateInvoiceService();
        var pdfExportService = workspace.CreatePdfExportService();
        var bootstrapService = new AppBootstrapService(workspace.RootDirectory, eventBus: workspace.EventBus, isP2BBackendWired: true);

        using var shell = new MainShellForm(
            studioService,
            clientService,
            dashboardService,
            bootstrapService,
            workspace.EventBus,
            workspace.Logger,
            themeManager,
            Path.Combine(workspace.RootDirectory, "assets"),
            projectService: projectService,
            invoiceService: invoiceService,
            pdfExportService: pdfExportService,
            dateProvider: workspace.DateProvider);

        var dashboard = shell.DashboardViewInstance;
        Assert.Equal(0, dashboard.CurrentSummary.ActiveProjectsCount);
        Assert.Equal("₱0.00", dashboard.UnpaidStatText);

        using var responsiveHost = new Panel { Size = new Size(1040, 600) };
        using var hostedDashboard = new StudioBench.Forms.Views.DashboardView(dashboardService, studioService, workspace.EventBus);
        responsiveHost.Controls.Add(hostedDashboard);
        responsiveHost.PerformLayout();
        Assert.False(hostedDashboard.IsCompactKpiGrid);

        responsiveHost.Size = new Size(880, 600);
        responsiveHost.PerformLayout();
        Assert.True(hostedDashboard.IsCompactKpiGrid);

        dashboard.TriggerKpiDrillDownForTest("ActiveOnly");
        Assert.Equal("projects", shell.ActiveViewKey);
        Assert.Equal("ActiveOnly", shell.ProjectsViewInstance.ActivePreset);

        shell.TryNavigateTo("dashboard");
        dashboard.TriggerKpiDrillDownForTest("OverdueOnly");
        Assert.Equal("invoices", shell.ActiveViewKey);
        Assert.Equal("OverdueOnly", shell.InvoicesViewInstance.ActivePreset);
    }

    private static void CreateSamplePng(string path)
    {
        using var bmp = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Black);
        }
        bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    private static void SeedProjectRow(StudioBench.Data.SqliteConnectionFactory factory, string title, DateOnly dueDate)
    {
        using var conn = factory.OpenConnection();
        using var tx = conn.BeginTransaction();

        using var clientCmd = conn.CreateCommand();
        clientCmd.Transaction = tx;
        clientCmd.CommandText = """
            INSERT INTO Clients (FullName, CompanyName, Email, Phone, Notes, IsArchived, CreatedAt)
            VALUES ('Client Seed', '', '', '', '', 0, '2026-06-01T00:00:00Z');
            SELECT last_insert_rowid();
            """;
        var clientId = Convert.ToInt32(clientCmd.ExecuteScalar());

        using var projCmd = conn.CreateCommand();
        projCmd.Transaction = tx;
        projCmd.CommandText = """
            INSERT INTO Projects (ClientId, Title, Category, Status, AgreedRate, RevisionsUsed, MaxRevisions, DueDate, CreatedAt)
            VALUES ($clientId, $title, 'Identity', 'InProgress', 1500000, 0, 3, $dueDate, '2026-06-01T00:00:00Z');
            """;
        projCmd.Parameters.AddWithValue("$clientId", clientId);
        projCmd.Parameters.AddWithValue("$title", title);
        projCmd.Parameters.AddWithValue("$dueDate", dueDate.ToString("yyyy-MM-dd"));
        projCmd.ExecuteNonQuery();

        tx.Commit();
    }
}
