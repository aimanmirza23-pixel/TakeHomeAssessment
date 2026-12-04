using ClaimsPlatform.Domain.Common;
using ClaimsPlatform.Domain.Enums;
using ClaimsPlatform.Domain.Events;
using ClaimsPlatform.Domain.Exceptions;
using ClaimsPlatform.Domain.ValueObjects;

namespace ClaimsPlatform.Domain.Entities;

/// <summary>
/// Aggregate root for a claim.
/// Every claim belongs to exactly one market.
/// </summary>
public class Claim : AggregateRoot
{
    public string ReferenceNumber { get; private set; } = string.Empty;
    public string MarketCode { get; private set; } = string.Empty;
    public ClaimType Type { get; private set; }
    public ClaimStatus Status { get; private set; }
    public Guid ClaimantId { get; private set; }
    public DateTime IncidentDate { get; private set; }
    public DateTime ReportedAt { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal EstimatedLiability { get; private set; }
    public decimal ReserveAmount { get; private set; }
    public string? AssignedOfficerId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public uint RowVersion { get; private set; }

    private readonly List<InformationRequest> _informationRequests = new();
    public IReadOnlyCollection<InformationRequest> InformationRequests => _informationRequests.AsReadOnly();

    public Assessment? Assessment { get; private set; }
    public Decision? Decision { get; private set; }

    private Claim() { }

    public static Claim Submit(
        string marketCode,
        ClaimType type,
        Guid claimantId,
        DateTime incidentDate,
        string description,
        decimal estimatedLiability,
        string? referenceNumber = null)
    {
        if (!Market.IsValidCode(marketCode))
            throw new DomainException("INVALID_MARKET", $"Market code '{marketCode}' is not supported.");

        if (!Enum.IsDefined(type))
            throw new DomainException("INVALID_CLAIM_TYPE", $"Claim type '{type}' is not supported.");

        if (claimantId == Guid.Empty)
            throw new DomainException("INVALID_CLAIMANT", "A valid claimant is required.");

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("INVALID_DESCRIPTION", "Description is required.");

        if (estimatedLiability < 0)
            throw new DomainException("INVALID_AMOUNT", "Estimated liability cannot be negative.");

        if (incidentDate > DateTime.UtcNow.Date.AddDays(1))
            throw new DomainException("INVALID_INCIDENT_DATE", "Incident date cannot be in the future.");

        var now = DateTime.UtcNow;
        var claim = new Claim
        {
            MarketCode = marketCode.ToUpperInvariant(),
            Type = type,
            Status = ClaimStatus.Submitted,
            ClaimantId = claimantId,
            IncidentDate = DateTime.SpecifyKind(incidentDate.Date, DateTimeKind.Utc),
            ReportedAt = now,
            Description = description.Trim(),
            EstimatedLiability = estimatedLiability,
            ReserveAmount = estimatedLiability,
            CreatedAt = now,
            UpdatedAt = now,
            ReferenceNumber = referenceNumber ?? GenerateReferenceNumber(marketCode, type)
        };

        claim.Raise(new ClaimCreatedEvent(
            claim.Id,
            claim.ReferenceNumber,
            claim.MarketCode,
            claim.Type,
            claim.EstimatedLiability,
            claim.ClaimantId));

        return claim;
    }

    public void Assign(string officerId, string officerMarketCode)
    {
        EnsureOfficerMarket(officerId, officerMarketCode);

        if (Status is not (ClaimStatus.Submitted or ClaimStatus.UnderReview))
            throw InvalidTransition("A claim can only be assigned while submitted or under review.");

        var normalizedOfficerId = officerId.Trim();
        if (string.Equals(AssignedOfficerId, normalizedOfficerId, StringComparison.Ordinal))
            return;

        var previousOfficerId = AssignedOfficerId;
        AssignedOfficerId = normalizedOfficerId;
        UpdatedAt = DateTime.UtcNow;

        Raise(new ClaimAssignedEvent(Id, MarketCode, previousOfficerId, normalizedOfficerId));

        if (Status == ClaimStatus.Submitted)
            TransitionTo(ClaimStatus.UnderReview, normalizedOfficerId);
    }

    public InformationRequest RequestInformation(
        string question,
        string officerId,
        string officerMarketCode)
    {
        EnsureAssignedOfficer(officerId, officerMarketCode);

        if (Status is not (ClaimStatus.UnderReview or ClaimStatus.InformationRequested))
            throw InvalidTransition("Information can only be requested while a claim is under review.");

        var request = new InformationRequest(Id, question, officerId.Trim());
        _informationRequests.Add(request);
        UpdatedAt = DateTime.UtcNow;

        Raise(new InformationRequestedEvent(
            Id,
            MarketCode,
            request.Id,
            request.Question,
            request.RequestedByOfficerId));

        if (Status == ClaimStatus.UnderReview)
            TransitionTo(ClaimStatus.InformationRequested, officerId.Trim());

        return request;
    }

    public void ProvideInformation(Guid informationRequestId, string response)
    {
        if (Status != ClaimStatus.InformationRequested)
            throw InvalidTransition("Information can only be provided when a claim has an outstanding request.");

        var request = _informationRequests.SingleOrDefault(r => r.Id == informationRequestId);
        if (request is null)
            throw new DomainException("INFORMATION_REQUEST_NOT_FOUND", "The information request does not belong to this claim.");

        request.ProvideResponse(response);
        UpdatedAt = DateTime.UtcNow;
        Raise(new InformationProvidedEvent(Id, MarketCode, request.Id));

        if (_informationRequests.All(r => r.IsAnswered))
            TransitionTo(ClaimStatus.UnderReview);
    }

    public void Assess(
        string notes,
        decimal recommendedAmount,
        string officerId,
        string officerMarketCode)
    {
        EnsureAssignedOfficer(officerId, officerMarketCode);

        if (Status != ClaimStatus.UnderReview)
            throw InvalidTransition("A claim can only be assessed while under review.");

        if (_informationRequests.Any(r => !r.IsAnswered))
            throw new DomainException("INFORMATION_OUTSTANDING", "All information requests must be answered before assessment.");

        Assessment = new Assessment(Id, notes, recommendedAmount, officerId.Trim());
        UpdateReserve(recommendedAmount);
        TransitionTo(ClaimStatus.Assessed, officerId.Trim());
    }

    public void Settle(
        decimal amount,
        string reason,
        string officerId,
        string officerMarketCode)
    {
        EnsureAssignedOfficer(officerId, officerMarketCode);

        if (Status != ClaimStatus.Assessed)
            throw InvalidTransition("A claim must be assessed before it can be settled.");

        Decision = new Decision(Id, DecisionOutcome.Settled, amount, reason, officerId.Trim());
        UpdateReserve(0);
        TransitionTo(ClaimStatus.Settled, officerId.Trim());
        Raise(new ClaimDecidedEvent(Id, MarketCode, DecisionOutcome.Settled, amount, officerId.Trim()));
    }

    public void Reject(string reason, string officerId, string officerMarketCode)
    {
        EnsureAssignedOfficer(officerId, officerMarketCode);

        if (Status != ClaimStatus.Assessed)
            throw InvalidTransition("A claim must be assessed before it can be rejected.");

        Decision = new Decision(Id, DecisionOutcome.Rejected, 0, reason, officerId.Trim());
        UpdateReserve(0);
        TransitionTo(ClaimStatus.Rejected, officerId.Trim());
        Raise(new ClaimDecidedEvent(Id, MarketCode, DecisionOutcome.Rejected, 0, officerId.Trim()));
    }

    private void EnsureAssignedOfficer(string officerId, string officerMarketCode)
    {
        EnsureOfficerMarket(officerId, officerMarketCode);

        if (!string.Equals(AssignedOfficerId, officerId.Trim(), StringComparison.Ordinal))
            throw new DomainException("OFFICER_NOT_ASSIGNED", "Only the assigned officer can progress this claim.");
    }

    private void EnsureOfficerMarket(string officerId, string officerMarketCode)
    {
        if (string.IsNullOrWhiteSpace(officerId))
            throw new DomainException("INVALID_OFFICER", "Officer id is required.");

        if (!Market.IsValidCode(officerMarketCode))
            throw new DomainException("INVALID_MARKET", $"Market code '{officerMarketCode}' is not supported.");

        if (!string.Equals(MarketCode, officerMarketCode, StringComparison.OrdinalIgnoreCase))
            throw new DomainException("MARKET_MISMATCH", "The officer must operate in the claim's market.");
    }

    private void UpdateReserve(decimal newAmount)
    {
        if (ReserveAmount == newAmount)
            return;

        var oldAmount = ReserveAmount;
        ReserveAmount = newAmount;
        UpdatedAt = DateTime.UtcNow;
        Raise(new LiabilityUpdatedEvent(Id, MarketCode, oldAmount, newAmount));
    }

    private void TransitionTo(ClaimStatus newStatus, string? changedBy = null)
    {
        var previousStatus = Status;
        var isValid = (previousStatus, newStatus) switch
        {
            (ClaimStatus.Submitted, ClaimStatus.UnderReview) => true,
            (ClaimStatus.UnderReview, ClaimStatus.InformationRequested) => true,
            (ClaimStatus.UnderReview, ClaimStatus.Assessed) => true,
            (ClaimStatus.InformationRequested, ClaimStatus.UnderReview) => true,
            (ClaimStatus.Assessed, ClaimStatus.Settled) => true,
            (ClaimStatus.Assessed, ClaimStatus.Rejected) => true,
            _ => false
        };

        if (!isValid)
            throw InvalidTransition($"Transition from '{previousStatus}' to '{newStatus}' is not allowed.");

        Status = newStatus;
        UpdatedAt = DateTime.UtcNow;
        Raise(new ClaimStatusChangedEvent(Id, MarketCode, previousStatus, newStatus, changedBy));
    }

    private static DomainException InvalidTransition(string message) =>
        new("INVALID_CLAIM_TRANSITION", message);

    private static string GenerateReferenceNumber(string marketCode, ClaimType type)
    {
        var typeCode = type == ClaimType.Motor ? "M" : "P";
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var suffix = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        return $"{marketCode.ToUpperInvariant()}-{typeCode}-{timestamp}-{suffix}";
    }
}
