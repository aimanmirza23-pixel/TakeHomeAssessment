using ClaimsPlatform.Application.Common;
using ClaimsPlatform.Application.DTOs;
using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Application.Queries;
using ClaimsPlatform.Domain.Entities;
using ClaimsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Infrastructure.Persistence;

public sealed class ClaimRepository(ClaimsDbContext dbContext) : IClaimRepository
{
    public async Task<Claim?> GetByIdAsync(
        GetClaimQuery query,
        CancellationToken cancellationToken)
    {
        var marketCode = query.MarketCode.ToUpperInvariant();
        return await dbContext.Claims
            .Include(claim => claim.InformationRequests)
            .Include(claim => claim.Assessment)
            .Include(claim => claim.Decision)
            .SingleOrDefaultAsync(
                claim => claim.Id == query.ClaimId && claim.MarketCode == marketCode,
                cancellationToken);
    }

    public async Task AddAsync(Claim claim, CancellationToken cancellationToken) =>
        await dbContext.Claims.AddAsync(claim, cancellationToken);

    public async Task<IReadOnlyList<DemoClaimantProfileDto>> GetSeededClaimantsAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Claimants
            .AsNoTracking()
            .Where(claimant => claimant.Email.EndsWith("@example.test"))
            .OrderBy(claimant => claimant.PreferredMarketCode)
            .ThenBy(claimant => claimant.FullName)
            .Select(claimant => new DemoClaimantProfileDto(
                claimant.Id,
                claimant.FullName,
                claimant.PreferredMarketCode))
            .ToArrayAsync(cancellationToken);

