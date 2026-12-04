using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Infrastructure.Messaging;
using ClaimsPlatform.Infrastructure.Persistence;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimsPlatform.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("claims")
            ?? throw new InvalidOperationException("The claims PostgreSQL connection string is not configured.");

        services.AddDbContext<ClaimsDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IClaimRepository, ClaimRepository>();
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<DatabaseInitializer>();
        services.AddHostedService<OutboxDispatcher>();

        var kafkaBootstrapServers = configuration.GetConnectionString("kafka")
            ?? configuration["Kafka:BootstrapServers"]
            ?? throw new InvalidOperationException("The Kafka bootstrap servers are not configured.");
        services.AddSingleton<IProducer<string, string>>(_ =>
            new ProducerBuilder<string, string>(new ProducerConfig
            {
                BootstrapServers = kafkaBootstrapServers,
                EnableIdempotence = true,
                Acks = Acks.All,
                MessageTimeoutMs = 10_000
            }).Build());
        services.AddSingleton<IAdminClient>(_ =>
            new AdminClientBuilder(new AdminClientConfig
            {
                BootstrapServers = kafkaBootstrapServers
            }).Build());
        services.AddSingleton<IEventPublisher, KafkaEventPublisher>();

        return services;
    }
}
