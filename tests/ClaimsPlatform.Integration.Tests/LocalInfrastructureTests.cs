using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Application.Models;
using ClaimsPlatform.Application.Queries;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using ClaimsPlatform.Infrastructure.Persistence;
using ClaimsPlatform.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.Kafka;
using Testcontainers.PostgreSql;
using Xunit;

namespace ClaimsPlatform.Integration.Tests;

[CollectionDefinition("Local infrastructure")]
public sealed class LocalInfrastructureCollection : ICollectionFixture<LocalInfrastructureFixture>
{
}

public sealed class LocalInfrastructureFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:16-alpine").Build();

    private readonly KafkaContainer _kafka =
        new KafkaBuilder("confluentinc/cp-kafka:7.6.1").Build();

    public PostgreSqlContainer Postgres => _postgres;
    public KafkaContainer Kafka => _kafka;

    public async Task<string> CreatePostgresDatabaseAsync()
    {
        var databaseName = $"claims_test_{Guid.NewGuid():N}";
        var adminConnectionString = new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString())
        {
            Database = "postgres"
        };
        await using var connection = new NpgsqlConnection(adminConnectionString.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", connection);
        await command.ExecuteNonQueryAsync();

        var databaseConnectionString = new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString())
        {
            Database = databaseName
        };
        return databaseConnectionString.ConnectionString;
    }

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _kafka.StartAsync());
    }

    public async Task DisposeAsync()
    {
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _kafka.DisposeAsync().AsTask());
    }

}

[Collection("Local infrastructure")]
public sealed class LocalInfrastructureTests(LocalInfrastructureFixture fixture)
{
    [Fact]
    public async Task PostgreSqlMigration_SeedsMarketsAndSampleClaimsIdempotently()
    {
        var connectionString = await fixture.CreatePostgresDatabaseAsync();
        var options = new DbContextOptionsBuilder<ClaimsDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var dbContext = new ClaimsDbContext(options);
        var initializer = new DatabaseInitializer(dbContext);
        await initializer.InitializeAsync(CancellationToken.None);
        await initializer.InitializeAsync(CancellationToken.None);

        Assert.Equal(6, await dbContext.Markets.CountAsync());
        Assert.Equal(6, await dbContext.Claimants.CountAsync());
        Assert.Equal(6, await dbContext.Claims.CountAsync());
    }

    [Fact]
    public async Task ClaimRepository_QueriesSeededClaimsAndPersistsIdempotencyResults()
    {
        var connectionString = await fixture.CreatePostgresDatabaseAsync();
        var options = new DbContextOptionsBuilder<ClaimsDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var dbContext = new ClaimsDbContext(options);
        await new DatabaseInitializer(dbContext).InitializeAsync(CancellationToken.None);
        var repository = new ClaimRepository(dbContext);
        var workload = await repository.GetWorkloadAsync(
            new ClaimWorkloadQuery("th", Page: 1, PageSize: 10),
            CancellationToken.None);
        var exposure = await repository.GetLiabilityExposureAsync(
            new LiabilityExposureQuery(new[] { "TH" }),
            CancellationToken.None);
        var claim = await repository.GetDetailsAsync(
            new GetClaimQuery(
                (await dbContext.Claims.SingleAsync(item => item.MarketCode == "TH")).Id,
                "TH"),
            CancellationToken.None);

        Assert.Single(workload.Items);
        Assert.Equal(1, workload.TotalCount);
        Assert.Equal("THB", Assert.Single(exposure).Currency);
        Assert.Equal(5_000m, exposure[0].OutstandingReserve);
        Assert.NotNull(claim);

        var store = new IdempotencyStore(dbContext);
        var entry = new IdempotencyEntry(
            "request-hash",
            201,
            "{\"created\":true}",
            DateTimeOffset.UtcNow.AddMinutes(5));

        Assert.True(await store.TryStoreAsync("integration-key", entry, CancellationToken.None));
        await using var duplicateContext = new ClaimsDbContext(options);
        var duplicateStore = new IdempotencyStore(duplicateContext);
        Assert.False(await duplicateStore.TryStoreAsync("integration-key", entry, CancellationToken.None));
        var persistedEntry = await store.GetAsync("integration-key", CancellationToken.None);
        Assert.NotNull(persistedEntry);
        Assert.Equal(entry.RequestHash, persistedEntry.RequestHash);
        Assert.Equal(entry.ResponseStatusCode, persistedEntry.ResponseStatusCode);
        Assert.Equal(entry.ResponseBody, persistedEntry.ResponseBody);
        Assert.InRange(
            Math.Abs((entry.ExpiresAt - persistedEntry.ExpiresAt).Ticks),
            0L,
            10L);
    }

