using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;

namespace ClaimsPlatform.Api.Tests;

public sealed class OfficerApiTests(ClaimApiFactory factory) : IClassFixture<ClaimApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private HttpClient Client => factory.CreateClient();

    [Fact]
    public async Task Queue_filters_by_market_and_unassigned_state()
    {
        var thaiClaims = await Client.GetFromJsonAsync<List<ClaimSummary>>(
            "/api/claims?marketCode=TH", JsonOptions);

        Assert.NotEmpty(thaiClaims!);
        Assert.All(thaiClaims!, claim => Assert.Equal("TH", claim.MarketCode));

        var unassigned = await Client.GetFromJsonAsync<List<ClaimSummary>>(
            "/api/claims?unassigned=true", JsonOptions);

        Assert.All(unassigned!, claim => Assert.Null(claim.AssignedOfficerName));
    }

    [Fact]
    public async Task Queue_returns_the_latest_claims_first()
    {
        await CreateClaimAsync(market: "SG");

        var claims = await Client.GetFromJsonAsync<List<ClaimSummary>>(
            "/api/claims?marketCode=SG&unassigned=true", JsonOptions);

        Assert.NotEmpty(claims!);
        Assert.Equal(
            claims!.OrderByDescending(claim => claim.ReportedAt).Select(claim => claim.Id),
            claims!.Select(claim => claim.Id));
    }

    [Fact]
    public async Task Officer_can_pick_up_assess_and_settle_a_claim()
    {
        var claim = await CreateClaimAsync();

        var assigned = await PostAsync<ClaimDetail>(
            $"/api/claims/{claim.Id}/assign",
            new AssignClaimBody(DemoData.ChenId));

        Assert.Equal(HttpStatusCode.OK, assigned.Status);
        Assert.Equal(ClaimStatus.UnderReview, assigned.Body!.Status);
        Assert.Equal("Chen Wei", assigned.Body.AssignedOfficer!.Name);

        var assessed = await PostAsync<ClaimDetail>(
            $"/api/claims/{claim.Id}/assess",
            new AssessClaimBody(DemoData.ChenId, 2500m, "Repair quote verified."));

        Assert.Equal(HttpStatusCode.OK, assessed.Status);
        Assert.Equal(ClaimStatus.Assessed, assessed.Body!.Status);
        Assert.Equal(2500m, assessed.Body.Assessment!.AssessedAmount);

        var decided = await PostAsync<ClaimDetail>(
            $"/api/claims/{claim.Id}/decide",
            new DecideClaimBody(DemoData.ChenId, DecisionOutcome.Settled, "Settlement approved."));

        Assert.Equal(HttpStatusCode.OK, decided.Status);
        Assert.Equal(ClaimStatus.Settled, decided.Body!.Status);
        Assert.Equal(DecisionOutcome.Settled, decided.Body.Decision!.Outcome);

        var claimantClaims = await Client.GetFromJsonAsync<List<ClaimSummary>>(
            $"/api/claimants/{DemoData.AliceId}/claims", JsonOptions);
        Assert.Contains(claimantClaims!, item => item.Id == claim.Id && item.Status == ClaimStatus.Settled);
    }

    [Fact]
    public async Task A_claim_cannot_be_picked_up_twice()
    {
        var claim = await CreateClaimAsync();
        await PostAsync<ClaimDetail>($"/api/claims/{claim.Id}/assign", new AssignClaimBody(DemoData.ChenId));

        var second = await PostAsync<ClaimDetail>(
            $"/api/claims/{claim.Id}/assign", new AssignClaimBody(DemoData.ChenId));

        Assert.Equal(HttpStatusCode.Conflict, second.Status);
    }

    [Fact]
    public async Task Officer_from_another_market_cannot_pick_up_the_claim()
    {
        var claim = await CreateClaimAsync(market: "SG");

        var response = await PostAsync<ClaimDetail>(
            $"/api/claims/{claim.Id}/assign", new AssignClaimBody(DemoData.DeviId));

        Assert.Equal(HttpStatusCode.Forbidden, response.Status);
    }

    [Fact]
    public async Task Claim_cannot_be_assessed_before_it_is_picked_up()
    {
        var claim = await CreateClaimAsync();

        var response = await PostAsync<ClaimDetail>(
            $"/api/claims/{claim.Id}/assess",
            new AssessClaimBody(DemoData.ChenId, 1000m, "Should not work yet."));

        Assert.Equal(HttpStatusCode.Conflict, response.Status);
    }

    [Fact]
    public async Task Workload_lists_officers_and_unassigned_work()
    {
        var workload = await Client.GetFromJsonAsync<WorkloadSummary>("/api/workload", JsonOptions);

        Assert.NotNull(workload);
        Assert.Contains(workload!.Officers, officer => officer.Name == "Chen Wei");
        Assert.Contains(workload.Officers, officer => officer.Name == "Devi Nair");
        Assert.True(workload.Unassigned >= 0);
        Assert.True(workload.TotalOpen >= 1);
    }

    [Fact]
    public async Task Manager_summary_groups_exposure_by_market_and_currency()
    {
        var summary = await Client.GetFromJsonAsync<ManagerSummary>(
            "/api/manager/summary", JsonOptions);

        Assert.NotNull(summary);
        Assert.True(summary!.TotalClaims >= 6);
        Assert.Equal(summary.TotalClaims, summary.StatusCounts.Sum(count => count.Count));
        Assert.Contains(summary.ExposureByMarket, row => row.MarketCode == "SG" && row.Currency == "SGD");
        Assert.All(summary.ExposureByMarket, row => Assert.False(string.IsNullOrWhiteSpace(row.Currency)));
        Assert.Equal(
            summary.OpenClaims,
            summary.ExposureByMarket.Sum(row => row.OpenClaims));
    }

    private async Task<ClaimDetail> CreateClaimAsync(string market = "SG")
    {
        var claimantId = market == "TH" ? DemoData.BobId : DemoData.AliceId;
        var request = new SubmitClaimRequest(
            claimantId,
            market,
            ClaimType.Motor,
            new DateOnly(2026, 11, 29),
            $"Test incident {Guid.NewGuid():N}",
            3000m);

        var response = await Client.PostAsJsonAsync("/api/claims", request, JsonOptions);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ClaimDetail>(JsonOptions))!;
    }

    private async Task<(HttpStatusCode Status, T? Body)> PostAsync<T>(string url, object body)
    {
        var response = await Client.PostAsJsonAsync(url, body, JsonOptions);
        var payload = response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<T>(JsonOptions)
            : default;

        return (response.StatusCode, payload);
    }
}
