using ClaimsPlatform.Api.Contracts;
using ClaimsPlatform.Api.Middleware;
using ClaimsPlatform.Application.Common;
using ClaimsPlatform.Application.Commands;
using ClaimsPlatform.Application.DTOs;
using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Application.Queries;
using ClaimsPlatform.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ClaimsPlatform.Api.Endpoints;

public static class ClaimEndpoints
{
    public static RouteGroupBuilder MapClaimEndpoints(
        this IEndpointRouteBuilder endpoints,
        IHostEnvironment environment)
    {
        var claims = endpoints.MapGroup("/api/claims")
            .WithTags("Claims");

        claims.MapGet("/", GetClaimantClaimsAsync)
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "Claimant"))
            .WithName("GetClaimantClaims")
            .WithSummary("Returns the authenticated claimant's claims in one market.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        claims.MapPost("/", SubmitClaimAsync)
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "Claimant"))
            .WithName("SubmitClaim")
            .WithSummary("Submits a claim for the authenticated claimant.")
            .WithDescription("Creates a claim in a permitted market. Requires an Idempotency-Key header.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        claims.MapGet("/{claimId:guid}", GetClaimAsync)
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "Claimant", "ClaimsOfficer", "Manager"))
            .WithName("GetClaimById")
            .WithSummary("Returns claim details in the specified market.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        claims.MapPost("/{claimId:guid}/assign", AssignClaimAsync)
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "ClaimsOfficer", "Officer"))
            .WithName("AssignClaim")
            .WithSummary("Assigns the claim to the current officer.")
            .WithDescription("Assignment moves a submitted claim into review. Requires an Idempotency-Key header.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        claims.MapPost("/{claimId:guid}/status", ProgressClaimStatusAsync)
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "ClaimsOfficer", "Officer"))
            .WithName("ProgressClaimStatus")
            .WithSummary("Starts review for a submitted claim.")
            .WithDescription("UnderReview is the only status accepted here; other transitions use their dedicated action routes.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        claims.MapPost("/{claimId:guid}/information-requests", RequestInformationAsync)
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "ClaimsOfficer", "Officer"))
            .WithName("RequestClaimInformation")
            .WithSummary("Requests additional information from the claimant.")
            .WithDescription("Requires an Idempotency-Key header.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        claims.MapPost("/{claimId:guid}/information-responses", ProvideInformationAsync)
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "Claimant"))
            .WithName("ProvideClaimInformation")
            .WithSummary("Provides a response to an outstanding information request.")
            .WithDescription("The authenticated claimant must own the claim. Requires an Idempotency-Key header.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        claims.MapPost("/{claimId:guid}/assess", AssessClaimAsync)
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "ClaimsOfficer", "Officer"))
            .WithName("AssessClaim")
            .WithSummary("Records an assessment for a claim.")
            .WithDescription("Requires an Idempotency-Key header.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        claims.MapPost("/{claimId:guid}/decide", DecideClaimAsync)
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "ClaimsOfficer", "Officer"))
            .WithName("DecideClaim")
            .WithSummary("Settles or rejects an assessed claim.")
            .WithDescription("A rejected decision requires amount zero. Requires an Idempotency-Key header.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return claims;
    }

    private static async Task<Results<Ok<PagedResult<ClaimSummaryDto>>, ProblemHttpResult>>
        GetClaimantClaimsAsync(
            string marketCode,
            int? page,
            int? pageSize,
            HttpContext httpContext,
            IClaimsApplicationService service,
            CancellationToken cancellationToken)
    {
        var user = RequestUserContext.Get(httpContext);
        if (!user.CanAccessMarket(marketCode))
            return ApiEndpointResults.ForbiddenMarket();

        if (!Guid.TryParse(user.UserId, out var claimantId))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Claimant user ID must be a valid profile identifier.");
        }

        var result = await service.GetClaimantClaimsAsync(
            new ClaimantClaimsQuery(claimantId, marketCode, page ?? 1, pageSize ?? 20),
            cancellationToken);
        return TypedResults.Ok(result);
    }

    private static async Task<Results<Created<ClaimDetailsDto>, ProblemHttpResult>> SubmitClaimAsync(
        SubmitClaimRequest request,
        HttpContext httpContext,
        IClaimsApplicationService service,
        CancellationToken cancellationToken)
    {
        var user = RequestUserContext.Get(httpContext);
        if (!ApiEndpointResults.IsOwnClaim(user, request.ClaimantId))
            return TypedResults.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "A claimant can only submit a claim for their own profile.");
        if (!user.CanAccessMarket(request.MarketCode))
            return ApiEndpointResults.ForbiddenMarket();

        var command = new SubmitClaimCommand(
            request.MarketCode,
            request.Type,
            request.ClaimantId,
            request.IncidentDate.UtcDateTime,
            request.Description,
            request.EstimatedLiability,
            request.ReferenceNumber);
        var claim = await service.SubmitClaimAsync(
            command,
            ApiEndpointResults.ScopedIdempotencyKey(httpContext, "submit"),
            cancellationToken);

        var location = $"/api/claims/{claim.ClaimId}?marketCode={Uri.EscapeDataString(claim.MarketCode)}";
        return TypedResults.Created(location, claim);
    }

    private static async Task<Results<Ok<ClaimDetailsDto>, NotFound, ProblemHttpResult>> GetClaimAsync(
        Guid claimId,
        string marketCode,
        HttpContext httpContext,
        IClaimsApplicationService service,
        CancellationToken cancellationToken)
    {
        var user = RequestUserContext.Get(httpContext);
        if (!user.CanAccessMarket(marketCode))
            return ApiEndpointResults.ForbiddenMarket();

        var claim = await service.GetClaimAsync(
            new GetClaimQuery(claimId, marketCode),
            cancellationToken);
        if (claim is null ||
            (string.Equals(user.Role, "Claimant", StringComparison.OrdinalIgnoreCase) &&
             !ApiEndpointResults.IsOwnClaim(user, claim.ClaimantId)))
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(claim);
    }

    private static async Task<Results<Ok<ClaimDetailsDto>, ProblemHttpResult>> AssignClaimAsync(
        Guid claimId,
        string marketCode,
        HttpContext httpContext,
        IClaimsApplicationService service,
        CancellationToken cancellationToken)
    {
        var user = RequestUserContext.Get(httpContext);
        if (!user.CanAccessMarket(marketCode))
            return ApiEndpointResults.ForbiddenMarket();

        var claim = await service.AssignClaimAsync(
            new AssignClaimCommand(claimId, marketCode, user.UserId),
            ApiEndpointResults.ScopedIdempotencyKey(httpContext, "assign"),
            cancellationToken);
        return TypedResults.Ok(claim);
    }

    private static async Task<Results<Ok<ClaimDetailsDto>, ProblemHttpResult>> ProgressClaimStatusAsync(
        Guid claimId,
        string marketCode,
        ClaimStatusRequest request,
        HttpContext httpContext,
        IClaimsApplicationService service,
        CancellationToken cancellationToken)
    {
        if (request.Status != ClaimStatus.UnderReview)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Use the dedicated claim action route for this status transition.");
        }

        var user = RequestUserContext.Get(httpContext);
        if (!user.CanAccessMarket(marketCode))
            return ApiEndpointResults.ForbiddenMarket();

        var claim = await service.AssignClaimAsync(
            new AssignClaimCommand(claimId, marketCode, user.UserId),
            ApiEndpointResults.ScopedIdempotencyKey(httpContext, "status"),
            cancellationToken);
        return TypedResults.Ok(claim);
    }

    private static async Task<Results<Ok<ClaimDetailsDto>, ProblemHttpResult>> RequestInformationAsync(
        Guid claimId,
        string marketCode,
        RequestInformationRequest request,
        HttpContext httpContext,
        IClaimsApplicationService service,
        CancellationToken cancellationToken)
    {
        var user = RequestUserContext.Get(httpContext);
        if (!user.CanAccessMarket(marketCode))
            return ApiEndpointResults.ForbiddenMarket();

        var claim = await service.RequestInformationAsync(
            new RequestInformationCommand(claimId, marketCode, user.UserId, request.Question),
            ApiEndpointResults.ScopedIdempotencyKey(httpContext, "information-request"),
            cancellationToken);
        return TypedResults.Ok(claim);
    }

    private static async Task<Results<Ok<ClaimDetailsDto>, NotFound, ProblemHttpResult>> ProvideInformationAsync(
        Guid claimId,
        string marketCode,
        ProvideInformationRequest request,
        HttpContext httpContext,
        IClaimsApplicationService service,
        CancellationToken cancellationToken)
    {
        var user = RequestUserContext.Get(httpContext);
        if (!user.CanAccessMarket(marketCode))
            return ApiEndpointResults.ForbiddenMarket();

        var query = new GetClaimQuery(claimId, marketCode);
        var existingClaim = await service.GetClaimAsync(query, cancellationToken);
        if (existingClaim is null || !ApiEndpointResults.IsOwnClaim(user, existingClaim.ClaimantId))
            return TypedResults.NotFound();

        var claim = await service.ProvideInformationAsync(
            new ProvideInformationCommand(claimId, request.InformationRequestId, request.Response),
            marketCode,
            ApiEndpointResults.ScopedIdempotencyKey(httpContext, "information-response"),
            cancellationToken);
        return TypedResults.Ok(claim);
    }

    private static async Task<Results<Ok<ClaimDetailsDto>, ProblemHttpResult>> AssessClaimAsync(
        Guid claimId,
        string marketCode,
        AssessClaimRequest request,
        HttpContext httpContext,
        IClaimsApplicationService service,
        CancellationToken cancellationToken)
    {
        var user = RequestUserContext.Get(httpContext);
        if (!user.CanAccessMarket(marketCode))
            return ApiEndpointResults.ForbiddenMarket();

        var claim = await service.AssessClaimAsync(
            new AssessClaimCommand(
                claimId,
                marketCode,
                user.UserId,
                request.Notes,
                request.RecommendedAmount),
            ApiEndpointResults.ScopedIdempotencyKey(httpContext, "assess"),
            cancellationToken);
        return TypedResults.Ok(claim);
    }

    private static async Task<Results<Ok<ClaimDetailsDto>, ProblemHttpResult>> DecideClaimAsync(
        Guid claimId,
        string marketCode,
        DecideClaimRequest request,
        HttpContext httpContext,
        IClaimsApplicationService service,
        CancellationToken cancellationToken)
    {
        var user = RequestUserContext.Get(httpContext);
        if (!user.CanAccessMarket(marketCode))
            return ApiEndpointResults.ForbiddenMarket();

        var idempotencyKey = ApiEndpointResults.ScopedIdempotencyKey(httpContext, "decide");
        var claim = request.Outcome switch
        {
            DecisionOutcome.Settled => await service.SettleClaimAsync(
                new SettleClaimCommand(
                    claimId,
                    marketCode,
                    user.UserId,
                    request.Amount,
                    request.Reason),
                idempotencyKey,
                cancellationToken),
            DecisionOutcome.Rejected when request.Amount == 0 => await service.RejectClaimAsync(
                new RejectClaimCommand(claimId, marketCode, user.UserId, request.Reason),
                idempotencyKey,
                cancellationToken),
            DecisionOutcome.Rejected => throw new FluentValidation.ValidationException(
                "A rejected decision must have an amount of zero."),
            _ => throw new FluentValidation.ValidationException("A supported decision outcome is required.")
        };
        return TypedResults.Ok(claim);
    }
}
