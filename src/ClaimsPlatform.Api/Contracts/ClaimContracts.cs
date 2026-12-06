using ClaimsPlatform.Api.Domain;
using Microsoft.AspNetCore.Http;

namespace ClaimsPlatform.Api.Contracts;

/// <summary>Multipart form fields for submitting a claim with optional evidence files.</summary>
public sealed record SubmitClaimWithEvidenceForm(
    Guid ClaimantId,
    string MarketCode,
    ClaimType Type,
    DateOnly IncidentDate,
    string Description,
    decimal EstimatedLiability,
    IFormFile[]? Evidence);

/// <summary>Multipart form fields for replying to an information request with evidence files.</summary>
public sealed record ProvideInformationWithEvidenceForm(
    Guid ClaimantId,
    Guid InformationRequestId,
    string Response,
    IFormFile[]? Evidence);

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

public sealed record ClaimEvidenceView(
    Guid Id,
    string FileName,
    long Length,
    string UploadedBy,
    DateTimeOffset UploadedAt,
    Guid? InformationRequestId,
    string DownloadUrl);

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
    IReadOnlyList<ClaimEvidenceView> Evidence,
    IReadOnlyList<TimelineEntryView> Timeline);
