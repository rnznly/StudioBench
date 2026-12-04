using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using StudioBench.Contracts;
using StudioBench.Forms;
using StudioBench.Forms.Modals;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.UI;
using Xunit;

namespace StudioBench.Tests;

public sealed class Phase2QaAuditTests
{
    [Fact]
    public void ModalDialogHelper_ShowWithBackdrop_OpensModalAndDirtyPromptOnVisibleOwner_WithoutThrowing()
    {
        using var workspace = new TestWorkspace();
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var prefsPath = Path.Combine(workspace.RootDirectory, "ui-prefs.json");
        using var themeManager = new ThemeManager(
            new UiPrefsStore(prefsPath, workspace.Logger),
            logger: workspace.Logger,
            isHighContrastOverride: () => false,
            isOsLightThemeOverride: () => true,
            hookSystemEvents: false);

        var bootstrap = new AppBootstrapService(workspace.RootDirectory, eventBus: workspace.EventBus, isP2BBackendWired: true);
        using var shell = new MainShellForm(
            workspace.CreateStudioService(),
            workspace.CreateClientService(),
            workspace.CreateDashboardService(),
            bootstrap,
            workspace.EventBus,
            workspace.Logger,
            themeManager,
            Path.Combine(workspace.RootDirectory, "assets"));

        Exception? threadException = null;
        DialogResult modalResult = DialogResult.None;
        DialogResult promptResult = DialogResult.None;

        shell.Shown += (_, _) =>
        {
            try
            {
                shell.TryNavigateTo("clients");

                using var clientModal = new ClientEditorModal(
                    workspace.CreateClientService(),
                    themeManager.CurrentPalette,
                    themeManager.Typography);
                ModalDialogHelper.ClampModalToWorkingArea(clientModal, shell, 460, 520);

                clientModal.Shown += (_, _) =>
                {
                    clientModal.BeginInvoke(() =>
                    {
                        clientModal.SetInputsForTest("Audit Client", "Audit Studio", "audit@example.com");
                        Assert.True(clientModal.TrySubmit());
                    });
                };

                modalResult = ModalDialogHelper.ShowWithBackdrop(clientModal, shell);

                using var prompt = new DirtyChangesPrompt(themeManager.CurrentPalette, themeManager.Typography);
                ModalDialogHelper.ClampModalToWorkingArea(prompt, shell, 412, 206);
                prompt.Shown += (_, _) => prompt.BeginInvoke(() =>
                {
                    prompt.DialogResult = DialogResult.No;
                    prompt.Close();
                });
                promptResult = ModalDialogHelper.ShowWithBackdrop(prompt, shell);
            }
            catch (Exception ex)
            {
                threadException = ex;
            }
            finally
            {
                shell.Close();
            }
        };

        Application.Run(shell);

        Assert.Null(threadException);
        Assert.Equal(DialogResult.OK, modalResult);
        Assert.Equal(DialogResult.No, promptResult);
        Assert.Single(workspace.CreateClientService().ListClients().Data!);
    }

    [Fact]
    public void MainShellForm_AtMinimumHeight440_UsesScrollableNavHostSupportsTabStopAndShowsAccurateCompactLabels()
    {
        using var workspace = new TestWorkspace();
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var prefsPath = Path.Combine(workspace.RootDirectory, "ui-prefs.json");
        var isHighContrast = false;
        var isOsLight = true;

        using var themeManager = new ThemeManager(
            new UiPrefsStore(prefsPath, workspace.Logger),
            logger: workspace.Logger,
            isHighContrastOverride: () => isHighContrast,
            isOsLightThemeOverride: () => isOsLight,
            hookSystemEvents: false);

        using var shell = new MainShellForm(
            workspace.CreateStudioService(),
            workspace.CreateClientService(),
            workspace.CreateDashboardService(),
            new AppBootstrapService(workspace.RootDirectory, eventBus: workspace.EventBus, isP2BBackendWired: true),
            workspace.EventBus,
            workspace.Logger,
            themeManager,
            Path.Combine(workspace.RootDirectory, "assets"));

        shell.Size = new Size(800, 440);
        Assert.True(shell.IsSidebarCompact);
        Assert.Equal("SYS", shell.ThemeCycleButtonTextForTest);
        Assert.True(shell.IsNavInsideScrollableHostForTest());
        Assert.False(shell.DoesFooterOverlapLastNavForTest());

        foreach (var nav in shell.NavControlsForTest)
        {
            Assert.True(nav.TabStop);
        }

        isHighContrast = true;
        themeManager.RefreshSystemPreference();
        Assert.Equal("HC", shell.ThemeCycleButtonTextForTest);
    }

