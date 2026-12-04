using ClaimsPlatform.Api.Middleware;
using ClaimsPlatform.Application.Common;
using ClaimsPlatform.Application.DTOs;
using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Application.Queries;
using ClaimsPlatform.Domain.Enums;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ClaimsPlatform.Api.Endpoints;

public static class WorkloadEndpoints
{
    public static RouteGroupBuilder MapWorkloadEndpoints(
        this IEndpointRouteBuilder endpoints,
        IHostEnvironment environment)
    {
        var workload = endpoints.MapGroup("/api/workload")
            .WithTags("Workload")
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "ClaimsOfficer", "Officer", "Manager"));

        workload.MapGet("/", GetWorkloadAsync)
            .WithName("GetClaimWorkload")
            .WithSummary("Returns a paginated worklist for one market.")
            .WithDescription("Claims officers may view work only in the markets listed in X-Market-Codes.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        workload.MapGet("/summary", GetWorkloadSummaryAsync)
            .WithName("GetWorkloadSummary")
            .WithSummary("Returns claim counts grouped by status and market.")
            .WithDescription("Only requested markets listed in X-Market-Codes are included.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return workload;
    }

    private static async Task<Results<Ok<PagedResult<ClaimSummaryDto>>, ProblemHttpResult>> GetWorkloadAsync(
        string marketCode,
        string? assignedOfficerId,
        ClaimStatus? status,
        int? page,
        int? pageSize,
        HttpContext httpContext,
        IClaimsApplicationService service,
        CancellationToken cancellationToken)
    {
        var user = RequestUserContext.Get(httpContext);
        if (!user.CanAccessMarket(marketCode))
            return ApiEndpointResults.ForbiddenMarket();

        var result = await service.GetWorkloadAsync(
            new ClaimWorkloadQuery(marketCode, assignedOfficerId, status, page ?? 1, pageSize ?? 20),
            cancellationToken);
        return TypedResults.Ok(result);
    }

    private static async Task<Results<Ok<IReadOnlyList<WorkloadSummaryDto>>, ProblemHttpResult>>
        GetWorkloadSummaryAsync(
            string marketCodes,
            HttpContext httpContext,
            IClaimsApplicationService service,
            CancellationToken cancellationToken)
    {
        var requestedMarkets = marketCodes.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var user = RequestUserContext.Get(httpContext);
        if (requestedMarkets.Any(market => !user.CanAccessMarket(market)))
            return ApiEndpointResults.ForbiddenMarket();

        var result = await service.GetWorkloadSummaryAsync(
            new WorkloadSummaryQuery(requestedMarkets),
            cancellationToken);
        return TypedResults.Ok(result);
    }
}
