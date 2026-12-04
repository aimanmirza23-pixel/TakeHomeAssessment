using ClaimsPlatform.Domain.Common;
using ClaimsPlatform.Domain.Enums;

namespace ClaimsPlatform.Domain.Events;

public sealed class ClaimStatusChangedEvent : DomainEvent
{
    public Guid ClaimId { get; }
    public string MarketCode { get; }
    public ClaimStatus FromStatus { get; }
    public ClaimStatus ToStatus { get; }
    public string? ChangedBy { get; }

    public ClaimStatusChangedEvent(
        Guid claimId,
        string marketCode,
        ClaimStatus fromStatus,
        ClaimStatus toStatus,
        string? changedBy = null)
    {
        ClaimId = claimId;
        MarketCode = marketCode;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedBy = changedBy;
    }
}
