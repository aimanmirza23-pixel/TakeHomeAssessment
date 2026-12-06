using ClaimsPlatform.Api.Domain;

namespace ClaimsPlatform.Api.Tests;

public sealed class ClaimLifecycleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Submitted_claim_can_be_assigned_and_moves_to_under_review()
    {
        var claim = NewClaim();
        var officer = NewOfficer();

        claim.Assign(officer, Now.AddHours(1));

        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
        Assert.Equal(officer.Id, claim.AssignedOfficerId);
        Assert.Equal(1, claim.Version);
        Assert.Contains(claim.Timeline, entry => entry.Event == "Claim assigned");
    }

    [Fact]
    public void Officer_from_another_market_cannot_assign_a_claim()
    {
        var claim = NewClaim();
        var officer = NewOfficer(market: "TH");

        var error = Assert.Throws<DomainException>(() => claim.Assign(officer, Now));

        Assert.Equal(403, error.StatusCode);
        Assert.Equal(ClaimStatus.Submitted, claim.Status);
    }

    [Fact]
    public void Manager_cannot_be_assigned_as_an_officer()
    {
        var claim = NewClaim();
        var manager = NewOfficer(role: "Manager");

        var error = Assert.Throws<DomainException>(() => claim.Assign(manager, Now));

        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public void Claim_cannot_be_assessed_before_assignment()
    {
        var claim = NewClaim();

        var error = Assert.Throws<DomainException>(
            () => claim.Assess(NewOfficer(), 100m, "Looks fine", Now));

        Assert.Equal(409, error.StatusCode);
        Assert.Equal(ClaimStatus.Submitted, claim.Status);
    }

    [Fact]
    public void Information_round_trip_returns_the_claim_to_under_review()
    {
        var claimant = NewClaimant();
        var claim = NewClaim(claimant);
        var officer = NewOfficer();
        claim.Assign(officer, Now.AddHours(1));

        var request = claim.RequestInformation(officer, "Please provide the repair quote.", Now.AddHours(2));
        Assert.Equal(ClaimStatus.InformationRequested, claim.Status);
        Assert.True(request.IsOpen);

        claim.ProvideInformation(claimant, request.Id, "Quote attached.", Now.AddHours(3));

        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
        Assert.False(request.IsOpen);
        Assert.Equal("Quote attached.", request.Response);
        Assert.Contains(claim.Timeline, entry => entry.Event == "Information provided");
    }

    [Fact]
    public void Only_one_information_request_can_be_open_at_a_time()
    {
        var claim = NewClaim();
        var officer = NewOfficer();
        claim.Assign(officer, Now);
        claim.RequestInformation(officer, "First question", Now.AddHours(1));

        var error = Assert.Throws<DomainException>(
            () => claim.RequestInformation(officer, "Second question", Now.AddHours(2)));

        Assert.Equal(409, error.StatusCode);
    }

    [Fact]
    public void Claim_cannot_be_decided_before_assessment()
    {
        var claim = NewClaim();
        var officer = NewOfficer();
        claim.Assign(officer, Now);

        var error = Assert.Throws<DomainException>(
            () => claim.Decide(officer, DecisionOutcome.Settled, "Pay it", Now.AddHours(1)));

        Assert.Equal(409, error.StatusCode);
    }

    [Fact]
    public void Assigned_claim_can_be_assessed_and_settled()
    {
        var claim = NewClaim();
        var officer = NewOfficer();
        claim.Assign(officer, Now);

        claim.Assess(officer, 900m, "Quote accepted.", Now.AddHours(1));
        Assert.Equal(ClaimStatus.Assessed, claim.Status);
        Assert.Equal(900m, claim.AssessedAmount);

        claim.Decide(officer, DecisionOutcome.Settled, "Settlement approved.", Now.AddHours(2));

        Assert.Equal(ClaimStatus.Settled, claim.Status);
        Assert.Equal(DecisionOutcome.Settled, claim.Outcome);
        Assert.Equal(Now.AddHours(2), claim.DecidedAt);
    }

    [Fact]
    public void Assigned_claim_can_be_rejected_after_assessment()
    {
        var claim = NewClaim();
        var officer = NewOfficer();
        claim.Assign(officer, Now);
        claim.Assess(officer, 0m, "Damage is pre-existing.", Now.AddHours(1));

        claim.Decide(officer, DecisionOutcome.Rejected, "Outside the policy period.", Now.AddHours(2));

        Assert.Equal(ClaimStatus.Rejected, claim.Status);
        Assert.Equal(DecisionOutcome.Rejected, claim.Outcome);
    }

    [Fact]
    public void A_different_officer_cannot_assess_the_claim()
    {
        var claim = NewClaim();
        claim.Assign(NewOfficer(), Now);

        var error = Assert.Throws<DomainException>(
            () => claim.Assess(NewOfficer(), 100m, "Not mine", Now.AddHours(1)));

        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public void Claimant_from_another_household_cannot_answer_an_information_request()
    {
        var claimant = NewClaimant();
        var claim = NewClaim(claimant);
        var officer = NewOfficer();
        claim.Assign(officer, Now);
        var request = claim.RequestInformation(officer, "Provide the quote.", Now.AddHours(1));

        var error = Assert.Throws<DomainException>(
            () => claim.ProvideInformation(NewClaimant(), request.Id, "Not mine", Now.AddHours(2)));

        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public void A_settled_claim_is_terminal()
    {
        var claim = NewClaim();
        var officer = NewOfficer();
        claim.Assign(officer, Now);
        claim.Assess(officer, 900m, "Quote accepted.", Now.AddHours(1));
        claim.Decide(officer, DecisionOutcome.Settled, "Settlement approved.", Now.AddHours(2));

        var error = Assert.Throws<DomainException>(
            () => claim.Decide(officer, DecisionOutcome.Rejected, "Changed my mind.", Now.AddHours(3)));

        Assert.Equal(409, error.StatusCode);
        Assert.Equal(ClaimStatus.Settled, claim.Status);
        Assert.Equal(DecisionOutcome.Settled, claim.Outcome);
    }

    [Fact]
    public void Only_the_assigned_officer_can_request_information()
    {
        var claim = NewClaim();
        claim.Assign(NewOfficer(), Now);
        var other = NewOfficer();

        var error = Assert.Throws<DomainException>(
            () => claim.RequestInformation(other, "Not my claim.", Now.AddHours(1)));

        Assert.Equal(403, error.StatusCode);
        Assert.Equal(ClaimStatus.UnderReview, claim.Status);
    }

    [Fact]
    public void Claim_reference_contains_market_and_is_unique_per_claim()
    {
        var first = NewClaim();
        var second = NewClaim();

        Assert.StartsWith("CLM-SG-", first.ReferenceNumber);
        Assert.NotEqual(first.ReferenceNumber, second.ReferenceNumber);
    }

    private static Claim NewClaim(Claimant? claimant = null) =>
        Claim.Create(
            claimant ?? NewClaimant(),
            "SG",
            ClaimType.Motor,
            new DateOnly(2026, 11, 1),
            "Test incident",
            1000m,
            Now);

    private static Claimant NewClaimant(string market = "SG") => new()
    {
        Id = Guid.NewGuid(),
        Name = "Alice Tan",
        MarketCode = market
    };

    private static Officer NewOfficer(string market = "SG", string role = "Officer") => new()
    {
        Id = Guid.NewGuid(),
        Name = role == "Manager" ? "Lin Zhao" : "Chen Wei",
        MarketCode = market,
        Team = "Test",
        Role = role
    };
}
