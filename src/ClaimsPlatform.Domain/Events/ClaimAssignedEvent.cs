using ClaimsPlatform.Domain.Common;

namespace ClaimsPlatform.Domain.Events;

public sealed class ClaimAssignedEvent : DomainEvent
{
    public Guid ClaimId { get; }
    public string MarketCode { get; }
    public string? PreviousOfficerId { get; }
    public string OfficerId { get; }

    public ClaimAssignedEvent(
        Guid claimId,
        string marketCode,
        string? previousOfficerId,
        string officerId)
    {
        ClaimId = claimId;
        MarketCode = marketCode;
        PreviousOfficerId = previousOfficerId;
        OfficerId = officerId;
    }
}
