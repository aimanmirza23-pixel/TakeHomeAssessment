using ClaimsPlatform.Api.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Middleware;

/// <summary>
/// Maps domain rule violations to the status code the rule chose (403/404/409).
/// Without this, a rejected transition would surface as a 500.
/// </summary>
public sealed class DomainExceptionHandler(ILogger<DomainExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
        {
            return false;
        }

        logger.LogInformation(
            "Domain rule rejected {Method} {Path}: {Message}",
            httpContext.Request.Method,
            httpContext.Request.Path,
            domainException.Message);

        await Results.Problem(
                statusCode: domainException.StatusCode,
                title: "Request rejected",
                detail: domainException.Message)
            .ExecuteAsync(httpContext);

        return true;
    }
}

/// <summary>
/// Two officers updating the same claim version is a conflict, not a server fault.
/// </summary>
public sealed class ConcurrencyExceptionHandler(ILogger<ConcurrencyExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateConcurrencyException)
        {
            return false;
        }

        logger.LogWarning("Concurrency conflict on {Path}", httpContext.Request.Path);

        await Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Concurrent update",
                detail: "Another user changed this claim. Reload it and try again.")
            .ExecuteAsync(httpContext);

        return true;
    }
}
