using ClaimsPlatform.Domain.Enums;

namespace ClaimsPlatform.Application.DTOs;

/// <summary>Compact claim data used in worklists.</summary>
public sealed record ClaimSummaryDto(
    Guid ClaimId,
    string ReferenceNumber,
    string MarketCode,
    ClaimType Type,
    ClaimStatus Status,
    DateTimeOffset IncidentDate,
    DateTimeOffset ReportedAt,
    decimal EstimatedLiability,
    decimal ReserveAmount,
    string? AssignedOfficerId);

/// <summary>Full claim details, including information requests and final assessment/decision.</summary>
public sealed record ClaimDetailsDto(
    Guid ClaimId,
    string ReferenceNumber,
    string MarketCode,
    ClaimType Type,
    ClaimStatus Status,
    Guid ClaimantId,
    DateTimeOffset IncidentDate,
    DateTimeOffset ReportedAt,
    string Description,
    decimal EstimatedLiability,
    decimal ReserveAmount,
    string? AssignedOfficerId,
    IReadOnlyList<InformationRequestDto> InformationRequests,
    AssessmentDto? Assessment,
    DecisionDto? Decision);

/// <summary>A fictional claimant profile created by the development sample seeder.</summary>
public sealed record DemoClaimantProfileDto(
    Guid ClaimantId,
    string FullName,
    string MarketCode);

/// <summary>An information request and the claimant's response, if provided.</summary>
public sealed record InformationRequestDto(
    Guid InformationRequestId,
    string Question,
    string? Response,
    DateTimeOffset RequestedAt,
    DateTimeOffset? RespondedAt,
    string RequestedByOfficerId);

/// <summary>The officer's recorded claim assessment.</summary>
public sealed record AssessmentDto(
    string Notes,
    decimal RecommendedAmount,
    string AssessedByOfficerId,
    DateTimeOffset AssessedAt);

/// <summary>The final settlement or rejection decision.</summary>
public sealed record DecisionDto(
    DecisionOutcome Outcome,
    decimal Amount,
    string Reason,
    string DecidedByOfficerId,
    DateTimeOffset DecidedAt);

/// <summary>Outstanding reserve and open-claim count for one market.</summary>
public sealed record LiabilityExposureDto(
    string MarketCode,
    string Currency,
    decimal OutstandingReserve,
    int OpenClaimCount);

/// <summary>Claim count for a status in one market.</summary>
public sealed record WorkloadSummaryDto(
    string MarketCode,
    ClaimStatus Status,
    int ClaimCount);
