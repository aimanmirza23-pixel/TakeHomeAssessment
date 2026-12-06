using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;

namespace ClaimsPlatform.Api.Tests;

public sealed class ClaimantApiTests(ClaimApiFactory factory) : IClassFixture<ClaimApiFactory>
{
    private static readonly Guid SeededClaimWithOpenRequest =
        Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private HttpClient Client => factory.CreateClient();

    [Fact]
    public async Task Claimant_can_submit_and_track_a_claim()
    {
        var request = new SubmitClaimRequest(
            DemoData.AliceId,
            "SG",
            ClaimType.Motor,
            new DateOnly(2026, 11, 29),
            "Scratched the rear door while parking in a multi-storey car park.",
            2200m);

        var response = await Client.PostAsJsonAsync("/api/claims", request, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ClaimDetail>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(ClaimStatus.Submitted, created!.Status);
        Assert.StartsWith("CLM-SG-", created.ReferenceNumber);
        Assert.Equal("Alice Tan", created.Claimant.Name);

        var fetched = await Client.GetFromJsonAsync<ClaimDetail>(
            $"/api/claims/{created.Id}", JsonOptions);
        Assert.Equal(created.ReferenceNumber, fetched!.ReferenceNumber);

        var list = await Client.GetFromJsonAsync<List<ClaimSummary>>(
            $"/api/claimants/{DemoData.AliceId}/claims", JsonOptions);
        Assert.Contains(list!, claim => claim.Id == created.Id);
    }

    [Fact]
    public async Task Claimant_can_submit_a_claim_for_an_incident_in_another_market()
    {
        var request = new SubmitClaimRequest(
            DemoData.AliceId,
            "TH",
            ClaimType.Motor,
            new DateOnly(2026, 11, 29),
            "Travel incident in Thailand.",
            1000m);

        var response = await Client.PostAsJsonAsync("/api/claims", request, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ClaimDetail>(JsonOptions);
        Assert.Equal("TH", created!.MarketCode);
        Assert.Equal("THB", created.Currency);
        Assert.StartsWith("CLM-TH-", created.ReferenceNumber);
    }

    [Fact]
    public async Task Claimant_can_answer_an_information_request()
    {
        var claim = await Client.GetFromJsonAsync<ClaimDetail>(
            $"/api/claims/{SeededClaimWithOpenRequest}", JsonOptions);
        var openRequest = Assert.Single(claim!.InformationRequests, request => request.IsOpen);

        var body = new ProvideInformationBody(
            DemoData.BobId,
            openRequest.Id,
            "Workshop quote for THB 26,000 attached, with photos of the bumper and headlight.");

        var response = await Client.PostAsJsonAsync(
            $"/api/claims/{SeededClaimWithOpenRequest}/information-responses", body, JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<ClaimDetail>(JsonOptions);
        Assert.Equal(ClaimStatus.UnderReview, updated!.Status);
        Assert.Contains(updated.InformationRequests, request => request.Id == openRequest.Id && !request.IsOpen);
        Assert.Contains(updated.Timeline, entry => entry.Event == "Information provided");
    }

    [Fact]
    public async Task Another_claimant_cannot_answer_the_information_request()
    {
        var claim = await Client.GetFromJsonAsync<ClaimDetail>(
            $"/api/claims/{SeededClaimWithOpenRequest}", JsonOptions);
        var openRequest = Assert.Single(claim!.InformationRequests, request => request.IsOpen);

        var body = new ProvideInformationBody(
            DemoData.AliceId,
            openRequest.Id,
            "This is not my claim.");

        var response = await Client.PostAsJsonAsync(
            $"/api/claims/{SeededClaimWithOpenRequest}/information-responses", body, JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Claimant_list_is_scoped_to_that_claimant()
    {
        var list = await Client.GetFromJsonAsync<List<ClaimSummary>>(
            $"/api/claimants/{DemoData.AliceId}/claims", JsonOptions);

        Assert.NotNull(list);
        Assert.NotEmpty(list!);
        Assert.All(list!, claim => Assert.Equal("Alice Tan", claim.ClaimantName));
        Assert.DoesNotContain(list!, claim => claim.Id == SeededClaimWithOpenRequest);
    }

    [Fact]
    public async Task Unknown_claim_returns_not_found()
    {
        var response = await Client.GetAsync($"/api/claims/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
