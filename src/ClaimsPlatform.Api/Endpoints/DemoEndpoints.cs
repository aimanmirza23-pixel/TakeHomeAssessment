using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Endpoints;

public static class DemoEndpoints
{
    public static IEndpointRouteBuilder MapDemoEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/markets", () => MarketCatalog.All)
            .WithTags("Reference")
            .WithName("ListMarkets");

        app.MapGet("/api/demo/claimants", async (ClaimsDbContext db, CancellationToken ct) =>
                await db.Claimants
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .Select(x => new { x.Id, x.Name, x.MarketCode })
                    .ToListAsync(ct))
            .WithTags("Demo")
            .WithName("ListDemoClaimants");

        app.MapGet("/api/demo/officers", async (ClaimsDbContext db, CancellationToken ct) =>
                await db.Officers
                    .AsNoTracking()
                    .OrderBy(x => x.Name)
                    .Select(x => new { x.Id, x.Name, x.MarketCode, x.Team, x.Role })
                    .ToListAsync(ct))
            .WithTags("Demo")
            .WithName("ListDemoOfficers");

        return app;
    }
}