    [Fact]
    public void MonochromeInputField_ReservesErrorIconGutter_AndClearsErrorsCleanly()
    {
        using var field = new MonochromeInputField { FieldLabel = "Email", Width = 300 };
        using var typography = new TypographyRegistry();
        using var errorProvider = new MonochromeErrorProvider();
        errorProvider.ApplyTheme(CodeAnastasyaPalette.CreateLight());

        field.AttachErrorProvider(errorProvider);
        field.ApplyTheme(CodeAnastasyaPalette.CreateLight(), typography);

        Assert.True(field.Padding.Right >= 20);
        var baselineHeight = field.Height;

        field.SetError("Invalid email format.");
        Assert.True(field.HasError);
        Assert.True(field.Height > baselineHeight);

        field.ClearError();
        Assert.False(field.HasError);
        Assert.Equal(baselineHeight, field.Height);
    }

    [Fact]
    public void CleanLaunchParity_MeetsColdInitAndWarmSwitchNfrs_AndDisposesListenersCleanly()
    {
        using var workspace = new TestWorkspace();
        var sw = Stopwatch.StartNew();

        var init = workspace.DatabaseInitializer.Initialize();
        sw.Stop();

        Assert.True(init.IsSuccess);
        Assert.NotNull(init.Data);
        Assert.Equal(8, init.Data!.TableCount);
        Assert.Equal(1, init.Data.SchemaVersion);
        Assert.True(init.Data.ForeignKeysEnabled);
        Assert.True(init.Data.IsFirstLaunch);
        Assert.True(sw.ElapsedMilliseconds < 1500, $"Cold init took {sw.ElapsedMilliseconds}ms");

        var bootstrap = new AppBootstrapService(
            localDataDirectory: workspace.RootDirectory,
            eventBus: workspace.EventBus,
            isP2BBackendWired: true);
        var info = bootstrap.GetRuntimeInfo();
        Assert.True(info.IsSuccess);
        Assert.Equal("1.0.3-stage1", info.Data!.ContractVersion);
        Assert.True(info.Data.SchemaSqlPresent);
        Assert.True(info.Data.FontsDirectoryReady);
        Assert.True(info.Data.IsP2BBackendWired);

        var prefsPath = Path.Combine(workspace.RootDirectory, "ui-prefs.json");
        var themeManager = new ThemeManager(
            new UiPrefsStore(prefsPath, workspace.Logger),
            logger: workspace.Logger,
            isHighContrastOverride: () => false,
            isOsLightThemeOverride: () => true,
            hookSystemEvents: false);

        var shell = new MainShellForm(
            workspace.CreateStudioService(),
            workspace.CreateClientService(),
            workspace.CreateDashboardService(),
            bootstrap,
            workspace.EventBus,
            workspace.Logger,
            themeManager,
            Path.Combine(workspace.RootDirectory, "assets"));

        var navSw = Stopwatch.StartNew();
        Assert.True(shell.TryNavigateTo("clients"));
        Assert.True(shell.TryNavigateTo("settings"));
        Assert.True(shell.TryNavigateTo("projects"));
        Assert.True(shell.TryNavigateTo("invoices"));
        Assert.True(shell.TryNavigateTo("dashboard"));
        navSw.Stop();
        Assert.True(navSw.ElapsedMilliseconds < 500, $"Warm route switching took {navSw.ElapsedMilliseconds}ms");

        shell.Dispose();

        // Raising domain/theme events after disposal must not throw or leak callbacks.
        themeManager.SetMode(ThemeMode.Dark);
        workspace.EventBus.Publish(new DomainEventEnvelope
        {
            EventType = DomainEventTypes.StudioProfileUpdated,
            Source = DomainEventSources.StudioService,
            OccurredAt = workspace.DateProvider.UtcNow,
            Payload = new Dictionary<string, object?> { ["studioName"] = "After Dispose" }
        });

        themeManager.Dispose();
    }

