using ClaimsPlatform.Api.Domain;

namespace ClaimsPlatform.Api.Contracts;

public sealed record AssignClaimBody(Guid OfficerId);

public sealed record RequestInformationBody(Guid OfficerId, string Question);

public sealed record AssessClaimBody(Guid OfficerId, decimal AssessedAmount, string Notes);

public sealed record DecideClaimBody(Guid OfficerId, DecisionOutcome Outcome, string Reason);

public sealed record OfficerWorkload(
    Guid OfficerId,
    string Name,
    string MarketCode,
    int AssignedOpen,
    int InReview,
    int AwaitingInformation,
    int Assessed,
    int DecidedLast7Days,
    int OldestOpenDays);

public sealed record WorkloadSummary(
    int Unassigned,
    int TotalOpen,
    IReadOnlyList<OfficerWorkload> Officers);

public sealed record StatusCount(ClaimStatus Status, int Count);

public sealed record MarketExposure(
    string MarketCode,
    string Currency,
    int OpenClaims,
    decimal EstimatedExposure,
    decimal ReserveAmount);

public sealed record ManagerSummary(
    int TotalClaims,
    int OpenClaims,
    int Unassigned,
    int AwaitingInformation,
    int Settled,
    int Rejected,
    IReadOnlyList<StatusCount> StatusCounts,
    IReadOnlyList<MarketExposure> ExposureByMarket);
