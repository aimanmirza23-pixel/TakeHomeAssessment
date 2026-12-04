using System.Diagnostics;
using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Application.Models;
using Confluent.Kafka;

namespace ClaimsPlatform.Infrastructure.Messaging;

public sealed class KafkaEventPublisher(IProducer<string, string> producer) : IEventPublisher
{
    public async Task PublishAsync(
        IntegrationEventMessage integrationEvent,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await producer.ProduceAsync(
            GetTopic(integrationEvent.EventType),
            new Message<string, string>
            {
                Key = integrationEvent.AggregateId.ToString("D"),
                Value = integrationEvent.Payload,
                Headers = CreateHeaders(integrationEvent)
            },
            cancellationToken);
    }

    private static string GetTopic(string eventType) =>
        eventType switch
        {
            "ClaimCreatedEvent" => "claim.created",
            "ClaimAssignedEvent" => "claim.assigned",
            "ClaimStatusChangedEvent" => "claim.status.changed",
            "InformationRequestedEvent" => "info.requested",
            "InformationProvidedEvent" => "info.provided",
            "ClaimDecidedEvent" => "claim.decided",
            "LiabilityUpdatedEvent" => "liability.updated",
            _ => throw new NotSupportedException(
                $"No Kafka topic is configured for domain event '{eventType}'.")
        };

    private static Headers CreateHeaders(IntegrationEventMessage integrationEvent)
    {
        var headers = new Headers
        {
            new("event-id", System.Text.Encoding.UTF8.GetBytes(integrationEvent.EventId.ToString("D"))),
            new("event-type", System.Text.Encoding.UTF8.GetBytes(integrationEvent.EventType))
        };

        var traceId = integrationEvent.TraceId ?? Activity.Current?.TraceId.ToString();
        if (traceId is not null)
            headers.Add("trace-id", System.Text.Encoding.UTF8.GetBytes(traceId));

        return headers;
    }
}
