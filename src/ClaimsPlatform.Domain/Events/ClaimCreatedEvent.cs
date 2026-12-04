using ClaimsPlatform.Domain.Common;
using ClaimsPlatform.Domain.Enums;

namespace ClaimsPlatform.Domain.Events;

public sealed class ClaimCreatedEvent : DomainEvent
{
    public Guid ClaimId { get; }
    public string ReferenceNumber { get; }
    public string MarketCode { get; }
    public ClaimType Type { get; }
    public decimal EstimatedLiability { get; }
    public Guid ClaimantId { get; }

    public ClaimCreatedEvent(
        Guid claimId,
        string referenceNumber,
        string marketCode,
        ClaimType type,
        decimal estimatedLiability,
        Guid claimantId)
    {
        ClaimId = claimId;
        ReferenceNumber = referenceNumber;
        MarketCode = marketCode;
        Type = type;
        EstimatedLiability = estimatedLiability;
        ClaimantId = claimantId;
    }
}
