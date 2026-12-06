using ClaimsPlatform.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Events;

/// <summary>
/// Polls the outbox and publishes unpublished events. Each batch is a fresh scope, so a
/// failed publish cannot poison the request pipeline.
/// </summary>
public sealed class OutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    IEventPublisher publisher,
    IConfiguration configuration,
    ILogger<OutboxDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seconds = Math.Max(1, configuration.GetValue("Events:DispatchSeconds", 2));
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(seconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Outbox dispatch loop failed");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task DispatchBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();

        var messages = await db.Outbox
            .Where(message => !message.Published && message.Attempts < 10)
            .OrderBy(message => message.OccurredAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
        {
            return;
        }

        foreach (var message in messages)
        {
            try
            {
                await publisher.PublishAsync(message, cancellationToken);
                message.Published = true;
                message.PublishedAt = DateTimeOffset.UtcNow;
                message.LastError = null;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                message.Attempts++;
                message.LastError = exception.Message.Length > 500
                    ? exception.Message[..500]
                    : exception.Message;

                logger.LogWarning(
                    exception,
                    "Failed to publish outbox event {EventType} {EventId}; attempt {Attempts}",
                    message.Type,
                    message.Id,
                    message.Attempts);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
