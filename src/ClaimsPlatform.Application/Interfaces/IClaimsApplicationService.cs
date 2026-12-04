using ClaimsPlatform.Application.Common;
using ClaimsPlatform.Application.DTOs;
using ClaimsPlatform.Application.Queries;
using ClaimsPlatform.Application.Commands;

namespace ClaimsPlatform.Application.Interfaces;

public interface IClaimsApplicationService
{
    Task<ClaimDetailsDto> SubmitClaimAsync(
        SubmitClaimCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<ClaimDetailsDto?> GetClaimAsync(
        GetClaimQuery query,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<DemoClaimantProfileDto>> GetSeededClaimantsAsync(
        CancellationToken cancellationToken);

    Task<PagedResult<ClaimSummaryDto>> GetClaimantClaimsAsync(
        ClaimantClaimsQuery query,
        CancellationToken cancellationToken);

    Task<ClaimDetailsDto> AssignClaimAsync(
        AssignClaimCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<ClaimDetailsDto> RequestInformationAsync(
        RequestInformationCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<ClaimDetailsDto> ProvideInformationAsync(
        ProvideInformationCommand command,
        string marketCode,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<ClaimDetailsDto> AssessClaimAsync(
        AssessClaimCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<ClaimDetailsDto> SettleClaimAsync(
        SettleClaimCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<ClaimDetailsDto> RejectClaimAsync(
        RejectClaimCommand command,
        string idempotencyKey,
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
