using ClaimsPlatform.Api.Domain;

namespace ClaimsPlatform.Api.Events;

/// <summary>
/// The event catalogue. Payloads are deliberately small: consumers can fetch the claim
/// from the API if they need more, which avoids duplicating the read model into every event.
/// </summary>
public static class ClaimEvents
{
    public static OutboxMessage Submitted(Claim claim) =>
        OutboxMessage.Create("claim.submitted", new
        {
            claimId = claim.Id,
            claim.ReferenceNumber,
            claim.MarketCode
        });

    public static OutboxMessage Assigned(Claim claim) =>
        OutboxMessage.Create("claim.assigned", new
        {
            claimId = claim.Id,
            claim.AssignedOfficerId
        });

    public static OutboxMessage InformationRequested(Claim claim, Guid informationRequestId) =>
        OutboxMessage.Create("claim.information-requested", new
        {
            claimId = claim.Id,
            informationRequestId,
            claim.MarketCode
        });

    public static OutboxMessage InformationProvided(Claim claim, Guid informationRequestId) =>
        OutboxMessage.Create("claim.information-provided", new
        {
            claimId = claim.Id,
            informationRequestId
        });

    public static OutboxMessage Assessed(Claim claim) =>
        OutboxMessage.Create("claim.assessed", new
        {
            claimId = claim.Id,
            claim.AssessedAmount
        });

    public static OutboxMessage Decided(Claim claim) =>
        OutboxMessage.Create("claim.decided", new
        {
            claimId = claim.Id,
            claim.Outcome,
            claim.AssessedAmount
        });
}