    public async Task<PagedResult<ClaimSummaryDto>> GetClaimantClaimsAsync(
        ClaimantClaimsQuery query,
        CancellationToken cancellationToken)
    {
        var marketCode = query.MarketCode.ToUpperInvariant();
        var claimsQuery = dbContext.Claims
            .AsNoTracking()
            .Where(claim =>
                claim.ClaimantId == query.ClaimantId &&
                claim.MarketCode == marketCode);

        var totalCount = await claimsQuery.CountAsync(cancellationToken);
        var claims = await claimsQuery
            .OrderByDescending(claim => claim.ReportedAt)
            .ThenBy(claim => claim.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ClaimSummaryDto>(
            claims.Select(ToSummaryDto).ToArray(),
            query.Page,
            query.PageSize,
            totalCount);
    }

    public async Task<PagedResult<ClaimSummaryDto>> GetWorkloadAsync(
        ClaimWorkloadQuery query,
        CancellationToken cancellationToken)
    {
        var marketCode = query.MarketCode.ToUpperInvariant();
        var claimsQuery = dbContext.Claims
            .AsNoTracking()
            .Where(claim => claim.MarketCode == marketCode);

        if (!string.IsNullOrWhiteSpace(query.AssignedOfficerId))
            claimsQuery = claimsQuery.Where(claim => claim.AssignedOfficerId == query.AssignedOfficerId);

        if (query.Status.HasValue)
            claimsQuery = claimsQuery.Where(claim => claim.Status == query.Status.Value);

        var totalCount = await claimsQuery.CountAsync(cancellationToken);
        var claims = await claimsQuery
            .OrderByDescending(claim => claim.ReportedAt)
            .ThenBy(claim => claim.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ClaimSummaryDto>(
            claims.Select(ToSummaryDto).ToArray(),
            query.Page,
            query.PageSize,
            totalCount);
    }

    public async Task<IReadOnlyList<LiabilityExposureDto>> GetLiabilityExposureAsync(
        LiabilityExposureQuery query,
        CancellationToken cancellationToken)
    {
        var marketCodes = query.MarketCodes
            .Select(code => code.ToUpperInvariant())
            .Distinct()
            .ToArray();
        var markets = await dbContext.Markets
            .AsNoTracking()
            .Where(market => marketCodes.Contains(market.Code))
            .OrderBy(market => market.Code)
            .ToListAsync(cancellationToken);
        var aggregates = await dbContext.Claims
            .AsNoTracking()
            .Where(claim =>
                marketCodes.Contains(claim.MarketCode) &&
                claim.Status != ClaimStatus.Settled &&
                claim.Status != ClaimStatus.Rejected)
            .GroupBy(claim => claim.MarketCode)
            .Select(group => new
            {
                MarketCode = group.Key,
                Reserve = group.Sum(claim => claim.ReserveAmount),
                Count = group.Count()
            })
            .ToDictionaryAsync(result => result.MarketCode, cancellationToken);

        return markets.Select(market =>
        {
            aggregates.TryGetValue(market.Code, out var aggregate);
            return new LiabilityExposureDto(
                market.Code,
                market.Currency,
                aggregate?.Reserve ?? 0,
                aggregate?.Count ?? 0);
        }).ToArray();
    }

    public async Task<IReadOnlyList<WorkloadSummaryDto>> GetWorkloadSummaryAsync(
        WorkloadSummaryQuery query,
        CancellationToken cancellationToken)
    {
        var marketCodes = query.MarketCodes
            .Select(code => code.ToUpperInvariant())
            .Distinct()
            .ToArray();
        var groupedSummaries = await dbContext.Claims
            .AsNoTracking()
            .Where(claim => marketCodes.Contains(claim.MarketCode))
            .GroupBy(claim => new { claim.MarketCode, claim.Status })
            .Select(group => new
            {
                group.Key.MarketCode,
                Status = group.Key.Status,
                Count = group.Count()
            })
            .OrderBy(summary => summary.MarketCode)
            .ThenBy(summary => summary.Status)
            .ToListAsync(cancellationToken);

        return groupedSummaries
            .Select(summary => new WorkloadSummaryDto(
                summary.MarketCode,
                summary.Status,
                summary.Count))
            .ToArray();
    }

    public async Task<ClaimDetailsDto?> GetDetailsAsync(
        GetClaimQuery query,
        CancellationToken cancellationToken)
    {
        var claim = await GetByIdAsync(query, cancellationToken);
        return claim is null ? null : ToDetailsDto(claim);
    }

    private static ClaimSummaryDto ToSummaryDto(Claim claim) =>
        new(
            claim.Id,
            claim.ReferenceNumber,
            claim.MarketCode,
            claim.Type,
            claim.Status,
            ToDateTimeOffset(claim.IncidentDate),
            ToDateTimeOffset(claim.ReportedAt),
            claim.EstimatedLiability,
            claim.ReserveAmount,
            claim.AssignedOfficerId);

    private static ClaimDetailsDto ToDetailsDto(Claim claim) =>
        new(
            claim.Id,
            claim.ReferenceNumber,
            claim.MarketCode,
            claim.Type,
            claim.Status,
            claim.ClaimantId,
            ToDateTimeOffset(claim.IncidentDate),
            ToDateTimeOffset(claim.ReportedAt),
            claim.Description,
            claim.EstimatedLiability,
            claim.ReserveAmount,
            claim.AssignedOfficerId,
            claim.InformationRequests.Select(request => new InformationRequestDto(
                request.Id,
                request.Question,
                request.Response,
                ToDateTimeOffset(request.RequestedAt),
                request.RespondedAt is null ? null : ToDateTimeOffset(request.RespondedAt.Value),
                request.RequestedByOfficerId)).ToArray(),
            claim.Assessment is null
                ? null
                : new AssessmentDto(
                    claim.Assessment.Notes,
                    claim.Assessment.RecommendedAmount,
                    claim.Assessment.AssessedByOfficerId,
                    ToDateTimeOffset(claim.Assessment.AssessedAt)),
            claim.Decision is null
                ? null
                : new DecisionDto(
                    claim.Decision.Outcome,
                    claim.Decision.Amount,
                    claim.Decision.Reason,
                    claim.Decision.DecidedByOfficerId,
                    ToDateTimeOffset(claim.Decision.DecidedAt)));

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
