using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Application.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClaimsPlatform.Infrastructure.Persistence;

public sealed class IdempotencyStore(ClaimsDbContext dbContext) : IIdempotencyStore
{
    public async Task<IdempotencyEntry?> GetAsync(
        string key,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var record = await dbContext.IdempotencyRecords
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Key == key && item.ExpiresAt > now,
                cancellationToken);

        return record is null
            ? null
            : new IdempotencyEntry(
                record.RequestHash,
                record.ResponseStatusCode,
                record.ResponseBody,
                record.ExpiresAt);
    }

    public async Task<bool> TryStoreAsync(
        string key,
        IdempotencyEntry entry,
        CancellationToken cancellationToken)
    {
        await dbContext.IdempotencyRecords
            .Where(record => record.Key == key && record.ExpiresAt <= DateTimeOffset.UtcNow)
            .ExecuteDeleteAsync(cancellationToken);

        var record = new IdempotencyRecord
        {
            Key = key,
            RequestHash = entry.RequestHash,
            ResponseStatusCode = entry.ResponseStatusCode,
            ResponseBody = entry.ResponseBody,
            ExpiresAt = entry.ExpiresAt
        };
        await dbContext.IdempotencyRecords.AddAsync(record, cancellationToken);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.GetBaseException() is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            dbContext.Entry(record).State = EntityState.Detached;
            return false;
        }
    }

    public async Task CompleteAsync(
        string key,
        IdempotencyEntry entry,
        CancellationToken cancellationToken)
    {
        var updatedCount = await dbContext.IdempotencyRecords
            .Where(record => record.Key == key && record.RequestHash == entry.RequestHash)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(record => record.ResponseStatusCode, entry.ResponseStatusCode)
                    .SetProperty(record => record.ResponseBody, entry.ResponseBody)
                    .SetProperty(record => record.ExpiresAt, entry.ExpiresAt),
                cancellationToken);

        if (updatedCount != 1)
            throw new InvalidOperationException("The idempotency reservation could not be completed.");
    }

    public async Task RemoveAsync(
        string key,
        string requestHash,
        CancellationToken cancellationToken)
    {
        await dbContext.IdempotencyRecords
            .Where(record => record.Key == key && record.RequestHash == requestHash)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
