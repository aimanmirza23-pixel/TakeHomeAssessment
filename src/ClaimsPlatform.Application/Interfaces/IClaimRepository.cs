using ClaimsPlatform.Application.Common;
using ClaimsPlatform.Application.DTOs;
using ClaimsPlatform.Application.Queries;
using ClaimsPlatform.Domain.Entities;

namespace ClaimsPlatform.Application.Interfaces;

public interface IClaimRepository
{
    Task<Claim?> GetByIdAsync(GetClaimQuery query, CancellationToken cancellationToken);

    Task<ClaimDetailsDto?> GetDetailsAsync(GetClaimQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<DemoClaimantProfileDto>> GetSeededClaimantsAsync(
        CancellationToken cancellationToken);

    Task AddAsync(Claim claim, CancellationToken cancellationToken);

    Task<PagedResult<ClaimSummaryDto>> GetClaimantClaimsAsync(
        ClaimantClaimsQuery query,
        CancellationToken cancellationToken);

    Task<PagedResult<ClaimSummaryDto>> GetWorkloadAsync(
        ClaimWorkloadQuery query,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<LiabilityExposureDto>> GetLiabilityExposureAsync(
        LiabilityExposureQuery query,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<WorkloadSummaryDto>> GetWorkloadSummaryAsync(
        WorkloadSummaryQuery query,
        CancellationToken cancellationToken);
}
