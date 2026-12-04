using ClaimsPlatform.Domain.Entities;
using ClaimsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Infrastructure.Persistence;

public sealed class DatabaseInitializer(ClaimsDbContext dbContext)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var markets = await dbContext.Markets
            .AsNoTracking()
            .OrderBy(market => market.Code)
            .ToListAsync(cancellationToken);

        foreach (var market in markets)
        {
            var referenceNumber = $"{market.Code}-M-DEMO-0001";
            if (await dbContext.Claims.AnyAsync(
                    claim => claim.ReferenceNumber == referenceNumber,
                    cancellationToken))
            {
                continue;
            }

            var claimant = new Claimant(
                $"Sample Claimant {market.Name}",
                $"sample.claimant.{market.Code.ToLowerInvariant()}@example.test",
                market.Code,
                "+0000000000");
            var claim = Claim.Submit(
                market.Code,
                ClaimType.Motor,
                claimant.Id,
                DateTime.UtcNow.Date.AddDays(-14),
                $"Sample motor claim for {market.Name}.",
                5_000m,
                referenceNumber);
            claim.ClearDomainEvents();

            await dbContext.Claimants.AddAsync(claimant, cancellationToken);
            await dbContext.Claims.AddAsync(claim, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
