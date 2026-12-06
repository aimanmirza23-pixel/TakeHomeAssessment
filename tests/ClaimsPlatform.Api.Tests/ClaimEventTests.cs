using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;

namespace ClaimsPlatform.Api.Tests;

public sealed class ClaimEventTests(ClaimApiFactory factory) : IClassFixture<ClaimApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Stream_emits_claim_updated_when_the_claim_changes()
    {
        using var client = factory.CreateClient();
        var claim = await CreateClaimAsync(client);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/claims/{claim.Id}/events");

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        var assign = await client.PostAsJsonAsync(
            $"/api/claims/{claim.Id}/assign",
            new AssignClaimBody(DemoData.ChenId),
            JsonOptions);

        assign.EnsureSuccessStatusCode();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var sawUpdate = false;

        while (!timeout.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(timeout.Token);
            if (line is null)
            {
                break;
            }

            if (line.StartsWith("event: claim-updated", StringComparison.Ordinal))
            {
                sawUpdate = true;
                break;
            }
        }

        Assert.True(sawUpdate, "The stream did not emit claim-updated within 15 seconds.");
    }

    [Fact]
    public async Task Portfolio_stream_notifies_staff_when_a_new_claim_is_submitted()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/events/claims");
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        var claim = await CreateClaimAsync(client);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        string? eventData = null;

        while (!timeout.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(timeout.Token);
            if (line is null)
            {
                break;
            }

            if (line.StartsWith("data: ", StringComparison.Ordinal))
            {
                eventData = line["data: ".Length..];
                break;
            }
        }

        Assert.NotNull(eventData);
        Assert.Contains(claim.Id.ToString(), eventData);
    }

    [Fact]
    public async Task Stream_returns_not_found_for_an_unknown_claim()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/claims/{Guid.NewGuid()}/events");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<ClaimDetail> CreateClaimAsync(HttpClient client)
    {
        var request = new SubmitClaimRequest(
            DemoData.AliceId,
            "SG",
            ClaimType.Motor,
            new DateOnly(2026, 12, 1),
            $"Live update incident {Guid.NewGuid():N}",
            1800m);

        var response = await client.PostAsJsonAsync("/api/claims", request, JsonOptions);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ClaimDetail>(JsonOptions))!;
    }
}
