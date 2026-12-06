using ClaimsPlatform.Api.Domain;

namespace ClaimsPlatform.Api.Contracts;

public sealed record SubmitClaimRequest(
    Guid ClaimantId,
    string MarketCode,
    ClaimType Type,
    DateOnly IncidentDate,
    string Description,
    decimal EstimatedLiability);

public sealed record ProvideInformationBody(
    Guid ClaimantId,
    Guid InformationRequestId,
    string Response);

public sealed record PersonRef(Guid Id, string Name);

public sealed record InformationRequestView(
    Guid Id,
    string Question,
    string RequestedBy,
    DateTimeOffset RequestedAt,
    string? Response,
    DateTimeOffset? RespondedAt,
    bool IsOpen);

public sealed record TimelineEntryView(
    Guid Id,
    string Event,
    string? Detail,
    string Actor,
    DateTimeOffset At);

public sealed record AssessmentView(decimal AssessedAmount, string Notes, DateTimeOffset AssessedAt);

public sealed record DecisionView(DecisionOutcome Outcome, string Reason, DateTimeOffset DecidedAt);

public sealed record ClaimSummary(
    Guid Id,
    string ReferenceNumber,
    ClaimStatus Status,
    ClaimType Type,
    string MarketCode,
    string Currency,
    string ClaimantName,
    string? AssignedOfficerName,
    decimal EstimatedLiability,
    DateTimeOffset ReportedAt,
    int AgeDays);

public sealed record ClaimDetail(
    Guid Id,
    string ReferenceNumber,
    ClaimStatus Status,
    ClaimType Type,
    string MarketCode,
    string Currency,
    PersonRef Claimant,
    PersonRef? AssignedOfficer,
    DateOnly IncidentDate,
    string Description,
    decimal EstimatedLiability,
    decimal ReserveAmount,
    DateTimeOffset ReportedAt,
    DateTimeOffset UpdatedAt,
    AssessmentView? Assessment,
    DecisionView? Decision,
    IReadOnlyList<InformationRequestView> InformationRequests,
    IReadOnlyList<TimelineEntryView> Timeline);
