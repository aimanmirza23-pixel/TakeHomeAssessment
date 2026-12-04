using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net;
using System.Net.Http.Json;
using ClaimsPlatform.Application.Common;
using ClaimsPlatform.Application.DTOs;
using ClaimsPlatform.Domain.Enums;
using ClaimsPlatform.Infrastructure.Persistence;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Testcontainers.Kafka;
using Testcontainers.PostgreSql;
using Xunit;

namespace ClaimsPlatform.Integration.Tests;

[Collection("Local infrastructure")]
public sealed class ApiEndToEndTests(LocalInfrastructureFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Api_CompletesClaimLifecycle_EnforcesMarketBoundaries_AndPublishesOutboxEvents()
    {
        var expectedTopics = new[]
        {
            "claim.created",
            "claim.assigned",
            "claim.status.changed",
            "info.requested",
            "info.provided",
            "liability.updated",
            "claim.decided"
        };
        await EnsureTopicsExistAsync(expectedTopics);

        var postgresConnectionString = await fixture.CreatePostgresDatabaseAsync();
        using var factory = new ClaimsApiFactory(postgresConnectionString, fixture.Kafka);
        using var client = factory.CreateClient();
        await using var dbContext = CreateDbContext(postgresConnectionString);
        using var demoProfilesResponse = await client.GetAsync("/api/demo/claimants");
        Assert.Equal(HttpStatusCode.OK, demoProfilesResponse.StatusCode);
        var demoProfiles = await demoProfilesResponse.Content
            .ReadFromJsonAsync<List<DemoClaimantProfileDto>>(JsonOptions);
        Assert.NotNull(demoProfiles);
        Assert.Equal(6, demoProfiles.Count);
        var thaiProfile = Assert.Single(demoProfiles, profile => profile.MarketCode == "TH");
        var claimantId = thaiProfile.ClaimantId;

        using var claimantClaimsResponse = await SendAsync(
            client,
            HttpMethod.Get,
            "/api/claims?marketCode=TH&page=1&pageSize=10",
            null,
            "Claimant",
            claimantId.ToString(),
            "TH",
            null);
        Assert.Equal(HttpStatusCode.OK, claimantClaimsResponse.StatusCode);
        var claimantClaims = await claimantClaimsResponse.Content
            .ReadFromJsonAsync<PagedResult<ClaimSummaryDto>>(JsonOptions);
        Assert.NotNull(claimantClaims);
        Assert.True(claimantClaims.TotalCount > 0);

        using var crossMarketClaimantClaimsResponse = await SendAsync(
            client,
            HttpMethod.Get,
            "/api/claims?marketCode=SG&page=1&pageSize=10",
            null,
            "Claimant",
            claimantId.ToString(),
            "TH",
            null);
        Assert.Equal(HttpStatusCode.Forbidden, crossMarketClaimantClaimsResponse.StatusCode);

        var claimRequest = new
        {
            marketCode = "TH",
            type = ClaimType.Motor,
            claimantId,
            incidentDate = DateTimeOffset.UtcNow.AddDays(-2),
            description = "Rear-end collision at a traffic light.",
            estimatedLiability = 4_500m
        };

        using var createResponse = await SendAsync(
            client,
            HttpMethod.Post,
            "/api/claims",
            claimRequest,
            "Claimant",
            claimantId.ToString(),
            "TH",
            "create-claim-e2e");
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdClaim = await ReadClaimAsync(createResponse);
        Assert.Contains("X-Correlation-Id", createResponse.Headers.Select(header => header.Key));
        Assert.Contains(
            await dbContext.OutboxMessages.ToListAsync(),
            message => message.AggregateId == createdClaim.ClaimId &&
                       message.EventType == "ClaimCreatedEvent");

        using var replayResponse = await SendAsync(
            client,
            HttpMethod.Post,
            "/api/claims",
            claimRequest,
            "Claimant",
            claimantId.ToString(),
            "TH",
            "create-claim-e2e");
        Assert.Equal(HttpStatusCode.Created, replayResponse.StatusCode);
        var replayedClaim = await ReadClaimAsync(replayResponse);
        Assert.Equal(createdClaim.ClaimId, replayedClaim.ClaimId);

        using var idempotencyConflictResponse = await SendAsync(
            client,
            HttpMethod.Post,
            "/api/claims",
            new
            {
                claimRequest.marketCode,
                claimRequest.type,
                claimantId,
                claimRequest.incidentDate,
                description = "Different payload using the same key.",
                claimRequest.estimatedLiability
            },
            "Claimant",
            claimantId.ToString(),
            "TH",
            "create-claim-e2e");
        Assert.Equal(HttpStatusCode.Conflict, idempotencyConflictResponse.StatusCode);
        Assert.Equal(
            "application/problem+json",
            idempotencyConflictResponse.Content.Headers.ContentType?.MediaType);

        var officerId = "officer-th-e2e";
        using var statusResponse = await SendAsync(
            client,
            HttpMethod.Post,
            $"/api/claims/{createdClaim.ClaimId}/status?marketCode=TH",
            new { status = ClaimStatus.UnderReview },
            "ClaimsOfficer",
            officerId,
            "TH",
            "start-review-e2e");
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);

        using var assignResponse = await SendAsync(
            client,
            HttpMethod.Post,
            $"/api/claims/{createdClaim.ClaimId}/assign?marketCode=TH",
            null,
            "ClaimsOfficer",
            officerId,
            "TH",
            "assign-claim-e2e");
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);

        using var requestInfoResponse = await SendAsync(
            client,
            HttpMethod.Post,
            $"/api/claims/{createdClaim.ClaimId}/information-requests?marketCode=TH",
            new { question = "Please provide the other vehicle's registration." },
            "ClaimsOfficer",
            officerId,
            "TH",
            "request-info-e2e");
        Assert.True(
            requestInfoResponse.StatusCode == HttpStatusCode.OK,
            await requestInfoResponse.Content.ReadAsStringAsync());
        var claimWithRequest = await ReadClaimAsync(requestInfoResponse);
        var informationRequestId = Assert.Single(claimWithRequest.InformationRequests).InformationRequestId;

        using var provideInfoResponse = await SendAsync(
            client,
            HttpMethod.Post,
            $"/api/claims/{createdClaim.ClaimId}/information-responses?marketCode=TH",
            new
            {
                informationRequestId,
                response = "Registration details supplied."
            },
            "Claimant",
            claimantId.ToString(),
            "TH",
            "provide-info-e2e");
        Assert.Equal(HttpStatusCode.OK, provideInfoResponse.StatusCode);

        using var assessResponse = await SendAsync(
            client,
            HttpMethod.Post,
            $"/api/claims/{createdClaim.ClaimId}/assess?marketCode=TH",
            new { notes = "Repair estimate supported by the evidence.", recommendedAmount = 3_200m },
            "ClaimsOfficer",
            officerId,
            "TH",
            "assess-claim-e2e");
        Assert.Equal(HttpStatusCode.OK, assessResponse.StatusCode);

        using var decideResponse = await SendAsync(
            client,
            HttpMethod.Post,
            $"/api/claims/{createdClaim.ClaimId}/decide?marketCode=TH",
            new { outcome = DecisionOutcome.Settled, amount = 3_200m, reason = "Repair estimate approved." },
            "ClaimsOfficer",
            officerId,
            "TH",
            "decide-claim-e2e");
        Assert.Equal(HttpStatusCode.OK, decideResponse.StatusCode);
        var settledClaim = await ReadClaimAsync(decideResponse);
        Assert.Equal(ClaimStatus.Settled, settledClaim.Status);
        Assert.Equal(0m, settledClaim.ReserveAmount);

        using var claimDetailsResponse = await SendAsync(
            client,
            HttpMethod.Get,
            $"/api/claims/{createdClaim.ClaimId}?marketCode=TH",
            null,
            "ClaimsOfficer",
            officerId,
            "TH",
            null);
        Assert.Equal(HttpStatusCode.OK, claimDetailsResponse.StatusCode);

        using var unauthorizedOfficerMarketResponse = await SendAsync(
            client,
            HttpMethod.Get,
            $"/api/claims/{createdClaim.ClaimId}?marketCode=TH",
            null,
            "ClaimsOfficer",
            "officer-sg-e2e",
            "SG",
            null);
        Assert.Equal(HttpStatusCode.Forbidden, unauthorizedOfficerMarketResponse.StatusCode);

        using var unauthorizedClaimantMarketResponse = await SendAsync(
            client,
            HttpMethod.Get,
            $"/api/claims/{createdClaim.ClaimId}?marketCode=TH",
            null,
            "Claimant",
            claimantId.ToString(),
            "SG",
            null);
        Assert.Equal(HttpStatusCode.Forbidden, unauthorizedClaimantMarketResponse.StatusCode);

        using var workloadResponse = await SendAsync(
            client,
            HttpMethod.Get,
            "/api/workload?marketCode=TH&page=1&pageSize=10",
            null,
            "ClaimsOfficer",
            officerId,
            "TH",
            null);
        Assert.Equal(HttpStatusCode.OK, workloadResponse.StatusCode);

        using var officerSummaryResponse = await SendAsync(
            client,
            HttpMethod.Get,
            "/api/workload/summary?marketCodes=TH",
            null,
            "ClaimsOfficer",
            officerId,
            "TH",
            null);
        Assert.Equal(HttpStatusCode.OK, officerSummaryResponse.StatusCode);

        using var crossMarketOfficerSummaryResponse = await SendAsync(
            client,
            HttpMethod.Get,
            "/api/workload/summary?marketCodes=TH,SG",
            null,
            "ClaimsOfficer",
            officerId,
            "TH",
            null);
        Assert.Equal(HttpStatusCode.Forbidden, crossMarketOfficerSummaryResponse.StatusCode);

        using var exposureResponse = await SendAsync(
            client,
            HttpMethod.Get,
            "/api/liability-exposure?marketCodes=TH,SG",
            null,
            "Manager",
            "regional-manager-e2e",
            "TH,SG",
            null);
        Assert.Equal(HttpStatusCode.OK, exposureResponse.StatusCode);

        using var unauthorizedManagerMarketsResponse = await SendAsync(
            client,
            HttpMethod.Get,
            "/api/liability-exposure?marketCodes=TH,SG",
            null,
            "Manager",
            "th-manager-e2e",
            "TH",
            null);
        Assert.Equal(HttpStatusCode.Forbidden, unauthorizedManagerMarketsResponse.StatusCode);

        using var summaryResponse = await SendAsync(
            client,
            HttpMethod.Get,
            "/api/workload/summary?marketCodes=TH,SG",
            null,
            "Manager",
            "regional-manager-e2e",
            "TH,SG",
            null);
        Assert.True(
            summaryResponse.StatusCode == HttpStatusCode.OK,
            await summaryResponse.Content.ReadAsStringAsync());

        using var openApiResponse = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, openApiResponse.StatusCode);
        var openApi = await openApiResponse.Content.ReadAsStringAsync();
        Assert.Contains("/api/claims/{claimId}", openApi, StringComparison.Ordinal);
        using var openApiDocument = JsonDocument.Parse(openApi);
        var claimStatusSchema = openApiDocument.RootElement
            .GetProperty("components")
            .GetProperty("schemas")
            .GetProperty(nameof(ClaimStatus));
        Assert.Equal("string", claimStatusSchema.GetProperty("type").GetString());
        Assert.Equal(
            Enum.GetNames<ClaimStatus>(),
            claimStatusSchema.GetProperty("enum").EnumerateArray()
                .Select(value => value.GetString())
                .ToArray());

        using var wrongOwnerResponse = await SendAsync(
            client,
            HttpMethod.Get,
            $"/api/claims/{createdClaim.ClaimId}?marketCode=TH",
            null,
            "Claimant",
            Guid.NewGuid().ToString(),
            "TH",
            null);
        Assert.Equal(HttpStatusCode.NotFound, wrongOwnerResponse.StatusCode);

        using var readinessResponse = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, readinessResponse.StatusCode);

        AssertKafkaEvents(expectedTopics, createdClaim.ClaimId);
    }

    private async Task EnsureTopicsExistAsync(IEnumerable<string> topicNames)
    {
        using var adminClient = new AdminClientBuilder(new AdminClientConfig
        {
            BootstrapServers = fixture.Kafka.GetBootstrapAddress()
        }).Build();

        try
        {
            await adminClient.CreateTopicsAsync(topicNames.Select(name => new TopicSpecification
            {
                Name = name,
                NumPartitions = 1,
                ReplicationFactor = 1
            }));
        }
        catch (CreateTopicsException exception)
            when (exception.Results.Count > 0 &&
                  exception.Results.All(result =>
                      result.Error.Code == ErrorCode.NoError ||
                      result.Error.Code == ErrorCode.TopicAlreadyExists))
        {
        }
    }

    private void AssertKafkaEvents(IEnumerable<string> expectedTopics, Guid claimId)
    {
        using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
        {
            BootstrapServers = fixture.Kafka.GetBootstrapAddress(),
            GroupId = $"claims-e2e-{Guid.NewGuid():N}",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        }).Build();
        var expected = expectedTopics.ToHashSet(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        consumer.Subscribe(expected);

        var deadline = DateTime.UtcNow.AddSeconds(25);
        while (!expected.IsSubsetOf(seen) && DateTime.UtcNow < deadline)
        {
            var message = consumer.Consume(TimeSpan.FromSeconds(1));
            if (message?.Message.Key == claimId.ToString("D"))
                seen.Add(message.Topic);
        }

        Assert.True(expected.IsSubsetOf(seen), $"Missing Kafka topics: {string.Join(", ", expected.Except(seen))}");
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        object? body,
        string role,
        string userId,
        string markets,
        string? idempotencyKey)
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        request.Headers.Add("X-User-Role", role);
        request.Headers.Add("X-User-Id", userId);
        request.Headers.Add("X-Market-Codes", markets);
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
            request.Headers.Add("Idempotency-Key", idempotencyKey);

        return await client.SendAsync(request);
    }

    private static async Task<ClaimDetailsDto> ReadClaimAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<ClaimDetailsDto>(JsonOptions)
        ?? throw new InvalidOperationException("The API returned an empty claim response.");

    private static ClaimsDbContext CreateDbContext(string postgresConnectionString) =>
        new(new DbContextOptionsBuilder<ClaimsDbContext>()
            .UseNpgsql(postgresConnectionString)
            .Options);

    private sealed class ClaimsApiFactory : WebApplicationFactory<global::Program>
    {
        private readonly string _postgresConnectionString;
        private readonly KafkaContainer _kafka;
        private readonly string? _previousClaimsConnection =
            Environment.GetEnvironmentVariable("ConnectionStrings__claims");
        private readonly string? _previousKafkaConnection =
            Environment.GetEnvironmentVariable("ConnectionStrings__kafka");

        public ClaimsApiFactory(string postgresConnectionString, KafkaContainer kafka)
        {
            _postgresConnectionString = postgresConnectionString;
            _kafka = kafka;
            Environment.SetEnvironmentVariable("ConnectionStrings__claims", postgresConnectionString);
            Environment.SetEnvironmentVariable("ConnectionStrings__kafka", kafka.GetBootstrapAddress());
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(Environments.Development);
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:claims"] = _postgresConnectionString,
                    ["ConnectionStrings:kafka"] = _kafka.GetBootstrapAddress()
                }));
        }

        protected override void Dispose(bool disposing)
        {
            try
            {
                base.Dispose(disposing);
            }
            finally
            {
                Environment.SetEnvironmentVariable("ConnectionStrings__claims", _previousClaimsConnection);
                Environment.SetEnvironmentVariable("ConnectionStrings__kafka", _previousKafkaConnection);
            }
        }
    }
}
