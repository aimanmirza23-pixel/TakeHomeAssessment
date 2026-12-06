using ClaimsPlatform.Api.Domain;

namespace ClaimsPlatform.Api.Contracts;

public static class ClaimMappings
{
    public static ClaimSummary ToSummary(this Claim claim) => new(
        claim.Id,
        claim.ReferenceNumber,
        claim.Status,
        claim.Type,
        claim.MarketCode,
        claim.Currency,
        claim.Claimant?.Name ?? "Unknown claimant",
        claim.AssignedOfficer?.Name,
        claim.EstimatedLiability,
        claim.ReportedAt,
        AgeDays(claim.ReportedAt));

    public static ClaimDetail ToDetail(this Claim claim) => new(
        claim.Id,
        claim.ReferenceNumber,
        claim.Status,
        claim.Type,
        claim.MarketCode,
        claim.Currency,
        new PersonRef(claim.ClaimantId, claim.Claimant?.Name ?? "Unknown claimant"),
        claim.AssignedOfficerId is null
            ? null
            : new PersonRef(claim.AssignedOfficerId.Value, claim.AssignedOfficer?.Name ?? "Unknown officer"),
        claim.IncidentDate,
        claim.Description,
        claim.EstimatedLiability,
        claim.ReserveAmount,
        claim.ReportedAt,
        claim.UpdatedAt,
        claim.AssessedAmount is null || claim.AssessedAt is null
            ? null
            : new AssessmentView(claim.AssessedAmount.Value, claim.AssessmentNotes ?? string.Empty, claim.AssessedAt.Value),
        claim.Outcome is null || claim.DecidedAt is null
            ? null
            : new DecisionView(claim.Outcome.Value, claim.DecisionReason ?? string.Empty, claim.DecidedAt.Value),
        claim.InformationRequests
            .OrderBy(request => request.RequestedAt)
            .Select(request => new InformationRequestView(
                request.Id,
                request.Question,
                request.RequestedBy,
                request.RequestedAt,
                request.Response,
                request.RespondedAt,
                request.IsOpen))
            .ToList(),
        claim.Evidence
            .OrderBy(evidence => evidence.UploadedAt)
            .Select(evidence => new ClaimEvidenceView(
                evidence.Id,
                evidence.FileName,
                evidence.Length,
                evidence.UploadedBy,
                evidence.UploadedAt,
                evidence.InformationRequestId,
                $"/api/claims/{claim.Id}/evidence/{evidence.Id}"))
            .ToList(),
        claim.Timeline
            .OrderBy(entry => entry.At)
            .Select(entry => new TimelineEntryView(
                entry.Id,
                entry.Event,
                entry.Detail,
                entry.Actor,
                entry.At))
            .ToList());

    private static int AgeDays(DateTimeOffset reportedAt) =>
        Math.Max(0, (int)Math.Floor((DateTimeOffset.UtcNow - reportedAt).TotalDays));
}
