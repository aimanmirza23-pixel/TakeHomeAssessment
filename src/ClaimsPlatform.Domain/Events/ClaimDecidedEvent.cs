using ClaimsPlatform.Domain.Common;
using ClaimsPlatform.Domain.Enums;

namespace ClaimsPlatform.Domain.Events;

public sealed class ClaimDecidedEvent : DomainEvent
{
    public Guid ClaimId { get; }
    public string MarketCode { get; }
    public DecisionOutcome Outcome { get; }
    public decimal Amount { get; }
    public string DecidedByOfficerId { get; }

    public ClaimDecidedEvent(
        Guid claimId,
        string marketCode,
        DecisionOutcome outcome,
        decimal amount,
        string decidedByOfficerId)
    {
        ClaimId = claimId;
        MarketCode = marketCode;
        Outcome = outcome;
        Amount = amount;
        DecidedByOfficerId = decidedByOfficerId;
    }
}
