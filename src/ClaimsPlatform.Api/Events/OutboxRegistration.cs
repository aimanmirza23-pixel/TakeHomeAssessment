namespace ClaimsPlatform.Api.Events;

public static class OutboxRegistration
{
    /// <summary>
    /// Kafka is opt-in. The default logging publisher still exercises the outbox, so the
    /// pattern is visible and testable without a broker.
    /// </summary>
    public static IServiceCollection AddOutbox(this IServiceCollection services, IConfiguration configuration)
    {
        var publisher = configuration["Events:Publisher"]?.Trim().ToLowerInvariant();

        if (publisher == "kafka")
        {
            services.AddSingleton<IEventPublisher, KafkaEventPublisher>();
        }
        else
        {
            services.AddSingleton<IEventPublisher, LoggingEventPublisher>();
        }

        services.AddHostedService<OutboxDispatcher>();
        return services;
    }
}
