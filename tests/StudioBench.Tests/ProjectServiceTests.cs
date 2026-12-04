using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.Services.Validation;
using Xunit;

namespace StudioBench.Tests;

public sealed class ProjectServiceTests
{
    [Fact]
    public void CreateAndUpdateProject_ValidatesFields_ArchivedClientRules_AndCurrencyLock()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var studioService = ws.CreateStudioService();
        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();

        var activeClient = clientService.CreateClient(new CreateClientRequest { FullName = "Active Studio Client" }).Data!;
        var archivedClient = clientService.CreateClient(new CreateClientRequest { FullName = "Archived Client" }).Data!;
        Assert.True(clientService.ArchiveClient(archivedClient.Id).IsSuccess);

        // Field validations reject bad title, sub-cent rate, out-of-range maxRevisions, and missing clientId.
        var bad = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = 0,
            Title = " AB ",
            Category = new string('x', 61),
            AgreedRate = 10.125m,
            MaxRevisions = 100
        });
        Assert.False(bad.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, bad.Error!.ErrorCode);
        Assert.Contains(bad.Error.FieldErrors!, e => e.Field == "clientId");
        Assert.Contains(bad.Error.FieldErrors!, e => e.Field == "title");
        Assert.Contains(bad.Error.FieldErrors!, e => e.Field == "category");
        Assert.Contains(bad.Error.FieldErrors!, e => e.Field == "agreedRate");
        Assert.Contains(bad.Error.FieldErrors!, e => e.Field == "maxRevisions");

        // Reject creating project for unknown client (404) or archived client (409).
        var missingClient = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = 99999,
            Title = "Ghost Project"
        });
        Assert.Equal(ErrorCodes.NotFound, missingClient.Error!.ErrorCode);

        var archivedCreate = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = archivedClient.Id,
            Title = "Blocked Project"
        });
        Assert.Equal(ErrorCodes.InvalidStateTransition, archivedCreate.Error!.ErrorCode);

        // Valid create trims strings, sets currency lock, and emits project.record.created.
        ws.PublishedEvents.Clear();
        var created = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = activeClient.Id,
            Title = "  Website Redesign  ",
            Category = "   ",
            Status = ProjectStatus.InProgress,
            AgreedRate = 25000.50m,
            MaxRevisions = 3,
            DueDate = new DateOnly(2026, 6, 20)
        });
        Assert.True(created.IsSuccess);
        Assert.Equal("Website Redesign", created.Data!.Title);
        Assert.Null(created.Data.Category);
        Assert.Single(ws.PublishedEvents);
        Assert.Equal(DomainEventTypes.ProjectRecordCreated, ws.PublishedEvents[0].EventType);

        // Creating a project locks StudioProfile currency via SQLite trigger TR_Projects_LockCurrency.
        var currencySwapBlocked = studioService.UpdateProfile(new UpdateStudioProfileRequest
        {
            StudioName = "Studio Name",
            OwnerName = "Owner Name",
            CurrencySymbol = "$"
        });
        Assert.False(currencySwapBlocked.IsSuccess);
        Assert.Equal(ErrorCodes.InvalidStateTransition, currencySwapBlocked.Error!.ErrorCode);

        // Reassigning project to a different archived client is blocked (409).
        var reassignArchived = projectService.UpdateProject(created.Data.Id, new CreateProjectRequest
        {
            ClientId = archivedClient.Id,
            Title = "Reassigned",
            Status = ProjectStatus.InProgress,
            AgreedRate = 25000.50m,
            MaxRevisions = 3
        });
        Assert.Equal(ErrorCodes.InvalidStateTransition, reassignArchived.Error!.ErrorCode);

        // Archive the owning client AFTER project creation: editing that project while keeping its own ClientId remains allowed!
        Assert.True(clientService.ArchiveClient(activeClient.Id).IsSuccess);
        var editOwnArchivedClient = projectService.UpdateProject(created.Data.Id, new CreateProjectRequest
        {
            ClientId = activeClient.Id,
            Title = "Website Redesign v2",
            Category = "Web",
            Status = ProjectStatus.InProgress,
            AgreedRate = 28000m,
            MaxRevisions = 4
        });
        Assert.True(editOwnArchivedClient.IsSuccess);
        Assert.Equal("Website Redesign v2", editOwnArchivedClient.Data!.Title);
        Assert.Equal(28000m, editOwnArchivedClient.Data.AgreedRate);
    }

    [Theory]
    [InlineData(ProjectStatus.Lead, ProjectStatus.InProgress, true)]
    [InlineData(ProjectStatus.Lead, ProjectStatus.Archived, true)]
    [InlineData(ProjectStatus.Lead, ProjectStatus.Completed, false)]
    [InlineData(ProjectStatus.Lead, ProjectStatus.Lead, false)]
    [InlineData(ProjectStatus.InProgress, ProjectStatus.ForReview, true)]
    [InlineData(ProjectStatus.InProgress, ProjectStatus.Completed, true)]
    [InlineData(ProjectStatus.InProgress, ProjectStatus.Archived, true)]
    [InlineData(ProjectStatus.InProgress, ProjectStatus.Lead, false)]
    [InlineData(ProjectStatus.ForReview, ProjectStatus.InProgress, true)]
    [InlineData(ProjectStatus.ForReview, ProjectStatus.Completed, true)]
    [InlineData(ProjectStatus.ForReview, ProjectStatus.Archived, true)]
    [InlineData(ProjectStatus.ForReview, ProjectStatus.Lead, false)]
    [InlineData(ProjectStatus.Completed, ProjectStatus.InProgress, true)]
    [InlineData(ProjectStatus.Completed, ProjectStatus.Archived, true)]
    [InlineData(ProjectStatus.Completed, ProjectStatus.ForReview, false)]
    [InlineData(ProjectStatus.Archived, ProjectStatus.Lead, true)]
    [InlineData(ProjectStatus.Archived, ProjectStatus.InProgress, true)]
    [InlineData(ProjectStatus.Archived, ProjectStatus.Completed, false)]
    public void ProjectStatusTransitionMatrix_EnforcesCanonicalStage2Rules(
        ProjectStatus from,
        ProjectStatus to,
        bool expectedAllowed)
    {
        Assert.Equal(expectedAllowed, ProjectValidators.IsTransitionAllowed(from, to));
    }

    [Fact]
    public void UpdateProjectStatus_LogRevision_AndDeliverables_EnforceStateAndFifoEvents()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var clientService = ws.CreateClientService();
        var projectService = ws.CreateProjectService();
        var dashboardService = ws.CreateDashboardService();

        var client = clientService.CreateClient(new CreateClientRequest { FullName = "Jane Client" }).Data!;
        var project = projectService.CreateProject(new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "Editorial Layout",
            Status = ProjectStatus.Lead,
            AgreedRate = 15000m,
            MaxRevisions = 1,
            DueDate = new DateOnly(2026, 6, 18)
        }).Data!;

        // Disallowed transition Lead -> Completed returns 409; valid Lead -> InProgress emits project.status.changed.
        var badTransition = projectService.UpdateProjectStatus(project.Id, ProjectStatus.Completed);
        Assert.Equal(ErrorCodes.InvalidStateTransition, badTransition.Error!.ErrorCode);

        ws.PublishedEvents.Clear();
        var activeProject = projectService.UpdateProjectStatus(project.Id, ProjectStatus.InProgress);
        Assert.True(activeProject.IsSuccess);
        Assert.Single(ws.PublishedEvents);
        Assert.Equal(DomainEventTypes.ProjectStatusChanged, ws.PublishedEvents[0].EventType);

        // Log revision #1 (1 == MaxRevisions 1) -> only project.revision.logged.
        ws.PublishedEvents.Clear();
        var rev1 = projectService.LogRevision(project.Id);
        Assert.True(rev1.IsSuccess);
        Assert.Equal(1, rev1.Data!.RevisionsUsed);
        Assert.Single(ws.PublishedEvents);
        Assert.Equal(DomainEventTypes.ProjectRevisionLogged, ws.PublishedEvents[0].EventType);
        Assert.Equal(false, ws.PublishedEvents[0].Payload["isOverLimit"]);

        // Log revision #2 (2 > MaxRevisions 1) -> FIFO [project.revision.logged, project.revision.limit_exceeded].
        ws.PublishedEvents.Clear();
        var rev2 = projectService.LogRevision(project.Id);
        Assert.True(rev2.IsSuccess);
        Assert.Equal(2, rev2.Data!.RevisionsUsed);
        Assert.Equal(2, ws.PublishedEvents.Count);
        Assert.Equal(DomainEventTypes.ProjectRevisionLogged, ws.PublishedEvents[0].EventType);
        Assert.Equal(true, ws.PublishedEvents[0].Payload["isOverLimit"]);
        Assert.Equal(DomainEventTypes.ProjectRevisionLimitExceeded, ws.PublishedEvents[1].EventType);

        // Metadata edit preserves RevisionsUsed.
        var edited = projectService.UpdateProject(project.Id, new CreateProjectRequest
        {
            ClientId = client.Id,
            Title = "Editorial Layout Revised",
            Status = ProjectStatus.InProgress,
            AgreedRate = 16000m,
            MaxRevisions = 1
        });
        Assert.True(edited.IsSuccess);
        Assert.Equal(2, edited.Data!.RevisionsUsed);

        // Deliverable validation, add, toggle, delete + Dashboard/Client metrics sync.
        var badDeliv = projectService.AddDeliverable(project.Id, "A");
        Assert.Equal(ErrorCodes.ValidationFailed, badDeliv.Error!.ErrorCode);

        ws.PublishedEvents.Clear();
        var d1 = projectService.AddDeliverable(project.Id, "Cover Artwork").Data!;
        var d2 = projectService.AddDeliverable(project.Id, "Print PDF").Data!;
        Assert.Equal(2, dashboardService.GetSummary().Data!.PendingDeliverablesCount);
        Assert.Equal(1, dashboardService.GetSummary().Data!.ActiveProjectsCount);
        Assert.Equal(1, clientService.ListClients().Data!.Single(c => c.Id == client.Id).ActiveProjectsCount);

        var toggled = projectService.ToggleDeliverable(d1.Id, true);
        Assert.True(toggled.Data!.IsCompleted);
        Assert.Equal(1, dashboardService.GetSummary().Data!.PendingDeliverablesCount);

        var deleted = projectService.DeleteDeliverable(d2.Id);
        Assert.True(deleted.IsSuccess);
        Assert.Equal(0, dashboardService.GetSummary().Data!.PendingDeliverablesCount);
        Assert.Equal(DomainEventTypes.ProjectDeliverableDeleted, ws.PublishedEvents[^1].EventType);
        Assert.Single(projectService.ListDeliverables(project.Id).Data!);
    }
}
