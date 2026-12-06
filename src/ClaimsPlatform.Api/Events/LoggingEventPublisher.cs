namespace ClaimsPlatform.Api.Events;

/// <summary>
/// Default publisher. It proves the outbox path without requiring a broker, and keeps the
/// application runnable on a clean machine.
/// </summary>
public sealed class LoggingEventPublisher(ILogger<LoggingEventPublisher> logger) : IEventPublisher
{
    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Outbox event {EventType} {EventId} at {OccurredAt}: {Payload}",
            message.Type,
            message.Id,
            message.OccurredAt,
            message.Payload);

        return Task.CompletedTask;
    }
}
