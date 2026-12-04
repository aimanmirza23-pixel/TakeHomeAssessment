using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsPlatform.Application.Models;
using ClaimsPlatform.Domain.Common;
using ClaimsPlatform.Domain.Events;

namespace ClaimsPlatform.Infrastructure.Persistence;

public sealed class OutboxMessage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private OutboxMessage()
    {
    }

    public Guid EventId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public Guid AggregateId { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public string Payload { get; private set; } = string.Empty;
    public string? TraceId { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public DateTime? LockedUntil { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public int AttemptCount { get; private set; }
    public string? LastError { get; private set; }

    public static OutboxMessage FromDomainEvent(DomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        return new OutboxMessage
        {
            EventId = domainEvent.EventId,
            EventType = domainEvent.EventType,
            AggregateId = GetAggregateId(domainEvent),
            OccurredAt = domainEvent.OccurredAt,
            Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), JsonOptions),
            TraceId = Activity.Current?.TraceId.ToString(),
            NextAttemptAt = DateTime.UtcNow
        };
    }

    public IntegrationEventMessage ToIntegrationEventMessage() =>
        new(EventId, EventType, AggregateId, OccurredAt, Payload, TraceId);

    public void MarkPublished(DateTime publishedAt)
    {
        PublishedAt = publishedAt;
        LockedUntil = null;
        LastError = null;
    }

    public void RecordFailure(string error, DateTime failedAt)
    {
        AttemptCount++;
        LastError = error.Length <= 2_000 ? error : error[..2_000];
        NextAttemptAt = failedAt.AddSeconds(Math.Min(300, 1 << Math.Min(AttemptCount, 8)));
        LockedUntil = null;
    }

    private static Guid GetAggregateId(DomainEvent domainEvent) =>
        domainEvent switch
        {
            ClaimCreatedEvent claimCreated => claimCreated.ClaimId,
            ClaimAssignedEvent claimAssigned => claimAssigned.ClaimId,
            ClaimStatusChangedEvent statusChanged => statusChanged.ClaimId,
            InformationRequestedEvent informationRequested => informationRequested.ClaimId,
            InformationProvidedEvent informationProvided => informationProvided.ClaimId,
            ClaimDecidedEvent claimDecided => claimDecided.ClaimId,
            LiabilityUpdatedEvent liabilityUpdated => liabilityUpdated.ClaimId,
            _ => throw new NotSupportedException(
                $"No aggregate key is configured for domain event '{domainEvent.EventType}'.")
        };
}
