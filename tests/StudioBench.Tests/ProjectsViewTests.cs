using StudioBench.Contracts;
using StudioBench.Forms;
using StudioBench.Forms.Modals;
using StudioBench.Forms.Views;
using StudioBench.Models;
using StudioBench.Services;
using StudioBench.UI;
using Xunit;

namespace StudioBench.Tests;

public sealed class ProjectsViewTests
{
    [Fact]
    public void ProjectsView_FiltersActiveAndHasPendingDeliverables_AndSyncsDeliverableMutations()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var dashboardService = ws.CreateDashboardService();

        var client = clientService.CreateClient(new CreateClientRequest { FullName = "Studio Partner" }).Data!;

        // 1) Active InProgress without DueDate + incomplete deliverable -> included in HasPendingDeliverables.
        var undatedActive = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "Undated Active",
            Status = ProjectStatus.InProgress,
            AgreedRate = 12000m,
            MaxRevisions = 3,
            DueDate = null
        }).Data!;
        var undatedDeliverable = projectService.AddDeliverable(undatedActive.Id, "Wireframe Set").Data!;

        // 2) Active ForReview beyond 7-day horizon + incomplete deliverable -> included in HasPendingDeliverables.
        var farReview = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "Long Horizon Review",
            Status = ProjectStatus.ForReview,
            AgreedRate = 18000m,
            MaxRevisions = 2,
            DueDate = ws.DateProvider.Today.AddDays(25)
        }).Data!;
        var farDeliverable = projectService.AddDeliverable(farReview.Id, "Final Cuts").Data!;

        // 3) Active InProgress with completed deliverable only -> included in ActiveOnly, NOT HasPendingDeliverables.
        var completedDelivProject = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "Completed Items Only",
            Status = ProjectStatus.InProgress,
            AgreedRate = 5000m,
            MaxRevisions = 1
        }).Data!;
        var doneDeliv = projectService.AddDeliverable(completedDelivProject.Id, "Signed Brief").Data!;
        Assert.True(projectService.ToggleDeliverable(doneDeliv.Id, true).IsSuccess);

        // 4) Non-active Lead with incomplete deliverable -> NOT included in ActiveOnly or HasPendingDeliverables.
        var leadProject = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "Pitch Deck",
            Status = ProjectStatus.Lead
        }).Data!;
        Assert.True(projectService.AddDeliverable(leadProject.Id, "Moodboard").IsSuccess);

        using var projectsView = new ProjectsView(projectService, clientService, studioService, ws.EventBus);
        using var typography = new TypographyRegistry();
        projectsView.ApplyTheme(CodeAnastasyaPalette.CreateLight(), typography);

        Assert.Equal(4, projectsView.LoadedProjects.Count);

        projectsView.SetPresetFilter("ActiveOnly");
        Assert.Equal(3, projectsView.LoadedProjects.Count);

        projectsView.SetPresetFilter("HasPendingDeliverables");
        Assert.Equal(2, projectsView.LoadedProjects.Count);
        Assert.Contains(projectsView.LoadedProjects, p => p.Id == undatedActive.Id);
        Assert.Contains(projectsView.LoadedProjects, p => p.Id == farReview.Id);

        // Toggling and deleting deliverables invalidate cache cleanly and keep Dashboard/Projects synchronized.
        Assert.True(projectsView.SelectProjectByIdForTest(undatedActive.Id));
        Assert.True(projectsView.ToggleDeliverableForTest(undatedDeliverable.Id, true));
        Assert.Single(projectsView.LoadedProjects);
        Assert.Equal(farReview.Id, projectsView.LoadedProjects[0].Id);

        Assert.True(projectsView.SelectProjectByIdForTest(farReview.Id));
        Assert.True(projectsView.DeleteDeliverableForTest(farDeliverable.Id));
        Assert.Empty(projectsView.LoadedProjects);
        Assert.Equal(0, dashboardService.GetSummary().Data!.PendingDeliverablesCount);
    }

    [Fact]
    public void ProjectsView_RevisionLimitBadge_CrossViewSync_AndMainShellDrillDown_WorkEndToEnd()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var dashboardService = ws.CreateDashboardService();
        var bootstrapService = new AppBootstrapService(ws.RootDirectory, eventBus: ws.EventBus, isP2BBackendWired: true);

        var client = clientService.CreateClient(new CreateClientRequest { FullName = "Client Alpha" }).Data!;
        var project = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "Launch Campaign",
            Status = ProjectStatus.Lead,
            AgreedRate = 30000m,
            MaxRevisions = 1,
            DueDate = ws.DateProvider.Today.AddDays(2)
        }).Data!;
        Assert.True(projectService.AddDeliverable(project.Id, "Key Visual").IsSuccess);

        var prefsPath = Path.Combine(ws.RootDirectory, "ui-prefs.json");
        using var themeManager = new ThemeManager(
            new UiPrefsStore(prefsPath, ws.Logger),
            logger: ws.Logger,
            isHighContrastOverride: () => false,
            isOsLightThemeOverride: () => true,
            hookSystemEvents: false);

        using var shell = new MainShellForm(
            studioService,
            clientService,
            dashboardService,
            bootstrapService,
            ws.EventBus,
            ws.Logger,
            themeManager,
            Path.Combine(ws.RootDirectory, "assets"),
            projectService: projectService);

        // Transition Lead -> InProgress through ProjectsView and verify ClientsView + DashboardView update live.
        Assert.True(shell.TryNavigateTo("projects"));
        var projectsView = shell.ProjectsViewInstance;
        Assert.True(projectsView.SelectProjectByIdForTest(project.Id));
        Assert.True(projectsView.TransitionSelectedStatusForTest(ProjectStatus.InProgress));

        Assert.Equal(1, shell.ClientsViewInstance.LoadedClients.Single(c => c.Id == client.Id).ActiveProjectsCount);
        Assert.Equal(1, shell.DashboardViewInstance.CurrentSummary.ActiveProjectsCount);

        // Revisions: 0 / 1 -> 1 / 1 (within limit) -> 2 / 1 (! LIMIT EXCEEDED visible).
        Assert.False(projectsView.IsRevisionLimitBadgeVisibleForTest);
        Assert.True(projectsView.ClickLogRevisionForTest());
        Assert.Equal("1 / 1", projectsView.RevisionCounterTextForTest);
        Assert.False(projectsView.IsRevisionLimitBadgeVisibleForTest);

        Assert.True(projectsView.ClickLogRevisionForTest());
        Assert.Equal("2 / 1", projectsView.RevisionCounterTextForTest);
        Assert.True(projectsView.IsRevisionLimitBadgeVisibleForTest);

        // Theme + reduced-motion toggles work cleanly.
        projectsView.SetReducedMotion(true);
        themeManager.SetMode(ThemeMode.Dark);
        themeManager.SetMode(ThemeMode.Light);

        // Dashboard Pending Deliverables KPI drill-down activates HasPendingDeliverables on ProjectsView.
        Assert.True(shell.TryNavigateTo("dashboard"));
        shell.DashboardViewInstance.TriggerKpiDrillDownForTest("HasPendingDeliverables");
        Assert.Equal("projects", shell.ActiveViewKey);
        Assert.Equal("HasPendingDeliverables", projectsView.ActivePreset);
        Assert.Single(projectsView.LoadedProjects);
    }

    [Fact]
    public void ProjectEditorModal_ValidatesInputs_HandlesArchivedOwnClient_AndPreservesRecordOnDirtyClose()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var client = clientService.CreateClient(new CreateClientRequest { FullName = "Client Beta" }).Data!;

        using var typography = new TypographyRegistry();

        using (var createModal = new ProjectEditorModal(projectService, clientService, CodeAnastasyaPalette.CreateLight(), typography))
        {
            createModal.SetInputsForTest(client.Id, "X", agreedRate: "not-a-number", maxRevisions: "3", dueDate: "bad-date");
            Assert.False(createModal.TrySubmit());
            Assert.NotNull(createModal.GetFieldErrorForTest("agreedRate"));
            Assert.NotNull(createModal.GetFieldErrorForTest("dueDate"));

            createModal.SetInputsForTest(client.Id, "Original Project", "Branding", ProjectStatus.InProgress, "15000.50", "4", "2026-07-01");
            Assert.True(createModal.TrySubmit());
            Assert.NotNull(createModal.SavedProject);
        }

        var persisted = projectService.ListProjects().Data!.Single();
        Assert.True(clientService.ArchiveClient(client.Id).IsSuccess);

        using var editModal = new ProjectEditorModal(projectService, clientService, CodeAnastasyaPalette.CreateDark(), typography, persisted);
        ModalDialogHelper.ClampModalToWorkingArea(editModal, null, 480, 620);

        Assert.False(editModal.HasUnsavedChanges);
        editModal.SetInputsForTest(client.Id, "Unsaved Title Change", "Branding", ProjectStatus.InProgress, "15000.50", "4", "2026-07-01");
        Assert.True(editModal.HasUnsavedChanges);
        editModal.Close();

        var reloaded = projectService.GetProjectById(persisted.Id).Data!;
        Assert.Equal("Original Project", reloaded.Title);

        // Retaining its own archived client on save remains allowed per Stage 1/2 validation rules.
        using var saveArchivedOwnModal = new ProjectEditorModal(projectService, clientService, CodeAnastasyaPalette.CreateLight(), typography, reloaded);
        saveArchivedOwnModal.SetInputsForTest(client.Id, "Updated Archived Client Project", "Branding", ProjectStatus.InProgress, "15000.50", "4", "2026-07-01");
        Assert.True(saveArchivedOwnModal.TrySubmit());
        Assert.Equal("Updated Archived Client Project", projectService.GetProjectById(persisted.Id).Data!.Title);
    }
}
