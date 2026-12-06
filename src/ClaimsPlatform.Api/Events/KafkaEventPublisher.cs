using Confluent.Kafka;

namespace ClaimsPlatform.Api.Events;

/// <summary>
/// Enabled with Events:Publisher=Kafka. If the broker is unreachable, the dispatcher records
/// the failure and retries; the API keeps serving requests.
/// </summary>
public sealed class KafkaEventPublisher : IEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic;

    public KafkaEventPublisher(IConfiguration configuration, ILogger<KafkaEventPublisher> logger)
    {
        var bootstrapServers = configuration["Events:Kafka:BootstrapServers"] ?? "localhost:9092";
        _topic = configuration["Events:Kafka:Topic"] ?? "claims.events";

        _producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            Acks = Acks.All
        }).Build();

        logger.LogInformation(
            "Kafka publisher enabled for {BootstrapServers} topic {Topic}",
            bootstrapServers,
            _topic);
    }

    public async Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        await _producer.ProduceAsync(
            _topic,
            new Message<string, string>
            {
                Key = message.Id.ToString(),
                Value = message.Payload
            },
            cancellationToken);
    }

    public void Dispose() => _producer.Dispose();
}
