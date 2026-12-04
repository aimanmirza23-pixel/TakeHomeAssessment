using ClaimsPlatform.Domain.Common;

namespace ClaimsPlatform.Domain.Events;

public sealed class LiabilityUpdatedEvent : DomainEvent
{
    public Guid ClaimId { get; }
    public string MarketCode { get; }
    public decimal OldAmount { get; }
    public decimal NewAmount { get; }

    public LiabilityUpdatedEvent(Guid claimId, string marketCode, decimal oldAmount, decimal newAmount)
    {
        ClaimId = claimId;
        MarketCode = marketCode;
        OldAmount = oldAmount;
        NewAmount = newAmount;
    }
}
