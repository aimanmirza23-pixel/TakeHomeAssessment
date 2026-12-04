namespace ClaimsPlatform.Application.Models;

public sealed record IntegrationEventMessage(
    Guid EventId,
    string EventType,
    Guid AggregateId,
    DateTime OccurredAt,
    string Payload,
    string? TraceId);
