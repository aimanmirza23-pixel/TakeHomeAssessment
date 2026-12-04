using Microsoft.AspNetCore.Mvc;

namespace ClaimsPlatform.Api.Middleware;

public sealed class RoleAuthorizationFilter : IEndpointFilter
{
    private readonly IHostEnvironment _environment;
    private readonly HashSet<string> _allowedRoles;

    public RoleAuthorizationFilter(IHostEnvironment environment, params string[] allowedRoles)
    {
        _environment = environment;
        _allowedRoles = allowedRoles.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        if (!_environment.IsDevelopment())
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Development role headers are disabled outside Development.");
        }

        var user = RequestUserContext.TryCreate(context.HttpContext);
        if (user is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Valid X-User-Id, X-User-Role, and X-Market-Codes headers are required.");
        }

        if (!_allowedRoles.Contains(user.Role))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "The current role is not permitted to perform this operation.");
        }

        RequestUserContext.Set(context.HttpContext, user);
        return await next(context);
    }
}
