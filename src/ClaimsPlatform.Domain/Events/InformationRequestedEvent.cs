using ClaimsPlatform.Domain.Common;

namespace ClaimsPlatform.Domain.Events;

public sealed class InformationRequestedEvent : DomainEvent
{
    public Guid ClaimId { get; }
    public string MarketCode { get; }
    public Guid InformationRequestId { get; }
    public string Question { get; }
    public string RequestedByOfficerId { get; }

    public InformationRequestedEvent(
        Guid claimId,
        string marketCode,
        Guid informationRequestId,
        string question,
        string requestedByOfficerId)
    {
        ClaimId = claimId;
        MarketCode = marketCode;
        InformationRequestId = informationRequestId;
        Question = question;
        RequestedByOfficerId = requestedByOfficerId;
    }
}
