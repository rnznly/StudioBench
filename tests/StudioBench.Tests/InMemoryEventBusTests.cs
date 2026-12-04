using StudioBench.Contracts;
using StudioBench.Models;
using StudioBench.Services;
using Xunit;

namespace StudioBench.Tests;

public sealed class InMemoryEventBusTests
{
    [Fact]
    public void Publish_DeliversEventsInStrictFifoOrderAndHonorsUnsubscribe()
    {
        var bus = new InMemoryEventBus();
        var log = new List<string>();

        using var sub1 = bus.Subscribe(DomainEventTypes.ClientRecordCreated, e => log.Add($"first:{e.EventType}"));
        var sub2 = bus.SubscribeAll(e => log.Add($"all:{e.EventType}"));
        using var sub3 = bus.Subscribe(DomainEventTypes.ClientRecordCreated, e => log.Add($"third:{e.EventType}"));

        var envelope = new DomainEventEnvelope
        {
            EventId = Guid.NewGuid(),
            EventType = DomainEventTypes.ClientRecordCreated,
            OccurredAt = DateTimeOffset.UtcNow,
            Source = DomainEventSources.ClientService
        };

        bus.Publish(envelope);
        Assert.Equal(
            [
                "first:client.record.created",
                "all:client.record.created",
                "third:client.record.created"
            ],
            log);

        log.Clear();
        sub2.Dispose();
        bus.Publish(envelope);
        Assert.Equal(
            [
                "first:client.record.created",
                "third:client.record.created"
            ],
            log);
    }

    [Fact]
    public void Publish_IsolatesThrowingSubscriberAndLogsSanitizedError()
    {
        using var ws = new TestWorkspace();
        var receivedAfterFailure = false;

        using var bad = ws.EventBus.Subscribe(
            DomainEventTypes.StudioProfileUpdated,
            _ => throw new InvalidOperationException($@"Boom at {Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}\secret.txt"));

        using var good = ws.EventBus.Subscribe(
            DomainEventTypes.StudioProfileUpdated,
            _ => receivedAfterFailure = true);

        ws.EventBus.Publish(new DomainEventEnvelope
        {
            EventId = Guid.NewGuid(),
            EventType = DomainEventTypes.StudioProfileUpdated,
            OccurredAt = ws.DateProvider.UtcNow,
            Source = DomainEventSources.StudioService
        });

        Assert.True(receivedAfterFailure);
        Assert.True(File.Exists(ws.LogPath));
        var logText = File.ReadAllText(ws.LogPath);
        Assert.Contains("InvalidOperationException", logText, StringComparison.Ordinal);
        Assert.DoesNotContain(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            logText,
            StringComparison.OrdinalIgnoreCase);
    }
}
