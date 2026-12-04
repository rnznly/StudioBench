using StudioBench.Contracts;
using StudioBench.Models;

namespace StudioBench.Services;

/// <summary>
/// Synchronous post-commit FIFO in-process event bus with isolated subscriber error handling.
/// </summary>
public sealed class InMemoryEventBus : IEventBus
{
    private sealed class Subscription
    {
        public string? EventType { get; init; }
        public required Action<DomainEventEnvelope> Handler { get; init; }
    }

    private sealed class Unsubscriber : IDisposable
    {
        private readonly InMemoryEventBus _owner;
        private Subscription? _subscription;

        public Unsubscriber(InMemoryEventBus owner, Subscription subscription)
        {
            _owner = owner;
            _subscription = subscription;
        }

        public void Dispose()
        {
            var sub = Interlocked.Exchange(ref _subscription, null);
            if (sub is not null)
            {
                _owner.RemoveSubscription(sub);
            }
        }
    }

    private readonly IAppLogger? _logger;
    private readonly List<Subscription> _subscriptions = [];
    private readonly object _sync = new();

    public InMemoryEventBus(IAppLogger? logger = null)
    {
        _logger = logger;
    }

    public void Publish(DomainEventEnvelope domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        List<Subscription> snapshot;
        lock (_sync)
        {
            snapshot = _subscriptions
                .Where(sub => sub.EventType is null ||
                              string.Equals(sub.EventType, domainEvent.EventType, StringComparison.Ordinal))
                .ToList();
        }

        foreach (var subscription in snapshot)
        {
            try
            {
                subscription.Handler(domainEvent);
            }
            catch (Exception ex)
            {
                _logger?.LogError(
                    $"Event subscriber failed while handling '{domainEvent.EventType}'.",
                    ex);
            }
        }
    }

    public IDisposable Subscribe(string eventType, Action<DomainEventEnvelope> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        ArgumentNullException.ThrowIfNull(handler);

        return AddSubscription(new Subscription
        {
            EventType = eventType,
            Handler = handler
        });
    }

    public IDisposable SubscribeAll(Action<DomainEventEnvelope> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        return AddSubscription(new Subscription
        {
            EventType = null,
            Handler = handler
        });
    }

    private IDisposable AddSubscription(Subscription subscription)
    {
        lock (_sync)
        {
            _subscriptions.Add(subscription);
        }

        return new Unsubscriber(this, subscription);
    }

    private void RemoveSubscription(Subscription subscription)
    {
        lock (_sync)
        {
            _subscriptions.Remove(subscription);
        }
    }
}
