using ClaimsPlatform.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Data;

/// <summary>
/// Deterministic seed data. IDs are fixed so they can be used in Swagger, curl and the UI.
/// Seeding only runs when the database is empty, so restarts are stable.
/// </summary>
public static class DemoData
{
    public static Guid AliceId { get; } = Guid.Parse("11111111-1111-1111-1111-111111111001");
    public static Guid BobId { get; } = Guid.Parse("22222222-2222-2222-2222-222222222002");
    public static Guid ChenId { get; } = Guid.Parse("33333333-3333-3333-3333-333333333003");
    public static Guid DeviId { get; } = Guid.Parse("44444444-4444-4444-4444-444444444004");
    public static Guid LinId { get; } = Guid.Parse("55555555-5555-5555-5555-555555555005");
    public static Guid CarolId { get; } = Guid.Parse("66666666-6666-6666-6666-666666666006");

    public static async Task SeedAsync(ClaimsDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Claimants.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Claimants.AddRange(
            new Claimant
            {
                Id = AliceId,
                Name = "Alice Tan",
                Email = "alice.tan@example.test",
                MarketCode = "SG"
            },
            new Claimant
            {
                Id = BobId,
                Name = "Bob Lim",
                Email = "bob.lim@example.test",
                MarketCode = "TH"
            },
            new Claimant
            {
                Id = CarolId,
                Name = "Carol Wong",
                Email = "carol.wong@example.test",
                MarketCode = "SG"
            });

        db.Officers.AddRange(
            new Officer
            {
                Id = ChenId,
                Name = "Chen Wei",
                MarketCode = "SG",
                Team = "Motor SG",
                Role = "Officer"
            },
            new Officer
            {
                Id = DeviId,
                Name = "Devi Nair",
                MarketCode = "TH",
                Team = "Property TH",
                Role = "Officer"
            },
            new Officer
            {
                Id = LinId,
                Name = "Lin Zhao",
                MarketCode = "SG",
                Team = "APAC Claims",
                Role = "Manager"
            });

        await db.SaveChangesAsync(cancellationToken);
    }
}
