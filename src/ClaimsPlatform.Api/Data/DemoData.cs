using ClaimsPlatform.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Data;

/// <summary>
/// Deterministic seed data. IDs are fixed so they can be used in Swagger, curl and the UI.
/// Seeding only runs when the relevant tables are empty, so restarts are stable.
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
        if (!await db.Claimants.AnyAsync(cancellationToken))
        {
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

        if (await db.Claims.AnyAsync(cancellationToken))
        {
            return;
        }

        var alice = await db.Claimants.SingleAsync(x => x.Id == AliceId, cancellationToken);
        var bob = await db.Claimants.SingleAsync(x => x.Id == BobId, cancellationToken);
        var carol = await db.Claimants.SingleAsync(x => x.Id == CarolId, cancellationToken);
        var chen = await db.Officers.SingleAsync(x => x.Id == ChenId, cancellationToken);
        var devi = await db.Officers.SingleAsync(x => x.Id == DeviId, cancellationToken);

        var claims = new List<Claim>();

        var submitted = Claim.Create(
            alice,
            "SG",
            ClaimType.Motor,
            new DateOnly(2026, 11, 27),
            "Rear-ended at a traffic light on Orchard Road. Bumper and boot damaged.",
            4200m,
            At(2026, 11, 28, 9, 15),
            ClaimId(1));
        claims.Add(submitted);

        var underReview = Claim.Create(
            alice,
            "SG",
            ClaimType.Property,
            new DateOnly(2026, 11, 24),
            "Water damage to the kitchen ceiling after a pipe burst.",
            18500m,
            At(2026, 11, 25, 2, 10),
            ClaimId(2));
        underReview.Assign(chen, At(2026, 11, 26, 4, 30));
        claims.Add(underReview);

        var awaitingInformation = Claim.Create(
            bob,
            "TH",
            ClaimType.Motor,
            new DateOnly(2026, 11, 29),
            "Front bumper and headlight damage after a collision in heavy rain.",
            26000m,
            At(2026, 11, 30, 6, 40),
            ClaimId(3));
        awaitingInformation.Assign(devi, At(2026, 12, 1, 3, 20));
        awaitingInformation.RequestInformation(
            devi,
            "Please provide the workshop repair quote and photos of the damage.",
            At(2026, 12, 1, 4, 0));
        claims.Add(awaitingInformation);

        var assessed = Claim.Create(
            bob,
            "TH",
            ClaimType.Property,
            new DateOnly(2026, 11, 20),
            "Storm damage to roof tiles and ceiling panel in the guest room.",
            120000m,
            At(2026, 11, 21, 8, 0),
            ClaimId(4));
        assessed.Assign(devi, At(2026, 11, 22, 2, 15));
        assessed.Assess(
            devi,
            95000m,
            "Roof inspection confirms storm damage. Repair quotation accepted at THB 95,000.",
            At(2026, 12, 2, 5, 45));
        claims.Add(assessed);

        var settled = Claim.Create(
            alice,
            "SG",
            ClaimType.Motor,
            new DateOnly(2026, 11, 16),
            "Windscreen cracked by road debris on the expressway.",
            9800m,
            At(2026, 11, 18, 1, 30),
            ClaimId(5));
        settled.Assign(chen, At(2026, 11, 18, 3, 0));
        settled.Assess(
            chen,
            8500m,
            "Windscreen replacement quote verified. Excess deducted.",
            At(2026, 11, 19, 6, 10));
        settled.Decide(
            chen,
            DecisionOutcome.Settled,
            "Liability accepted. Settlement approved at the assessed amount.",
            At(2026, 11, 20, 2, 0));
        claims.Add(settled);

        var rejected = Claim.Create(
            carol,
            "SG",
            ClaimType.Property,
            new DateOnly(2026, 11, 12),
            "Damage to a garden fence reported three weeks after the storm.",
            40000m,
            At(2026, 11, 15, 7, 20),
            ClaimId(6));
        rejected.Assign(chen, At(2026, 11, 16, 1, 0));
        rejected.Assess(
            chen,
            0m,
            "Damage predates the reported storm and is not covered by the policy period.",
            At(2026, 11, 17, 3, 30));
        rejected.Decide(
            chen,
            DecisionOutcome.Rejected,
            "Claim falls outside the policy period and the damage is pre-existing.",
            At(2026, 11, 18, 2, 15));
        claims.Add(rejected);

        db.Claims.AddRange(claims);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Guid ClaimId(int sequence) =>
        Guid.Parse($"aaaaaaaa-0000-0000-0000-{sequence:000000000000}");

    private static DateTimeOffset At(int year, int month, int day, int hour, int minute) =>
        new(year, month, day, hour, minute, 0, TimeSpan.Zero);
}
