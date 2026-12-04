using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Domain.Common;

namespace ClaimsPlatform.Infrastructure.Persistence;

public sealed class UnitOfWork(ClaimsDbContext dbContext) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        var aggregates = dbContext.ChangeTracker
            .Entries<AggregateRoot>()
            .Select(entry => entry.Entity)
            .ToArray();
        var outboxMessages = aggregates
            .SelectMany(aggregate => aggregate.DomainEvents)
            .Select(OutboxMessage.FromDomainEvent)
            .ToArray();

        dbContext.OutboxMessages.AddRange(outboxMessages);
        var savedCount = await dbContext.SaveChangesAsync(cancellationToken);
        foreach (var aggregate in aggregates)
            aggregate.ClearDomainEvents();

        return savedCount;
    }
}
