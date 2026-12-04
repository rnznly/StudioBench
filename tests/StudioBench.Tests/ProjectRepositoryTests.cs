using StudioBench.Data;
using StudioBench.Data.Repositories;
using StudioBench.Models;
using Xunit;

namespace StudioBench.Tests;

public sealed class ProjectRepositoryTests
{
    [Fact]
    public void ProjectAndDeliverableRepositories_PersistIntegerCents_ListFilters_AndEnforceCascadeDelete()
    {
        using var ws = new TestWorkspace(today: new DateOnly(2026, 6, 15));
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);

        var clientRepo = new ClientRepository(ws.ConnectionFactory, ws.DateProvider);
        var projectRepo = new ProjectRepository(ws.ConnectionFactory, ws.DateProvider);
        var deliverableRepo = new DeliverableRepository(ws.ConnectionFactory);

        var c1 = clientRepo.CreateClient(new CreateClientRequest { FullName = "Client One" });
        var c2 = clientRepo.CreateClient(new CreateClientRequest { FullName = "Client Two" });

        var p1 = projectRepo.CreateProject(new CreateProjectRequest
        {
            ClientId = c1.Id,
            Title = "Identity Suite",
            Category = "Branding",
            Status = ProjectStatus.InProgress,
            AgreedRate = 12345.67m,
            MaxRevisions = 3,
            DueDate = new DateOnly(2026, 6, 20)
        }).Project!;

        var p2 = projectRepo.CreateProject(new CreateProjectRequest
        {
            ClientId = c2.Id,
            Title = "Retainer Lead",
            Category = null,
            Status = ProjectStatus.Lead,
            AgreedRate = 0m,
            MaxRevisions = 2,
            DueDate = null
        }).Project!;

        Assert.Equal(2, projectRepo.ListProjects().Count);
        Assert.Single(projectRepo.ListProjects(status: ProjectStatus.InProgress));
        Assert.Single(projectRepo.ListProjects(clientId: c2.Id));
        Assert.Equal(p1.Id, projectRepo.GetById(p1.Id)!.Id);
        Assert.Equal(12345.67m, projectRepo.GetById(p1.Id)!.AgreedRate);

        // Verify SQLite stores integer minor-unit cents (1234567) and cascades deliverable deletion.
        using (var conn = ws.ConnectionFactory.OpenConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT AgreedRate FROM Projects WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", p1.Id);
            Assert.Equal(1234567L, Convert.ToInt64(cmd.ExecuteScalar()));
        }

        var d1 = deliverableRepo.AddDeliverable(p1.Id, "Logo SVG");
        var d2 = deliverableRepo.AddDeliverable(p1.Id, "Brand Guidelines PDF");
        Assert.NotNull(d1);
        Assert.NotNull(d2);
        Assert.Equal(2, deliverableRepo.ListDeliverables(p1.Id)!.Count);
        Assert.Null(deliverableRepo.ListDeliverables(99999));

        var toggled = deliverableRepo.ToggleDeliverable(d1!.Id, true);
        Assert.True(toggled!.IsCompleted);

        var deleted = deliverableRepo.DeleteDeliverable(d1.Id);
        Assert.Equal(d1.Id, deleted!.Id);
        Assert.Single(deliverableRepo.ListDeliverables(p1.Id)!);

        using (var conn = ws.ConnectionFactory.OpenConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "DELETE FROM Projects WHERE Id = @id;";
            cmd.Parameters.AddWithValue("@id", p1.Id);
            cmd.ExecuteNonQuery();
        }

        Assert.Null(projectRepo.GetById(p1.Id));
        Assert.Null(deliverableRepo.ListDeliverables(p1.Id));
        Assert.NotNull(projectRepo.GetById(p2.Id));
    }
}