    [Fact]
    public void PopulatedDashboardView_FormatsLockedCurrencyUnpaidTotals_DisplaysOverdueAlert_AndRendersRows()
    {
        using var workspace = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = workspace.CreateStudioService();
        Assert.True(studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Gate B Studio",
            OwnerName = "Efren",
            CurrencySymbol = "€"
        }).IsSuccess);

        SeedPopulatedDashboardData(workspace.ConnectionFactory, workspace.DateProvider.Today);

        using var dashboard = new StudioBench.Forms.Views.DashboardView(
            workspace.CreateDashboardService(),
            studioService,
            workspace.EventBus);
        using var typography = new TypographyRegistry();
        dashboard.SetReducedMotion(true);
        dashboard.ApplyTheme(CodeAnastasyaPalette.CreateDark(), typography);
        dashboard.RefreshData();

        Assert.Equal(2, dashboard.CurrentSummary.ActiveProjectsCount);
        Assert.Equal(1, dashboard.CurrentSummary.PendingDeliverablesCount);
        Assert.Equal(250.50m, dashboard.CurrentSummary.TotalUnpaidAmount);
        Assert.Equal(1, dashboard.CurrentSummary.OverdueInvoicesCount);
        Assert.Equal("€250.50", dashboard.UnpaidStatText);
        Assert.True(dashboard.IsOverdueCriticalAlertActiveForTest);
        Assert.Equal(1, dashboard.DeadlinesRowCountForTest);
        Assert.Equal(1, dashboard.OverdueRowCountForTest);
    }

    [Fact]
    public void MainShellForm_LiveProfileUpdate_ReloadsStudioLogoBitmap_AndDegradesSafelyWhenDeleted()
    {
        using var workspace = new TestWorkspace();
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var assetsDir = Path.Combine(workspace.RootDirectory, "assets");
        var sourcePng = Path.Combine(workspace.RootDirectory, "studio-mark.png");
        CreateSamplePng(sourcePng);

        using var themeManager = new ThemeManager(
            new UiPrefsStore(Path.Combine(workspace.RootDirectory, "ui-prefs.json"), workspace.Logger),
            logger: workspace.Logger,
            isHighContrastOverride: () => false,
            isOsLightThemeOverride: () => true,
            hookSystemEvents: false);

        using var shell = new MainShellForm(
            workspace.CreateStudioService(),
            workspace.CreateClientService(),
            workspace.CreateDashboardService(),
            new AppBootstrapService(workspace.RootDirectory, eventBus: workspace.EventBus, isP2BBackendWired: true),
            workspace.EventBus,
            workspace.Logger,
            themeManager,
            assetsDir);

        Assert.False(shell.HasLoadedStudioLogoForTest);

        var copiedPath = shell.SettingsViewInstance.ImportLogoFile(sourcePng);
        Assert.NotNull(copiedPath);
        shell.SettingsViewInstance.SetProfileInputsForTest("Kamunggay Design", "Reenznly", "₱");
        Assert.True(shell.SettingsViewInstance.TrySaveChanges());

        Assert.Equal("kamunggay design", shell.StudioHeaderTitle);
        Assert.True(shell.HasLoadedStudioLogoForTest);

        // Removing the imported asset externally must degrade cleanly to monogram fallback without crashing.
        File.Delete(copiedPath!);
        workspace.EventBus.Publish(new DomainEventEnvelope
        {
            EventType = DomainEventTypes.StudioProfileUpdated,
            Source = DomainEventSources.StudioService,
            OccurredAt = workspace.DateProvider.UtcNow,
            Payload = new Dictionary<string, object?> { ["studioName"] = "Kamunggay Design" }
        });

        Assert.False(shell.HasLoadedStudioLogoForTest);
    }

    [Fact]
    public void ClientEditorModal_DirtyCancellation_PreservesPersistedRecord_AndClampsToWorkingArea()
    {
        using var workspace = new TestWorkspace();
        Assert.True(workspace.DatabaseInitializer.Initialize().IsSuccess);

        var clientService = workspace.CreateClientService();
        var created = clientService.CreateClient(new CreateClientRequest
        {
            FullName = "Original Client",
            CompanyName = "Original Co",
            Email = "orig@example.com"
        });
        Assert.True(created.IsSuccess);

        using var typography = new TypographyRegistry();
        using var modal = new ClientEditorModal(
            clientService,
            CodeAnastasyaPalette.CreateLight(),
            typography,
            created.Data);
        ModalDialogHelper.ClampModalToWorkingArea(modal, null, 460, 520);

        var workingArea = Screen.FromControl(modal).WorkingArea;
        Assert.True(modal.Width <= Math.Max(320, workingArea.Width - 64));
        Assert.True(modal.Height <= Math.Max(260, workingArea.Height - 64));
        Assert.False(modal.HasUnsavedChanges);

        modal.SetInputsForTest("Modified Unsaved Name", "Modified Co", "orig@example.com");
        Assert.True(modal.HasUnsavedChanges);
        modal.Close();

        var reloaded = clientService.ListClients().Data!.Single(c => c.Id == created.Data!.Id);
        Assert.Equal("Original Client", reloaded.FullName);
        Assert.Equal("Original Co", reloaded.CompanyName);
    }

    private static void CreateSamplePng(string path)
    {
        using var bmp = new Bitmap(12, 12);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Black);
        }
        bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
    }

    private static void SeedPopulatedDashboardData(StudioBench.Data.SqliteConnectionFactory factory, DateOnly today)
    {
        using var conn = factory.OpenConnection();
        using var tx = conn.BeginTransaction();

        using var cCmd = conn.CreateCommand();
        cCmd.Transaction = tx;
        cCmd.CommandText = """
            INSERT INTO Clients (FullName, CompanyName, Email, Phone, Notes, IsArchived, CreatedAt)
            VALUES ('Studio Client', 'Acme Ltd', 'acme@example.com', '', '', 0, '2026-06-01T00:00:00Z');
            SELECT last_insert_rowid();
            """;
        var clientId = Convert.ToInt32(cCmd.ExecuteScalar());

        using var p1 = conn.CreateCommand();
        p1.Transaction = tx;
        p1.CommandText = """
            INSERT INTO Projects (ClientId, Title, Category, Status, AgreedRate, RevisionsUsed, MaxRevisions, DueDate, CreatedAt)
            VALUES ($cid, 'Brand System', 'Identity', 'InProgress', 100000, 0, 3, $due, '2026-06-01T00:00:00Z');
            SELECT last_insert_rowid();
            """;
        p1.Parameters.AddWithValue("$cid", clientId);
        p1.Parameters.AddWithValue("$due", today.AddDays(3).ToString("yyyy-MM-dd"));
        var project1Id = Convert.ToInt32(p1.ExecuteScalar());

        using var p2 = conn.CreateCommand();
        p2.Transaction = tx;
        p2.CommandText = """
            INSERT INTO Projects (ClientId, Title, Category, Status, AgreedRate, RevisionsUsed, MaxRevisions, DueDate, CreatedAt)
            VALUES ($cid, 'Deck Review', 'Design', 'ForReview', 50000, 1, 3, $due, '2026-06-01T00:00:00Z');
            """;
        p2.Parameters.AddWithValue("$cid", clientId);
        p2.Parameters.AddWithValue("$due", today.AddDays(14).ToString("yyyy-MM-dd"));
        p2.ExecuteNonQuery();

        using var d1 = conn.CreateCommand();
        d1.Transaction = tx;
        d1.CommandText = """
            INSERT INTO Deliverables (ProjectId, Title, IsCompleted)
            VALUES ($pid, 'Logo SVG Pack', 0);
            """;
        d1.Parameters.AddWithValue("$pid", project1Id);
        d1.ExecuteNonQuery();

        using var inv = conn.CreateCommand();
        inv.Transaction = tx;
        inv.CommandText = """
            INSERT INTO Invoices (
                InvoiceNumber, ClientId, ProjectId, IssueDate, DueDate, Status, CurrencySymbol,
                TotalAmount, IssuedPresentationJson, LastOverdueAlertDate
            ) VALUES (
                'INV-2026-001', $cid, $pid, $issue, $due, 'Overdue', '€',
                25050, '{"studioName":"Gate B Studio"}', NULL
            );
            """;
        inv.Parameters.AddWithValue("$cid", clientId);
        inv.Parameters.AddWithValue("$pid", project1Id);
        inv.Parameters.AddWithValue("$issue", today.AddDays(-14).ToString("yyyy-MM-dd"));
        inv.Parameters.AddWithValue("$due", today.AddDays(-1).ToString("yyyy-MM-dd"));
        inv.ExecuteNonQuery();

        tx.Commit();
    }
}