    [Fact]
    public async Task PostgreSqlContainer_AcceptsSql()
    {
        var result = await fixture.Postgres.ExecScriptAsync("SELECT 1;");

        Assert.Equal(0L, result.ExitCode);
        Assert.Empty(result.Stderr);
    }

    [Fact]
    public async Task KafkaContainer_AcceptsAndDeliversMessages()
    {
        var bootstrapServers = fixture.Kafka.GetBootstrapAddress();
        var topic = $"claims-test-{Guid.NewGuid():N}";

        using var admin = new AdminClientBuilder(new AdminClientConfig
        {
            BootstrapServers = bootstrapServers
        }).Build();

        await admin.CreateTopicsAsync(new[]
        {
            new TopicSpecification
            {
                Name = topic,
                NumPartitions = 1,
                ReplicationFactor = 1
            }
        });

        using var producer = new ProducerBuilder<Null, string>(new ProducerConfig
        {
            BootstrapServers = bootstrapServers
        }).Build();

        var delivery = await producer.ProduceAsync(topic, new Message<Null, string>
        {
            Value = "integration-ready"
        });

        Assert.Equal(topic, delivery.Topic);
        Assert.Equal("integration-ready", delivery.Value);
    }

    [Fact]
    public async Task KafkaEventPublisher_PublishesClaimCreatedEventToExpectedTopic()
    {
        var bootstrapServers = fixture.Kafka.GetBootstrapAddress();
        const string topic = "claim.created";
        using var admin = new AdminClientBuilder(new AdminClientConfig
        {
            BootstrapServers = bootstrapServers
        }).Build();

        try
        {
            await admin.CreateTopicsAsync(new[]
            {
                new TopicSpecification
                {
                    Name = topic,
                    NumPartitions = 1,
                    ReplicationFactor = 1
                }
            });
        }
        catch (CreateTopicsException exception)
            when (exception.Results.Count > 0 &&
                  exception.Results.All(result =>
                      result.Error.Code == ErrorCode.NoError ||
                      result.Error.Code == ErrorCode.TopicAlreadyExists))
        {
        }

        using var producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = bootstrapServers,
            EnableIdempotence = true,
            Acks = Acks.All
        }).Build();
        var claimId = Guid.NewGuid();
        var publisher = new KafkaEventPublisher(producer);
        var domainEvent = new ClaimsPlatform.Domain.Events.ClaimCreatedEvent(
            claimId,
            "TH-M-TEST-0001",
            "TH",
            ClaimsPlatform.Domain.Enums.ClaimType.Motor,
            1_000m,
            Guid.NewGuid());

        await publisher.PublishAsync(
            OutboxMessage.FromDomainEvent(domainEvent).ToIntegrationEventMessage(),
            CancellationToken.None);

        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = bootstrapServers,
            GroupId = $"claims-publisher-test-{Guid.NewGuid():N}",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        }).Build();
        consumer.Subscribe(topic);
        Confluent.Kafka.ConsumeResult<string, string>? message = null;
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (message is null && DateTime.UtcNow < deadline)
        {
            var candidate = consumer.Consume(TimeSpan.FromSeconds(1));
            if (candidate?.Message.Key == claimId.ToString("D"))
                message = candidate;
        }

        Assert.NotNull(message);
        Assert.Equal(claimId.ToString("D"), message!.Message.Key);
        Assert.Contains("\"Type\":\"Motor\"", message.Message.Value);
    }
}