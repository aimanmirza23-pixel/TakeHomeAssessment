using ClaimsPlatform.Domain.Enums;

namespace ClaimsPlatform.Application.Queries;

public sealed record GetClaimQuery(Guid ClaimId, string MarketCode);

public sealed record ClaimantClaimsQuery(
    Guid ClaimantId,
    string MarketCode,
    int Page = 1,
    int PageSize = 20);

public sealed record ClaimWorkloadQuery(
    string MarketCode,
    string? AssignedOfficerId = null,
    ClaimStatus? Status = null,
    int Page = 1,
    int PageSize = 20);

public sealed record LiabilityExposureQuery(IReadOnlyCollection<string> MarketCodes);

public sealed record WorkloadSummaryQuery(IReadOnlyCollection<string> MarketCodes);
