using ClaimsPlatform.Application.DTOs;
using ClaimsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ClaimsPlatform.Api.Endpoints;

public static class DemoEndpoints
{
    public static void MapDemoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
                "/api/demo/claimants",
                async Task<Ok<IReadOnlyList<DemoClaimantProfileDto>>> (
                    IClaimsApplicationService service,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await service.GetSeededClaimantsAsync(cancellationToken)))
            .WithName("GetDemoClaimants")
            .WithTags("Demo")
            .WithSummary("Lists fictional seeded claimant profiles for local development.");
    }
}
