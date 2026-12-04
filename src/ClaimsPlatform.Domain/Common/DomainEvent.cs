namespace ClaimsPlatform.Domain.Common;

/// <summary>
/// Base type for all domain events.
/// Events are raised by aggregates and later published to Kafka.
/// </summary>
public abstract class DomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
    public string EventType => GetType().Name;
}
