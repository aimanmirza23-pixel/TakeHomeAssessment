using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimsPlatform.Api.Tests;

public sealed class OutboxTests(ClaimApiFactory factory) : IClassFixture<ClaimApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Submitting_a_claim_stages_an_event_in_the_same_transaction()
    {
        var claim = await CreateClaimAsync();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();

        var message = await db.Outbox
            .AsNoTracking()
            .Where(item => item.Type == "claim.submitted" && item.Payload.Contains(claim.Id.ToString()))
            .SingleOrDefaultAsync();

        Assert.NotNull(message);
        Assert.Contains(claim.ReferenceNumber, message!.Payload);
        Assert.Contains("SG", message.Payload);
    }

    [Fact]
    public async Task Dispatcher_marks_pending_events_as_published()
    {
        var claim = await CreateClaimAsync();

        Guid messageId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
            messageId = await db.Outbox
                .Where(item => item.Type == "claim.submitted" && item.Payload.Contains(claim.Id.ToString()))
                .Select(item => item.Id)
                .SingleAsync();
        }

        var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
        var published = false;

        while (!published && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(500);

            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
            published = await db.Outbox
                .AsNoTracking()
                .AnyAsync(item => item.Id == messageId && item.Published);
        }

        Assert.True(published, "The outbox dispatcher did not publish the event within 10 seconds.");
    }

    private async Task<ClaimDetail> CreateClaimAsync()
    {
        var request = new SubmitClaimRequest(
            DemoData.AliceId,
            "SG",
            ClaimType.Motor,
            new DateOnly(2026, 11, 29),
            $"Outbox incident {Guid.NewGuid():N}",
            1500m);

        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/claims", request, JsonOptions);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ClaimDetail>(JsonOptions))!;
    }
}
