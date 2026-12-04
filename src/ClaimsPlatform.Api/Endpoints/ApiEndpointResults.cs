using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ClaimsPlatform.Api.Endpoints;

internal static class ApiEndpointResults
{
    public static ProblemHttpResult ForbiddenMarket() =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status403Forbidden,
            title: "The user is not authorized for this market.");

    public static string ScopedIdempotencyKey(HttpContext context, string operation)
    {
        var key = context.Request.Headers["Idempotency-Key"].ToString().Trim();
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        var user = Middleware.RequestUserContext.Get(context);
        var scope = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"{user.UserId}:{operation}")))[..16];
        return $"{scope}:{key}";
    }

    public static bool IsOwnClaim(Middleware.RequestUserContext user, Guid claimantId) =>
        Guid.TryParse(user.UserId, out var userId) && userId == claimantId;
}
