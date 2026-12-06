using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;
using ClaimsPlatform.Api.Events;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Endpoints;

public static class OfficerEndpoints
{
    public static IEndpointRouteBuilder MapOfficerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Officer");

        group.MapGet("/claims", GetQueueAsync)
            .WithName("GetClaimQueue")
            .Produces<IReadOnlyList<ClaimSummary>>();

        group.MapPost("/claims/{claimId:guid}/assign", AssignAsync)
            .WithName("AssignClaim")
            .Produces<ClaimDetail>()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/claims/{claimId:guid}/information-requests", RequestInformationAsync)
            .WithName("RequestInformation")
            .Produces<ClaimDetail>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/claims/{claimId:guid}/assess", AssessAsync)
            .WithName("AssessClaim")
            .Produces<ClaimDetail>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/claims/{claimId:guid}/decide", DecideAsync)
            .WithName("DecideClaim")
            .Produces<ClaimDetail>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/workload", GetWorkloadAsync)
            .WithName("GetWorkload")
            .Produces<WorkloadSummary>();

        return app;
    }

    private static async Task<IResult> GetQueueAsync(
        ClaimStatus? status,
        string? marketCode,
        Guid? assignedOfficerId,
        bool? unassigned,
        int? take,
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(marketCode) && MarketCatalog.Find(marketCode) is null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status400BadRequest, "Unknown market", $"'{marketCode}' is not a supported market.");
        }

        if (assignedOfficerId is not null)
        {
            var officer = await ClaimEndpointHelpers.FindOfficerAsync(db, assignedOfficerId.Value, cancellationToken);
            if (officer is null)
            {
                return ClaimEndpointHelpers.Problem(
                    StatusCodes.Status404NotFound, "Officer not found", "No officer exists with that id.");
            }

            if (!string.IsNullOrWhiteSpace(marketCode)
                && !string.Equals(officer.MarketCode, marketCode, StringComparison.OrdinalIgnoreCase))
            {
                return ClaimEndpointHelpers.Problem(
                    StatusCodes.Status403Forbidden,
                    "Market mismatch",
                    $"{officer.Name} works in {officer.MarketCode}, not {marketCode}.");
            }
        }

        var limit = Math.Clamp(take ?? 100, 1, 200);
        var query = db.Claims
            .AsNoTracking()
            .Include(claim => claim.Claimant)
            .Include(claim => claim.AssignedOfficer)
            .AsQueryable();

        if (status is not null)
        {
            query = query.Where(claim => claim.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(marketCode))
        {
            var code = marketCode.ToUpperInvariant();
            query = query.Where(claim => claim.MarketCode == code);
        }

        if (unassigned == true)
        {
            query = query.Where(claim => claim.AssignedOfficerId == null);
        }

        if (assignedOfficerId is not null)
        {
            query = query.Where(claim => claim.AssignedOfficerId == assignedOfficerId);
        }

        var claims = await query
            .OrderByDescending(claim => claim.ReportedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return Results.Ok(claims.Select(claim => claim.ToSummary()).ToList());
    }

    private static async Task<IResult> AssignAsync(
        Guid claimId,
        AssignClaimBody body,
        ClaimsDbContext db,
        ClaimEventHub hub,
        CancellationToken cancellationToken)
    {
        var claim = await ClaimEndpointHelpers.LoadClaimAsync(db, claimId, cancellationToken);
        if (claim is null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status404NotFound, "Claim not found", "No claim exists with that id.");
        }

        var officer = await ClaimEndpointHelpers.FindOfficerAsync(db, body.OfficerId, cancellationToken);
        if (officer is null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status404NotFound, "Officer not found", "No officer exists with that id.");
        }

        claim.Assign(officer);
        db.Outbox.Add(ClaimEvents.Assigned(claim));
        await db.SaveChangesAsync(cancellationToken);
        hub.Publish(claim.Id);

        return Results.Ok(claim.ToDetail());
    }

    private static async Task<IResult> RequestInformationAsync(
        Guid claimId,
        RequestInformationBody body,
        ClaimsDbContext db,
        ClaimEventHub hub,
        CancellationToken cancellationToken)
    {
        var claim = await ClaimEndpointHelpers.LoadClaimAsync(db, claimId, cancellationToken);
        if (claim is null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status404NotFound, "Claim not found", "No claim exists with that id.");
        }

        var officer = await ClaimEndpointHelpers.FindOfficerAsync(db, body.OfficerId, cancellationToken);
        if (officer is null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status404NotFound, "Officer not found", "No officer exists with that id.");
        }

        var request = claim.RequestInformation(officer, body.Question);
        db.Outbox.Add(ClaimEvents.InformationRequested(claim, request.Id));
        await db.SaveChangesAsync(cancellationToken);
        hub.Publish(claim.Id);

        return Results.Ok(claim.ToDetail());
    }

    private static async Task<IResult> AssessAsync(
        Guid claimId,
        AssessClaimBody body,
        ClaimsDbContext db,
        ClaimEventHub hub,
        CancellationToken cancellationToken)
    {
        var claim = await ClaimEndpointHelpers.LoadClaimAsync(db, claimId, cancellationToken);
        if (claim is null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status404NotFound, "Claim not found", "No claim exists with that id.");
        }

        var officer = await ClaimEndpointHelpers.FindOfficerAsync(db, body.OfficerId, cancellationToken);
        if (officer is null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status404NotFound, "Officer not found", "No officer exists with that id.");
        }

        claim.Assess(officer, body.AssessedAmount, body.Notes);
        db.Outbox.Add(ClaimEvents.Assessed(claim));
        await db.SaveChangesAsync(cancellationToken);
        hub.Publish(claim.Id);

        return Results.Ok(claim.ToDetail());
    }

    private static async Task<IResult> DecideAsync(
        Guid claimId,
        DecideClaimBody body,
        ClaimsDbContext db,
        ClaimEventHub hub,
        CancellationToken cancellationToken)
    {
        var claim = await ClaimEndpointHelpers.LoadClaimAsync(db, claimId, cancellationToken);
        if (claim is null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status404NotFound, "Claim not found", "No claim exists with that id.");
        }

        var officer = await ClaimEndpointHelpers.FindOfficerAsync(db, body.OfficerId, cancellationToken);
        if (officer is null)
        {
            return ClaimEndpointHelpers.Problem(
                StatusCodes.Status404NotFound, "Officer not found", "No officer exists with that id.");
        }

        claim.Decide(officer, body.Outcome, body.Reason);
        db.Outbox.Add(ClaimEvents.Decided(claim));
        await db.SaveChangesAsync(cancellationToken);
        hub.Publish(claim.Id);

        return Results.Ok(claim.ToDetail());
    }

    private static async Task<IResult> GetWorkloadAsync(
        ClaimsDbContext db,
        CancellationToken cancellationToken)
    {
        // Decimals and DateTimeOffsets are aggregated in memory: SQLite cannot SUM decimal,
        // and doing it here keeps the query portable. The working set is small by design.
        var officers = await db.Officers
            .AsNoTracking()
            .Where(officer => officer.Role == "Officer")
            .OrderBy(officer => officer.Name)
            .ToListAsync(cancellationToken);

        var openClaims = await db.Claims
            .AsNoTracking()
            .Where(claim => claim.Status != ClaimStatus.Settled && claim.Status != ClaimStatus.Rejected)
            .ToListAsync(cancellationToken);

        var decidedClaims = await db.Claims
            .AsNoTracking()
            .Where(claim => claim.Status == ClaimStatus.Settled || claim.Status == ClaimStatus.Rejected)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var recentCutoff = now.AddDays(-7);

        var rows = officers.Select(officer =>
        {
            var assigned = openClaims.Where(claim => claim.AssignedOfficerId == officer.Id).ToList();
            var oldestOpenDays = assigned.Count == 0
                ? 0
                : (int)Math.Floor(assigned.Max(claim => (now - claim.ReportedAt).TotalDays));

            return new OfficerWorkload(
                officer.Id,
                officer.Name,
                officer.MarketCode,
                assigned.Count,
                assigned.Count(claim => claim.Status == ClaimStatus.UnderReview),
                assigned.Count(claim => claim.Status == ClaimStatus.InformationRequested),
                assigned.Count(claim => claim.Status == ClaimStatus.Assessed),
                decidedClaims.Count(claim =>
                    claim.AssignedOfficerId == officer.Id && claim.DecidedAt >= recentCutoff),
                Math.Max(0, oldestOpenDays));
        }).ToList();

        return Results.Ok(new WorkloadSummary(
            openClaims.Count(claim => claim.AssignedOfficerId is null),
            openClaims.Count,
            rows));
    }
}
