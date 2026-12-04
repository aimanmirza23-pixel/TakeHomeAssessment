using ClaimsPlatform.Api.Middleware;
using ClaimsPlatform.Application.DTOs;
using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Application.Queries;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ClaimsPlatform.Api.Endpoints;

public static class ManagerEndpoints
{
    public static RouteGroupBuilder MapManagerEndpoints(
        this IEndpointRouteBuilder endpoints,
        IHostEnvironment environment)
    {
        var managers = endpoints.MapGroup("/api")
            .WithTags("Manager")
            .AddEndpointFilter(new RoleAuthorizationFilter(environment, "Manager"));

        managers.MapGet("/liability-exposure", GetLiabilityExposureAsync)
            .WithName("GetLiabilityExposure")
            .WithSummary("Returns outstanding liability grouped by requested market.")
            .WithDescription("Only markets listed in the manager's X-Market-Codes may be queried.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        managers.MapGet("/workload/summary", GetWorkloadSummaryAsync)
            .WithName("GetWorkloadSummary")
            .WithSummary("Returns claim counts grouped by status and market.")
            .WithDescription("Only markets listed in the manager's X-Market-Codes may be queried.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return managers;
    }

    private static async Task<Results<Ok<IReadOnlyList<LiabilityExposureDto>>, ProblemHttpResult>>
        GetLiabilityExposureAsync(
            string marketCodes,
            HttpContext httpContext,
            IClaimsApplicationService service,
            CancellationToken cancellationToken)
    {
        var requestedMarkets = ParseMarketCodes(marketCodes);
        var user = RequestUserContext.Get(httpContext);
        if (requestedMarkets.Any(market => !user.CanAccessMarket(market)))
            return ApiEndpointResults.ForbiddenMarket();

        var result = await service.GetLiabilityExposureAsync(
            new LiabilityExposureQuery(requestedMarkets),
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
        var requestedMarkets = ParseMarketCodes(marketCodes);
        var user = RequestUserContext.Get(httpContext);
        if (requestedMarkets.Any(market => !user.CanAccessMarket(market)))
            return ApiEndpointResults.ForbiddenMarket();

        var result = await service.GetWorkloadSummaryAsync(
            new WorkloadSummaryQuery(requestedMarkets),
            cancellationToken);
        return TypedResults.Ok(result);
    }

    private static string[] ParseMarketCodes(string marketCodes) =>
        marketCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
