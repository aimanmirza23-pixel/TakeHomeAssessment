using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Endpoints;

public static class ClaimantEndpoints
{
    public static IEndpointRouteBuilder MapClaimantEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Claimant");

        group.MapPost("/claims", SubmitClaimAsync)
            .WithName("SubmitClaim")
            .Produces<ClaimDetail>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/claims/{claimId:guid}", GetClaimAsync)
            .WithName("GetClaim")
            .Produces<ClaimDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/claimants/{claimantId:guid}/claims", ListClaimantClaimsAsync)
            .WithName("ListClaimantClaims")
            .Produces<IReadOnlyList<ClaimSummary>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/claims/{claimId:guid}/information-responses", ProvideInformationAsync)
            .WithName("ProvideInformation")
            .Produces<ClaimDetail>()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> SubmitClaimAsync(
        SubmitClaimRequest request,
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        var claimant = await db.Claimants
            .SingleOrDefaultAsync(x => x.Id == request.ClaimantId, cancellationToken);

        if (claimant is null)
        {
            return Problem(StatusCodes.Status404NotFound, "Claimant not found",
                "No claimant exists with that id.");
        }

        if (!string.Equals(claimant.MarketCode, request.MarketCode, StringComparison.OrdinalIgnoreCase))
        {
            return Problem(StatusCodes.Status403Forbidden, "Market mismatch",
                $"{claimant.Name} belongs to {claimant.MarketCode}, not {request.MarketCode}.");
        }

        var claim = Claim.Create(
            claimant,
            request.Type,
            request.IncidentDate,
            request.Description,
            request.EstimatedLiability);

        db.Claims.Add(claim);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/claims/{claim.Id}", claim.ToDetail());
    }

    private static async Task<IResult> GetClaimAsync(
        Guid claimId,
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        var claim = await LoadClaimAsync(db, claimId, cancellationToken);

        return claim is null
            ? Problem(StatusCodes.Status404NotFound, "Claim not found", "No claim exists with that id.")
            : Results.Ok(claim.ToDetail());
    }

    private static async Task<IResult> ListClaimantClaimsAsync(
        Guid claimantId,
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        var exists = await db.Claimants.AnyAsync(x => x.Id == claimantId, cancellationToken);
        if (!exists)
        {
            return Problem(StatusCodes.Status404NotFound, "Claimant not found",
                "No claimant exists with that id.");
        }

        var claims = await db.Claims
            .AsNoTracking()
            .Include(claim => claim.Claimant)
            .Include(claim => claim.AssignedOfficer)
            .Where(claim => claim.ClaimantId == claimantId)
            .OrderByDescending(claim => claim.ReportedAt)
            .ToListAsync(cancellationToken);

        return Results.Ok(claims.Select(claim => claim.ToSummary()).ToList());
    }

    private static async Task<IResult> ProvideInformationAsync(
        Guid claimId,
        ProvideInformationBody body,
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        var claim = await LoadClaimAsync(db, claimId, cancellationToken);
        if (claim is null)
        {
            return Problem(StatusCodes.Status404NotFound, "Claim not found", "No claim exists with that id.");
        }

        var claimant = await db.Claimants
            .SingleOrDefaultAsync(x => x.Id == body.ClaimantId, cancellationToken);

        if (claimant is null)
        {
            return Problem(StatusCodes.Status404NotFound, "Claimant not found",
                "No claimant exists with that id.");
        }

        claim.ProvideInformation(claimant, body.InformationRequestId, body.Response);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(claim.ToDetail());
    }

    private static Task<Claim?> LoadClaimAsync(
        ClaimsDbContext db,
        Guid claimId,
        CancellationToken cancellationToken) =>
        db.Claims
            .Include(claim => claim.Claimant)
            .Include(claim => claim.AssignedOfficer)
            .Include(claim => claim.InformationRequests)
            .Include(claim => claim.Timeline)
            .AsSplitQuery()
            .SingleOrDefaultAsync(claim => claim.Id == claimId, cancellationToken);

    private static IResult Problem(int statusCode, string title, string detail) =>
        Results.Problem(statusCode: statusCode, title: title, detail: detail);
}
