using System.Collections.Concurrent;
using System.Threading.Channels;

namespace ClaimsPlatform.Api.Events;

/// <summary>
/// In-process fan-out for live claim updates. SSE subscribers can follow a claim or the portfolio;
/// a publish never blocks the request that made the change. Multi-instance deployments would
/// replace this with a backplane (Redis, Postgres LISTEN/NOTIFY) without changing the contract.
/// </summary>
public sealed class ClaimEventHub
{
    private sealed record Subscription(Channel<Guid> Channel);

    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, Subscription>> _subscriptions = new();
    private readonly ConcurrentDictionary<Guid, Subscription> _portfolioSubscriptions = new();

    public (Guid SubscriptionId, ChannelReader<Guid> Reader) Subscribe(Guid claimId)
    {
        var subscriptionId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

        var forClaim = _subscriptions.GetOrAdd(claimId, _ => new ConcurrentDictionary<Guid, Subscription>());
        forClaim[subscriptionId] = new Subscription(channel);

        return (subscriptionId, channel.Reader);
    }

    public (Guid SubscriptionId, ChannelReader<Guid> Reader) SubscribePortfolio()
    {
        var subscriptionId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

        _portfolioSubscriptions[subscriptionId] = new Subscription(channel);
        return (subscriptionId, channel.Reader);
    }

    public void Unsubscribe(Guid claimId, Guid subscriptionId)
    {
        if (!_subscriptions.TryGetValue(claimId, out var forClaim))
        {
            return;
        }

        if (forClaim.TryRemove(subscriptionId, out var subscription))
        {
            subscription.Channel.Writer.TryComplete();
        }

        if (forClaim.IsEmpty)
        {
            _subscriptions.TryRemove(claimId, out _);
        }
    }

    public void UnsubscribePortfolio(Guid subscriptionId)
    {
        if (_portfolioSubscriptions.TryRemove(subscriptionId, out var subscription))
        {
            subscription.Channel.Writer.TryComplete();
        }
    }

    public void Publish(Guid claimId)
    {
        if (_subscriptions.TryGetValue(claimId, out var forClaim))
        {
            foreach (var subscription in forClaim.Values)
            {
                subscription.Channel.Writer.TryWrite(claimId);
            }
        }

        foreach (var subscription in _portfolioSubscriptions.Values)
        {
            subscription.Channel.Writer.TryWrite(claimId);
        }
    }
}
