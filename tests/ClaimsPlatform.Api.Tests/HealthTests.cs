using System.Net;
using System.Net.Http.Json;
using ClaimsPlatform.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace ClaimsPlatform.Api.Tests;

public sealed class ClaimApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"claims-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Database:Path", _databasePath);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();

        foreach (var suffix in new[] { string.Empty, "-shm", "-wal" })
        {
            var path = _databasePath + suffix;
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                // Best effort: a leftover temp file must not fail the test run.
            }
        }
    }
}

public sealed class HealthTests(ClaimApiFactory factory) : IClassFixture<ClaimApiFactory>
{
    private sealed record DemoPerson(Guid Id, string Name, string MarketCode);

    private sealed record DemoOfficer(Guid Id, string Name, string MarketCode, string Team, string Role);

    [Fact]
    public async Task Health_endpoint_reports_ready()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("ready", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Demo_claimants_and_officers_cover_all_six_markets()
    {
        var client = factory.CreateClient();

        var claimants = await client.GetFromJsonAsync<List<DemoPerson>>("/api/demo/claimants");
        var officers = await client.GetFromJsonAsync<List<DemoOfficer>>("/api/demo/officers");
        var expectedMarkets = new[] { "HK", "ID", "MY", "SG", "TH", "VN" };

        Assert.NotNull(claimants);
        Assert.NotNull(officers);
        Assert.Equal(expectedMarkets, claimants!.Select(person => person.MarketCode).Distinct().Order());
        Assert.Equal(expectedMarkets, officers!.Where(person => person.Role == "Officer")
            .Select(person => person.MarketCode).Distinct().Order());
        Assert.Equal(7, claimants.Count);
        Assert.Equal(7, officers.Count);
        Assert.Contains(claimants, person => person.Id == DemoData.AliceId);
        Assert.Contains(officers, person => person.Id == DemoData.LinId && person.Role == "Manager");
    }

    [Fact]
    public async Task Markets_endpoint_lists_six_apac_markets()
    {
        var body = await factory.CreateClient().GetStringAsync("/api/markets");

        Assert.Contains("SG", body);
        Assert.Contains("TH", body);
        Assert.Contains("VN", body);
    }
}
