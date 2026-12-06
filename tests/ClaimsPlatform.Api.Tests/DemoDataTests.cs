using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Tests;

public sealed class DemoDataTests
{
    [Fact]
    public async Task Seed_adds_missing_identities_to_an_existing_database_idempotently()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ClaimsDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new ClaimsDbContext(options);
        await db.Database.EnsureCreatedAsync();
        db.Claimants.Add(new Claimant
        {
            Id = DemoData.AliceId,
            Name = "Alice Tan",
            Email = "alice.tan@example.test",
            MarketCode = "SG"
        });
        db.Officers.Add(new Officer
        {
            Id = DemoData.ChenId,
            Name = "Chen Wei",
            MarketCode = "SG",
            Team = "Motor SG",
            Role = "Officer"
        });
        await db.SaveChangesAsync();

        await DemoData.SeedAsync(db);

        Assert.Equal(7, await db.Claimants.CountAsync());
        Assert.Equal(7, await db.Officers.CountAsync());
        Assert.Equal(6, await db.Claims.CountAsync());

        await DemoData.SeedAsync(db);

        Assert.Equal(7, await db.Claimants.CountAsync());
        Assert.Equal(7, await db.Officers.CountAsync());
        Assert.Equal(6, await db.Claims.CountAsync());
    }
}
