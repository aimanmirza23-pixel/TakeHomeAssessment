using ClaimsPlatform.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ClaimsPlatform.Infrastructure.Persistence;

public sealed class OutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxDispatcher> logger) : BackgroundService
{
    private const int BatchSize = 20;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var dispatchedCount = await DispatchBatchAsync(stoppingToken);
                if (dispatchedCount == 0)
                    await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Outbox dispatch batch failed.");
                await Task.Delay(PollInterval, stoppingToken);
            }
        }
    }

    private async Task<int> DispatchBatchAsync(CancellationToken cancellationToken)
    {
        var dispatchedCount = 0;
        for (var index = 0; index < BatchSize; index++)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
            var now = DateTime.UtcNow;
            var candidateId = await dbContext.OutboxMessages
                .Where(message =>
                    message.PublishedAt == null &&
                    message.NextAttemptAt <= now &&
                    (message.LockedUntil == null || message.LockedUntil <= now))
                .OrderBy(message => message.OccurredAt)
                .Select(message => message.EventId)
                .FirstOrDefaultAsync(cancellationToken);

            if (candidateId == Guid.Empty)
                break;

            var lockedUntil = now.Add(LockDuration);
            var acquired = await dbContext.OutboxMessages
                .Where(message =>
                    message.EventId == candidateId &&
                    message.PublishedAt == null &&
                    message.NextAttemptAt <= now &&
                    (message.LockedUntil == null || message.LockedUntil <= now))
                .ExecuteUpdateAsync(
                    updates => updates.SetProperty(message => message.LockedUntil, lockedUntil),
                    cancellationToken);

            if (acquired == 0)
                continue;

            var outboxMessage = await dbContext.OutboxMessages
                .SingleAsync(message => message.EventId == candidateId, cancellationToken);
            var eventPublisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

            try
            {
                await eventPublisher.PublishAsync(
                    outboxMessage.ToIntegrationEventMessage(),
                    cancellationToken);
                outboxMessage.MarkPublished(DateTime.UtcNow);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                outboxMessage.RecordFailure(exception.Message, DateTime.UtcNow);
                logger.LogError(
                    exception,
                    "Outbox event {EventId} ({EventType}) failed to publish; retry scheduled.",
                    outboxMessage.EventId,
                    outboxMessage.EventType);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            dispatchedCount++;
        }

        return dispatchedCount;
    }
}
