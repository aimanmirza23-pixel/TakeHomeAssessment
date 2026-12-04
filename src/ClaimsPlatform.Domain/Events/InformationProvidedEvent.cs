using ClaimsPlatform.Domain.Common;

namespace ClaimsPlatform.Domain.Events;

public sealed class InformationProvidedEvent : DomainEvent
{
    public Guid ClaimId { get; }
    public string MarketCode { get; }
    public Guid InformationRequestId { get; }

    public InformationProvidedEvent(Guid claimId, string marketCode, Guid informationRequestId)
    {
        ClaimId = claimId;
        MarketCode = marketCode;
        InformationRequestId = informationRequestId;
    }
}
