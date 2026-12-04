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
}
