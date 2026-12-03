using StudioBench.Models;

namespace StudioBench.Contracts;

/// <summary>
/// Local in-process event bus publishing <see cref="DomainEventEnvelope"/> notifications post-commit.
/// </summary>
public interface IEventBus
{
    void Publish(DomainEventEnvelope domainEvent);

    IDisposable Subscribe(string eventType, Action<DomainEventEnvelope> handler);

    IDisposable SubscribeAll(Action<DomainEventEnvelope> handler);
}
