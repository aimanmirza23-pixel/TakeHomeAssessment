namespace ClaimsPlatform.Api.Domain;

public enum ClaimStatus
{
    Submitted,
    UnderReview,
    InformationRequested,
    Assessed,
    Settled,
    Rejected
}

public enum ClaimType
{
    Motor,
    Property
}

public enum DecisionOutcome
{
    Settled,
    Rejected
}

public sealed class DomainException(string message, int statusCode = 409) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public sealed class InformationRequest
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public string Question { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public DateTimeOffset RequestedAt { get; set; }
    public string? Response { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
    public bool IsOpen => RespondedAt is null;
}

public sealed class ClaimTimelineEntry
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public string Event { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string Actor { get; set; } = string.Empty;
    public DateTimeOffset At { get; set; }
}

public sealed class ClaimEvidence
{
    public Guid Id { get; set; }
    public Guid ClaimId { get; set; }
    public Guid? InformationRequestId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long Length { get; set; }
    public string UploadedBy { get; set; } = string.Empty;
    public DateTimeOffset UploadedAt { get; set; }
}

public sealed class ClaimEvidenceFile
{
    public Guid Id { get; set; }
    public byte[] Content { get; set; } = [];
}

public sealed class Claim
{
    private Claim()
    {
    }

    public Guid Id { get; private set; }
    public string ReferenceNumber { get; private set; } = string.Empty;

    public Guid ClaimantId { get; private set; }
    public Claimant Claimant { get; private set; } = null!;

    public Guid? AssignedOfficerId { get; private set; }
    public Officer? AssignedOfficer { get; private set; }

    public string MarketCode { get; private set; } = string.Empty;
    public string Currency { get; private set; } = string.Empty;
    public ClaimType Type { get; private set; }
    public ClaimStatus Status { get; private set; }
    public DateOnly IncidentDate { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal EstimatedLiability { get; private set; }
    public decimal ReserveAmount { get; private set; }

    public decimal? AssessedAmount { get; private set; }
    public string? AssessmentNotes { get; private set; }
    public DateTimeOffset? AssessedAt { get; private set; }
    public DecisionOutcome? Outcome { get; private set; }
    public string? DecisionReason { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }

    public DateTimeOffset ReportedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public int Version { get; private set; }

    public List<InformationRequest> InformationRequests { get; private set; } = [];
    public List<ClaimTimelineEntry> Timeline { get; private set; } = [];
    public List<ClaimEvidence> Evidence { get; private set; } = [];

    public static Claim Create(
        Claimant claimant,
        string marketCode,
        ClaimType type,
        DateOnly incidentDate,
        string description,
        decimal estimatedLiability,
        DateTimeOffset? reportedAt = null,
        Guid? id = null)
    {
        var market = MarketCatalog.Find(marketCode)
                     ?? throw new DomainException($"Unknown market '{marketCode}'.", 400);

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("Description is required.", 400);
        }

        if (estimatedLiability < 0)
        {
            throw new DomainException("Estimated liability cannot be negative.", 400);
        }

        var at = reportedAt ?? DateTimeOffset.UtcNow;
        if (incidentDate > DateOnly.FromDateTime(at.UtcDateTime))
        {
            throw new DomainException("Incident date cannot be in the future.", 400);
        }

        var claimId = id ?? Guid.NewGuid();
        var claim = new Claim
        {
            Id = claimId,
            ReferenceNumber = BuildReference(market.Code, at, claimId),
            ClaimantId = claimant.Id,
            Claimant = claimant,
            MarketCode = market.Code,
            Currency = market.Currency,
            Type = type,
            Status = ClaimStatus.Submitted,
            IncidentDate = incidentDate,
            Description = description.Trim(),
            EstimatedLiability = estimatedLiability,
            ReserveAmount = Math.Round(estimatedLiability * 0.15m, 2),
            ReportedAt = at,
            UpdatedAt = at,
            Version = 0
        };

        claim.AddTimeline("Claim submitted", $"Reported by {claimant.Name}", claimant.Name, at);
        return claim;
    }

    public void Assign(Officer officer, DateTimeOffset? now = null)
    {
        if (Status != ClaimStatus.Submitted)
        {
            throw new DomainException("Only a submitted claim can be picked up.");
        }

        if (!string.Equals(officer.Role, "Officer", StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Only a claims officer can be assigned to a claim.", 403);
        }

        if (!string.Equals(officer.MarketCode, MarketCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                $"{officer.Name} works in {officer.MarketCode}; this claim belongs to {MarketCode}.", 403);
        }

        AssignedOfficerId = officer.Id;
        AssignedOfficer = officer;
        Status = ClaimStatus.UnderReview;
        Touch(now);
        AddTimeline("Claim assigned", $"Picked up by {officer.Name}", officer.Name, now);
    }

    public InformationRequest RequestInformation(Officer officer, string question, DateTimeOffset? now = null)
    {
        EnsureAssignedTo(officer);

        if (Status is not (ClaimStatus.Submitted or ClaimStatus.UnderReview))
        {
            throw new DomainException("Information can only be requested while the claim is submitted or under review.");
        }

        if (InformationRequests.Any(request => request.IsOpen))
        {
            throw new DomainException("There is already an open information request on this claim.");
        }

        if (string.IsNullOrWhiteSpace(question))
        {
            throw new DomainException("A question is required.", 400);
        }

        var request = new InformationRequest
        {
            Id = Guid.NewGuid(),
            ClaimId = Id,
            Question = question.Trim(),
            RequestedBy = officer.Name,
            RequestedAt = now ?? DateTimeOffset.UtcNow
        };

        InformationRequests.Add(request);
        Status = ClaimStatus.InformationRequested;
        Touch(now);
        AddTimeline("Information requested", request.Question, officer.Name, now);

        return request;
    }

    public void ProvideInformation(
        Claimant claimant,
        Guid informationRequestId,
        string response,
        DateTimeOffset? now = null)
    {
        if (claimant.Id != ClaimantId)
        {
            throw new DomainException("This claimant does not own the claim.", 403);
        }

        var request = InformationRequests.SingleOrDefault(item => item.Id == informationRequestId)
                      ?? throw new DomainException("Information request not found.", 404);

        if (!request.IsOpen)
        {
            throw new DomainException("This information request has already been answered.");
        }

        if (string.IsNullOrWhiteSpace(response))
        {
            throw new DomainException("A response is required.", 400);
        }

        var at = now ?? DateTimeOffset.UtcNow;
        request.Response = response.Trim();
        request.RespondedAt = at;
        Status = ClaimStatus.UnderReview;
        Touch(at);
        AddTimeline("Information provided", $"Responded to: {request.Question}", claimant.Name, at);
    }

    public void Assess(Officer officer, decimal assessedAmount, string notes, DateTimeOffset? now = null)
    {
        EnsureAssignedTo(officer);

        if (Status != ClaimStatus.UnderReview)
        {
            throw new DomainException("Only a claim under review can be assessed.");
        }

        if (assessedAmount < 0)
        {
            throw new DomainException("Assessed amount cannot be negative.", 400);
        }

        if (string.IsNullOrWhiteSpace(notes))
        {
            throw new DomainException("Assessment notes are required.", 400);
        }

        AssessedAmount = assessedAmount;
        AssessmentNotes = notes.Trim();
        AssessedAt = now ?? DateTimeOffset.UtcNow;
        Status = ClaimStatus.Assessed;
        Touch(now);
        AddTimeline(
            "Claim assessed",
            $"{MarketCode} {assessedAmount:N2} {Currency}",
            officer.Name,
            now);
    }

    public void Decide(Officer officer, DecisionOutcome outcome, string reason, DateTimeOffset? now = null)
    {
        EnsureAssignedTo(officer);

        if (Status != ClaimStatus.Assessed)
        {
            throw new DomainException("Assess the claim before recording a decision.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("A decision reason is required.", 400);
        }

        var at = now ?? DateTimeOffset.UtcNow;
        Outcome = outcome;
        DecisionReason = reason.Trim();
        DecidedAt = at;
        Status = outcome == DecisionOutcome.Settled ? ClaimStatus.Settled : ClaimStatus.Rejected;
        Touch(at);
        AddTimeline($"Claim {outcome.ToString().ToLowerInvariant()}", DecisionReason, officer.Name, at);
    }

    private void EnsureAssignedTo(Officer officer)
    {
        if (AssignedOfficerId is null)
        {
            throw new DomainException("Assign the claim to an officer first.");
        }

        if (AssignedOfficerId != officer.Id)
        {
            throw new DomainException("Only the assigned officer can act on this claim.", 403);
        }

        if (!string.Equals(officer.MarketCode, MarketCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                $"{officer.Name} works in {officer.MarketCode}; this claim belongs to {MarketCode}.", 403);
        }
    }

    private void Touch(DateTimeOffset? now)
    {
        UpdatedAt = now ?? DateTimeOffset.UtcNow;
        Version++;
    }

    private void AddTimeline(string eventName, string? detail, string actor, DateTimeOffset? at = null)
    {
        Timeline.Add(new ClaimTimelineEntry
        {
            Id = Guid.NewGuid(),
            ClaimId = Id,
            Event = eventName,
            Detail = detail,
            Actor = actor,
            At = at ?? DateTimeOffset.UtcNow
        });
    }

    private static string BuildReference(string marketCode, DateTimeOffset at, Guid id) =>
        $"CLM-{marketCode}-{at:yyyyMMdd}-{id.ToString("N")[^6..].ToUpperInvariant()}";
}
