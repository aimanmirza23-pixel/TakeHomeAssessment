using ClaimsPlatform.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Data;

/// <summary>
/// Deterministic seed data. IDs are fixed so they can be used in Swagger, curl and the UI.
/// Missing fixed identities are added on startup; claims are seeded only once.
/// </summary>
public static class DemoData
{
    public static Guid AliceId { get; } = Guid.Parse("11111111-1111-1111-1111-111111111001");
    public static Guid BobId { get; } = Guid.Parse("22222222-2222-2222-2222-222222222002");
    public static Guid ChenId { get; } = Guid.Parse("33333333-3333-3333-3333-333333333003");
    public static Guid DeviId { get; } = Guid.Parse("44444444-4444-4444-4444-444444444004");
    public static Guid LinId { get; } = Guid.Parse("55555555-5555-5555-5555-555555555005");
    public static Guid CarolId { get; } = Guid.Parse("66666666-6666-6666-6666-666666666006");
    public static Guid NadiaId { get; } = Guid.Parse("77777777-7777-7777-7777-777777777007");
    public static Guid WaiId { get; } = Guid.Parse("88888888-8888-8888-8888-888888888008");
    public static Guid DewiId { get; } = Guid.Parse("99999999-9999-9999-9999-999999999009");
    public static Guid MinhId { get; } = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static Guid AishaId { get; } = Guid.Parse("77777777-7777-7777-7777-777777777107");
    public static Guid MayaId { get; } = Guid.Parse("88888888-8888-8888-8888-888888888108");
    public static Guid AgusId { get; } = Guid.Parse("99999999-9999-9999-9999-999999999109");
    public static Guid LinhId { get; } = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    public static async Task SeedAsync(ClaimsDbContext db, CancellationToken cancellationToken = default)
    {
        var claimantSeeds = new[]
        {
            new Claimant { Id = AliceId, Name = "Alice Tan", Email = "alice.tan@example.test", MarketCode = "SG" },
            new Claimant { Id = BobId, Name = "Bob Lim", Email = "bob.lim@example.test", MarketCode = "TH" },
            new Claimant { Id = CarolId, Name = "Carol Wong", Email = "carol.wong@example.test", MarketCode = "SG" },
            new Claimant { Id = NadiaId, Name = "Nadia Ismail", Email = "nadia.ismail@example.test", MarketCode = "MY" },
            new Claimant { Id = WaiId, Name = "Wai Lam", Email = "wai.lam@example.test", MarketCode = "HK" },
            new Claimant { Id = DewiId, Name = "Dewi Putri", Email = "dewi.putri@example.test", MarketCode = "ID" },
            new Claimant { Id = MinhId, Name = "Minh Tran", Email = "minh.tran@example.test", MarketCode = "VN" }
        };
        var existingClaimantIds = await db.Claimants
            .Select(claimant => claimant.Id)
            .ToHashSetAsync(cancellationToken);
        db.Claimants.AddRange(claimantSeeds.Where(claimant => !existingClaimantIds.Contains(claimant.Id)));

        var officerSeeds = new[]
        {
            new Officer { Id = ChenId, Name = "Chen Wei", MarketCode = "SG", Team = "Motor SG", Role = "Officer" },
            new Officer { Id = DeviId, Name = "Devi Nair", MarketCode = "TH", Team = "Property TH", Role = "Officer" },
            new Officer { Id = AishaId, Name = "Aisha Rahman", MarketCode = "MY", Team = "Motor MY", Role = "Officer" },
            new Officer { Id = MayaId, Name = "Maya Chan", MarketCode = "HK", Team = "Property HK", Role = "Officer" },
            new Officer { Id = AgusId, Name = "Agus Santoso", MarketCode = "ID", Team = "Motor ID", Role = "Officer" },
            new Officer { Id = LinhId, Name = "Linh Nguyen", MarketCode = "VN", Team = "Property VN", Role = "Officer" },
            new Officer { Id = LinId, Name = "Lin Zhao", MarketCode = "SG", Team = "APAC Claims", Role = "Manager" }
        };
        var existingOfficerIds = await db.Officers
            .Select(officer => officer.Id)
            .ToHashSetAsync(cancellationToken);
        db.Officers.AddRange(officerSeeds.Where(officer => !existingOfficerIds.Contains(officer.Id)));
        await db.SaveChangesAsync(cancellationToken);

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
