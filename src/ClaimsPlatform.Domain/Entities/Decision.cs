using ClaimsPlatform.Domain.Common;
using ClaimsPlatform.Domain.Enums;

namespace ClaimsPlatform.Domain.Entities;

public class Decision : Entity
{
    public Guid ClaimId { get; private set; }
    public DecisionOutcome Outcome { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string DecidedByOfficerId { get; private set; } = string.Empty;
    public DateTime DecidedAt { get; private set; }

    private Decision() { } // EF

    public Decision(
        Guid claimId,
        DecisionOutcome outcome,
        decimal amount,
        string reason,
        string decidedByOfficerId)
    {
        if (amount < 0)
            throw new ArgumentException("Decision amount cannot be negative", nameof(amount));
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reason is required", nameof(reason));
        if (string.IsNullOrWhiteSpace(decidedByOfficerId))
            throw new ArgumentException("Officer id is required", nameof(decidedByOfficerId));

        ClaimId = claimId;
        Outcome = outcome;
        Amount = amount;
        Reason = reason.Trim();
        DecidedByOfficerId = decidedByOfficerId;
        DecidedAt = DateTime.UtcNow;
    }
}
