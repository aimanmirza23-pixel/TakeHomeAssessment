using ClaimsPlatform.Domain.Entities;
using ClaimsPlatform.Domain.Enums;
using ClaimsPlatform.Domain.Events;
using ClaimsPlatform.Domain.Exceptions;
using Xunit;

namespace ClaimsPlatform.Domain.Tests;

public class ClaimTests
{
    private static Claim CreateClaim() =>
        Claim.Submit(
            "TH",
            ClaimType.Motor,
            Guid.NewGuid(),
            DateTime.UtcNow.Date.AddDays(-1),
            "Vehicle collision",
            1_000m);

    [Fact]
    public void ClaimLifecycle_TracksStatusEventsAndLiability()
    {
        var claim = CreateClaim();
        claim.Assign("officer-1", "th");
        var request = claim.RequestInformation("Provide repair estimates", "officer-1", "TH");
        claim.ProvideInformation(request.Id, "Estimate attached");
        claim.Assess("Repair costs reviewed", 850m, "officer-1", "TH");
        claim.Settle(800m, "Settlement agreed", "officer-1", "TH");

        Assert.Equal(ClaimStatus.Settled, claim.Status);
        Assert.Equal(0m, claim.ReserveAmount);
        Assert.Equal(850m, claim.Assessment!.RecommendedAmount);
        Assert.Equal(DecisionOutcome.Settled, claim.Decision!.Outcome);
        Assert.Equal(800m, claim.Decision.Amount);
        Assert.Contains(claim.DomainEvents, e => e is ClaimCreatedEvent);
        Assert.Contains(claim.DomainEvents, e => e is ClaimAssignedEvent);
        Assert.Contains(claim.DomainEvents, e => e is InformationRequestedEvent);
        Assert.Contains(claim.DomainEvents, e => e is InformationProvidedEvent);
        Assert.Contains(claim.DomainEvents, e => e is LiabilityUpdatedEvent);
        Assert.Contains(claim.DomainEvents, e => e is ClaimDecidedEvent);
        Assert.Equal(
            new[] { ClaimStatus.UnderReview, ClaimStatus.InformationRequested, ClaimStatus.UnderReview, ClaimStatus.Assessed, ClaimStatus.Settled },
            claim.DomainEvents.OfType<ClaimStatusChangedEvent>().Select(e => e.ToStatus));
    }

    [Fact]
    public void ClaimantMustAnswerEveryOutstandingInformationRequest()
    {
        var claim = CreateClaim();
        claim.Assign("officer-1", "TH");
        var first = claim.RequestInformation("First document", "officer-1", "TH");
        var second = claim.RequestInformation("Second document", "officer-1", "TH");

        claim.ProvideInformation(first.Id, "First response");

        Assert.Equal(ClaimStatus.InformationRequested, claim.Status);
        Assert.Throws<DomainException>(() => claim.Assess("Review", 500m, "officer-1", "TH"));

        claim.ProvideInformation(second.Id, "Second response");

        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
    }

    [Fact]
    public void OfficerActionsRequireAssignmentAndMatchingMarket()
    {
        var claim = CreateClaim();

        var marketMismatch = Assert.Throws<DomainException>(() => claim.Assign("officer-1", "SG"));
        Assert.Equal("MARKET_MISMATCH", marketMismatch.ErrorCode);
        Assert.Null(claim.AssignedOfficerId);

        claim.Assign("officer-1", "TH");
        var wrongOfficer = Assert.Throws<DomainException>(() => claim.RequestInformation("Question", "officer-2", "TH"));
        Assert.Equal("OFFICER_NOT_ASSIGNED", wrongOfficer.ErrorCode);
    }

    [Fact]
    public void ClaimCannotBeDecidedBeforeAssessment()
    {
        var claim = CreateClaim();
        claim.Assign("officer-1", "TH");

        var exception = Assert.Throws<DomainException>(() => claim.Settle(500m, "Agreed", "officer-1", "TH"));

        Assert.Equal("INVALID_CLAIM_TRANSITION", exception.ErrorCode);
        Assert.Null(claim.Decision);
        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
    }

    [Fact]
    public void RejectedClaimHasZeroReserveAndRecordsDecision()
    {
        var claim = CreateClaim();
        claim.Assign("officer-1", "TH");
        claim.Assess("No covered damage", 1_000m, "officer-1", "TH");
        claim.Reject("Damage is excluded", "officer-1", "TH");

        Assert.Equal(ClaimStatus.Rejected, claim.Status);
        Assert.Equal(0m, claim.ReserveAmount);
        Assert.Equal(DecisionOutcome.Rejected, claim.Decision!.Outcome);
        Assert.Equal(0m, claim.Decision.Amount);
    }
}
