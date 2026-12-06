using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Endpoints;

internal static class ClaimEndpointHelpers
{
    internal static Task<Claim?> LoadClaimAsync(
        ClaimsDbContext db,
        Guid claimId,
        CancellationToken cancellationToken) =>
        db.Claims
            .Include(claim => claim.Claimant)
            .Include(claim => claim.AssignedOfficer)
            .Include(claim => claim.InformationRequests)
            .Include(claim => claim.Evidence)
            .Include(claim => claim.Timeline)
            .AsSplitQuery()
            .SingleOrDefaultAsync(claim => claim.Id == claimId, cancellationToken);

    internal static Task<Officer?> FindOfficerAsync(
        ClaimsDbContext db,
        Guid officerId,
        CancellationToken cancellationToken) =>
        db.Officers.SingleOrDefaultAsync(officer => officer.Id == officerId, cancellationToken);

    internal static IResult Problem(int statusCode, string title, string detail) =>
        Results.Problem(statusCode: statusCode, title: title, detail: detail);
}
