namespace ClaimsPlatform.Application.Models;

public sealed record IdempotencyEntry(
    string RequestHash,
    int ResponseStatusCode,
    string ResponseBody,
    DateTimeOffset ExpiresAt);
