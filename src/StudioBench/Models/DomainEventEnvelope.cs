using System.Text.Json.Serialization;

namespace StudioBench.Models;

/// <summary>
/// Canonical Stage 3 envelope for internal in-process <c>IEventBus</c> domain and operational events.
/// </summary>
public sealed class DomainEventEnvelope
{
    public Guid EventId { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string SchemaVersion { get; set; } = "3.0";

    public DateTimeOffset OccurredAt { get; set; }

    public string Source { get; set; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? CorrelationId { get; set; }

    public IReadOnlyDictionary<string, object?> Payload { get; set; } = new Dictionary<string, object?>();
}
