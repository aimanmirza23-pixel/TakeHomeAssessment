using ClaimsPlatform.Application.Models;

namespace ClaimsPlatform.Application.Interfaces;

public interface IEventPublisher
{
    Task PublishAsync(
        IntegrationEventMessage integrationEvent,
        CancellationToken cancellationToken);
}
