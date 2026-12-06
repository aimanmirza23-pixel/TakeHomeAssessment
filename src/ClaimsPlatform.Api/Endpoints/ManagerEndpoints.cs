using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Endpoints;

public static class ManagerEndpoints
{
    public static IEndpointRouteBuilder MapManagerEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/manager/summary", GetSummaryAsync)
            .WithTags("Manager")
            .WithName("GetManagerSummary")
            .Produces<ManagerSummary>();

        return app;
    }

    private static async Task<IResult> GetSummaryAsync(
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        // Exposure is grouped by market AND currency. Unlike currencies are never summed.
        // Sums run in memory because SQLite cannot aggregate decimal columns.
        var claims = await db.Claims
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var openClaims = claims
            .Where(claim => claim.Status is not (ClaimStatus.Settled or ClaimStatus.Rejected))
            .ToList();

        var statusCounts = claims
            .GroupBy(claim => claim.Status)
            .OrderBy(group => group.Key)
            .Select(group => new StatusCount(group.Key, group.Count()))
            .ToList();

        var exposure = openClaims
            .GroupBy(claim => new { claim.MarketCode, claim.Currency })
            .OrderBy(group => group.Key.MarketCode)
            .Select(group => new MarketExposure(
                group.Key.MarketCode,
                group.Key.Currency,
                group.Count(),
                group.Sum(claim => claim.EstimatedLiability),
                group.Sum(claim => claim.ReserveAmount)))
            .ToList();

        return Results.Ok(new ManagerSummary(
            claims.Count,
            openClaims.Count,
            openClaims.Count(claim => claim.AssignedOfficerId is null),
            openClaims.Count(claim => claim.Status == ClaimStatus.InformationRequested),
            claims.Count(claim => claim.Status == ClaimStatus.Settled),
            claims.Count(claim => claim.Status == ClaimStatus.Rejected),
            statusCounts,
            exposure));
    }
}
