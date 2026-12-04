using StudioBench.Contracts;
using StudioBench.Models;
using Xunit;

namespace StudioBench.Tests;

public sealed class ClientServiceTests
{
    [Fact]
    public void CreateUpdateSearchAndActiveProjectsCount_EnforcesRulesAndEvents()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        var clientService = ws.CreateClientService();
        ws.PublishedEvents.Clear();

        // Validation rejects 1-char fullName and malformed phone.
        var bad = clientService.CreateClient(new CreateClientRequest
        {
            FullName = " A ",
            Phone = "bad!phone"
        });
        Assert.False(bad.IsSuccess);
        Assert.Equal(ErrorCodes.ValidationFailed, bad.Error!.ErrorCode);
        Assert.Empty(ws.PublishedEvents);

        var created1 = clientService.CreateClient(new CreateClientRequest
        {
            FullName = "  Ada Lovelace  ",
            CompanyName = "  Analytical Labs ",
            Email = "  ada@labs.io  ",
            Phone = "+63 917 000 1111",
            Notes = "   "
        });
        var created2 = clientService.CreateClient(new CreateClientRequest
        {
            FullName = "Grace Hopper",
            CompanyName = "100% Compilers_Inc"
        });

        Assert.True(created1.IsSuccess);
        Assert.True(created2.IsSuccess);
        Assert.Null(created1.Data!.Notes);
        Assert.Equal(2, ws.PublishedEvents.Count);
        Assert.Equal(DomainEventTypes.ClientRecordCreated, ws.PublishedEvents[0].EventType);

        // Seed projects for client 1: 2 active (InProgress, ForReview) + 1 non-active (Completed).
        using (var conn = ws.ConnectionFactory.OpenConnection())
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
                INSERT INTO Projects (ClientId, Title, Status, AgreedRate, CreatedAt) VALUES
                (@cid, 'Logo', 'InProgress', 10000, '2026-06-15T08:30:00Z'),
                (@cid, 'Site', 'ForReview', 20000, '2026-06-15T08:30:00Z'),
                (@cid, 'Audit', 'Completed', 5000, '2026-06-15T08:30:00Z');";
            cmd.Parameters.AddWithValue("@cid", created1.Data.Id);
            cmd.ExecuteNonQuery();
        }

        var list = clientService.ListClients();
        Assert.True(list.IsSuccess);
        var ada = list.Data!.Single(c => c.Id == created1.Data.Id);
        Assert.Equal(2, ada.ActiveProjectsCount);

        // Search escapes % and _ literally.
        var wildcardSearch = clientService.ListClients(search: "100% Compilers_");
        Assert.Single(wildcardSearch.Data!);
        Assert.Equal(created2.Data!.Id, wildcardSearch.Data![0].Id);

        // Update missing client returns 404 ERR_NOT_FOUND.
        var missingUpdate = clientService.UpdateClient(99999, new CreateClientRequest { FullName = "Missing Person" });
        Assert.False(missingUpdate.IsSuccess);
        Assert.Equal(ErrorCodes.NotFound, missingUpdate.Error!.ErrorCode);

        // Update existing preserves ActiveProjectsCount and emits client.record.updated.
        var updated = clientService.UpdateClient(created1.Data.Id, new CreateClientRequest
        {
            FullName = "Ada Byron",
            Email = "ada@byron.org"
        });
        Assert.True(updated.IsSuccess);
        Assert.Equal("Ada Byron", updated.Data!.FullName);
        Assert.Equal(2, updated.Data.ActiveProjectsCount);
        Assert.Equal(DomainEventTypes.ClientRecordUpdated, ws.PublishedEvents[^1].EventType);
    }

    [Fact]
    public void ArchiveAndUnarchiveClient_TogglesVisibilityAndEmitsExpectedEvents()
    {
        using var ws = new TestWorkspace();
        Assert.True(ws.DatabaseInitializer.Initialize().IsSuccess);
        var clientService = ws.CreateClientService();

        var created = clientService.CreateClient(new CreateClientRequest { FullName = "Elena Vance" });
        Assert.True(created.IsSuccess);
        ws.PublishedEvents.Clear();

        var archived = clientService.ArchiveClient(created.Data!.Id);
        Assert.True(archived.IsSuccess);
        Assert.True(archived.Data!.IsArchived);
        Assert.Empty(clientService.ListClients(includeArchived: false).Data!);
        Assert.Single(clientService.ListClients(includeArchived: true).Data!);
        Assert.Single(ws.PublishedEvents);
        Assert.Equal(DomainEventTypes.ClientRecordArchived, ws.PublishedEvents[0].EventType);
        Assert.Equal(true, ws.PublishedEvents[0].Payload["isArchived"]);

        ws.PublishedEvents.Clear();
        var unarchived = clientService.UnarchiveClient(created.Data.Id);
        Assert.True(unarchived.IsSuccess);
        Assert.False(unarchived.Data!.IsArchived);
        Assert.Single(clientService.ListClients(includeArchived: false).Data!);
        Assert.Single(ws.PublishedEvents);
        Assert.Equal(DomainEventTypes.ClientRecordUnarchived, ws.PublishedEvents[0].EventType);
        Assert.Equal(false, ws.PublishedEvents[0].Payload["isArchived"]);

        Assert.Equal(ErrorCodes.NotFound, clientService.ArchiveClient(99999).Error!.ErrorCode);
        Assert.Equal(ErrorCodes.NotFound, clientService.UnarchiveClient(99999).Error!.ErrorCode);
    }
}
