using ClaimsPlatform.Application.Models;

namespace ClaimsPlatform.Application.Interfaces;

public interface IIdempotencyStore
{
    Task<IdempotencyEntry?> GetAsync(string key, CancellationToken cancellationToken);

    Task<bool> TryStoreAsync(
        string key,
        IdempotencyEntry entry,
        CancellationToken cancellationToken);

    Task CompleteAsync(
        string key,
        IdempotencyEntry entry,
        CancellationToken cancellationToken);

    Task RemoveAsync(
        string key,
        string requestHash,
        CancellationToken cancellationToken);
}
