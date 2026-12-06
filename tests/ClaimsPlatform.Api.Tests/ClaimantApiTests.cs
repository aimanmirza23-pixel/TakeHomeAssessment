using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;
using ClaimsPlatform.Api.Endpoints;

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
    public async Task Claimant_can_submit_and_download_evidence_in_an_unrestricted_format()
    {
        using var form = CreateClaimForm();
        form.Add(new ByteArrayContent([0, 1, 2, 255]), "evidence", "damage.unusual-format");

        var response = await Client.PostAsync("/api/claims/with-evidence", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ClaimDetail>(JsonOptions);
        var evidence = Assert.Single(created!.Evidence);
        Assert.Equal("damage.unusual-format", evidence.FileName);
        Assert.Equal(4, evidence.Length);

        var download = await Client.GetAsync(evidence.DownloadUrl);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("application/octet-stream", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal("damage.unusual-format", download.Content.Headers.ContentDisposition?.FileNameStar);
        Assert.Equal(new byte[] { 0, 1, 2, 255 }, await download.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Claimant_can_attach_evidence_to_an_information_request_reply()
    {
        var client = Client;
        var createResponse = await client.PostAsJsonAsync(
            "/api/claims",
            new SubmitClaimRequest(
                DemoData.BobId,
                "TH",
                ClaimType.Motor,
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
                "Claim created for an evidence reply test.",
                1800m),
            JsonOptions);
        var claim = await createResponse.Content.ReadFromJsonAsync<ClaimDetail>(JsonOptions);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var assignResponse = await client.PostAsJsonAsync(
            $"/api/claims/{claim!.Id}/assign",
            new AssignClaimBody(DemoData.DeviId),
            JsonOptions);
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        var requestResponse = await client.PostAsJsonAsync(
            $"/api/claims/{claim.Id}/information-requests",
            new RequestInformationBody(DemoData.DeviId, "Please attach the repair quote."),
            JsonOptions);
        Assert.Equal(HttpStatusCode.OK, requestResponse.StatusCode);

        claim = await client.GetFromJsonAsync<ClaimDetail>($"/api/claims/{claim.Id}", JsonOptions);
        var openRequest = Assert.Single(claim!.InformationRequests, request => request.IsOpen);
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(DemoData.BobId.ToString()), "claimantId");
        form.Add(new StringContent(openRequest.Id.ToString()), "informationRequestId");
        form.Add(new StringContent("Workshop documents are attached."), "response");
        form.Add(new ByteArrayContent([4, 5, 6]), "evidence", "repair.quote");

        var response = await client.PostAsync(
            $"/api/claims/{claim.Id}/information-responses/with-evidence",
            form);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<ClaimDetail>(JsonOptions);
        var evidence = Assert.Single(updated!.Evidence);
        Assert.Equal(openRequest.Id, evidence.InformationRequestId);
        Assert.Equal("repair.quote", evidence.FileName);
    }

    [Fact]
    public async Task Evidence_upload_rejects_more_than_five_files_or_a_file_over_25_mb()
    {
        using var tooManyFiles = CreateClaimForm();
        for (var index = 0; index < ClaimEvidenceLimits.MaximumFilesPerClaim + 1; index++)
        {
            tooManyFiles.Add(new ByteArrayContent([1]), "evidence", $"file-{index}.dat");
        }

        var tooManyResponse = await Client.PostAsync("/api/claims/with-evidence", tooManyFiles);
        Assert.Equal(HttpStatusCode.BadRequest, tooManyResponse.StatusCode);

        using var tooLargeFile = CreateClaimForm();
        var oversizedContent = new byte[checked((int)ClaimEvidenceLimits.MaximumFileSizeBytes + 1)];
        tooLargeFile.Add(new ByteArrayContent(oversizedContent), "evidence", "oversized.dat");

        var tooLargeResponse = await Client.PostAsync("/api/claims/with-evidence", tooLargeFile);
        Assert.Equal(HttpStatusCode.BadRequest, tooLargeResponse.StatusCode);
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

    private static MultipartFormDataContent CreateClaimForm()
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent(DemoData.AliceId.ToString()), "claimantId");
        form.Add(new StringContent("SG"), "marketCode");
        form.Add(new StringContent("Motor"), "type");
        form.Add(new StringContent("2026-11-29"), "incidentDate");
        form.Add(new StringContent("Claim submitted with evidence."), "description");
        form.Add(new StringContent("2200"), "estimatedLiability");
        return form;
    }
}
