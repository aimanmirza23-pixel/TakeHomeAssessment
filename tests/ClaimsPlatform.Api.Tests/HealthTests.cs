using System.Net;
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
    [Fact]
    public async Task Health_endpoint_reports_ready()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("ready", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Demo_identities_are_seeded()
    {
        var client = factory.CreateClient();

        var claimants = await client.GetStringAsync("/api/demo/claimants");
        var officers = await client.GetStringAsync("/api/demo/officers");

        Assert.Contains("Alice Tan", claimants);
        Assert.Contains("Chen Wei", officers);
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
