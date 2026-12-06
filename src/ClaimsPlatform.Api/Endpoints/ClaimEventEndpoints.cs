using System.Text.Json;
using System.Threading.Channels;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Events;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Endpoints;

public static class ClaimEventEndpoints
{
    private static readonly TimeSpan Heartbeat = TimeSpan.FromSeconds(15);

    public static IEndpointRouteBuilder MapClaimEventEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/claims/{claimId:guid}/events", StreamClaimAsync)
            .WithTags("Live")
            .WithName("StreamClaimEvents")
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/api/events/claims", StreamPortfolioAsync)
            .WithTags("Live")
            .WithName("StreamPortfolioEvents")
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream");

        return app;
    }

    private static async Task StreamClaimAsync(
        Guid claimId,
        HttpContext context,
        ClaimsDbContext db,
        ClaimEventHub hub,
        CancellationToken cancellationToken)
    {
        if (!await db.Claims.AnyAsync(claim => claim.Id == claimId, cancellationToken))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var (subscriptionId, reader) = hub.Subscribe(claimId);
        await StreamAsync(
            context,
            reader,
            cancellationToken,
            () => hub.Unsubscribe(claimId, subscriptionId));
    }

    private static async Task StreamPortfolioAsync(
        HttpContext context,
        ClaimEventHub hub,
        CancellationToken cancellationToken)
    {
        var (subscriptionId, reader) = hub.SubscribePortfolio();
        await StreamAsync(
            context,
            reader,
            cancellationToken,
            () => hub.UnsubscribePortfolio(subscriptionId));
    }

    private static async Task StreamAsync(
        HttpContext context,
        ChannelReader<Guid> reader,
        CancellationToken cancellationToken,
        Action unsubscribe)
    {
        context.Response.ContentType = "text/event-stream";
        context.Response.Headers.CacheControl = "no-cache, no-transform";
        context.Response.Headers.Connection = "keep-alive";
        context.Response.Headers["X-Accel-Buffering"] = "no";
        context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        try
        {
            await WriteAsync(context, ": connected\n\n", cancellationToken);

            while (!cancellationToken.IsCancellationRequested)
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                wait.CancelAfter(Heartbeat);

                try
                {
                    if (!await reader.WaitToReadAsync(wait.Token))
                    {
                        break;
                    }

                    while (reader.TryRead(out var updatedClaimId))
                    {
                        var data = JsonSerializer.Serialize(
                            new { claimId = updatedClaimId },
                            JsonSerializerOptions.Web);

                        await WriteAsync(context, $"event: claim-updated\ndata: {data}\n\n", cancellationToken);
                    }
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    await WriteAsync(context, ": heartbeat\n\n", cancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected — normal for a long-lived stream.
        }
        catch (IOException)
        {
            // Socket closed mid-write.
        }
        finally
        {
            unsubscribe();
        }
    }

    private static async Task WriteAsync(HttpContext context, string payload, CancellationToken cancellationToken)
    {
        await context.Response.WriteAsync(payload, cancellationToken);
        await context.Response.Body.FlushAsync(cancellationToken);
    }
}
