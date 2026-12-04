using System.Text.Json;
using ClaimsPlatform.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ClaimsPlatform.Api.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            DomainException domainError => MapDomainException(domainError),
            ValidationException => (StatusCodes.Status400BadRequest, "Validation failed"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            _ => (0, string.Empty)
        };

        if (statusCode == 0)
            return false;

        logger.LogWarning(exception, "Request rejected with {ProblemTitle}", title);
        httpContext.Response.StatusCode = statusCode;
        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).Distinct().ToArray());
            var validationProblem = new ValidationProblemDetails(errors)
            {
                Status = statusCode,
                Title = title,
                Instance = httpContext.Request.Path
            };
            httpContext.Response.ContentType = "application/problem+json";
            await httpContext.Response.WriteAsync(
                JsonSerializer.Serialize(validationProblem, JsonOptions),
                cancellationToken);
            return true;
        }

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = exception.Message,
            Instance = httpContext.Request.Path
        };
        if (exception is DomainException domainException)
            problem.Extensions["code"] = domainException.ErrorCode;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsync(
            JsonSerializer.Serialize(problem, JsonOptions),
            cancellationToken);
        return true;
    }

    private static (int StatusCode, string Title) MapDomainException(DomainException exception) =>
        exception.ErrorCode switch
        {
            "INFORMATION_REQUEST_NOT_FOUND" => (StatusCodes.Status404NotFound, "Information request not found"),
            "INVALID_CLAIM_TRANSITION" or
            "OFFICER_NOT_ASSIGNED" or
            "INFORMATION_ALREADY_ANSWERED" or
            "INFORMATION_OUTSTANDING" or
            "IDEMPOTENCY_KEY_REUSED" or
            "IDEMPOTENCY_REQUEST_IN_PROGRESS" => (StatusCodes.Status409Conflict, "Claim state conflict"),
            _ => (StatusCodes.Status400BadRequest, "Claim validation failed")
        };
}
