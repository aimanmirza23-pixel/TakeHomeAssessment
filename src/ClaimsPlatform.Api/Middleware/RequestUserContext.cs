namespace ClaimsPlatform.Api.Middleware;

public sealed record RequestUserContext(
    string UserId,
    string Role,
    IReadOnlySet<string> MarketCodes)
{
    private const string ItemKey = "ClaimsPlatform.RequestUserContext";

    public bool CanAccessMarket(string marketCode) =>
        MarketCodes.Contains(marketCode);

    public static RequestUserContext? TryCreate(HttpContext context)
    {
        var userId = context.Request.Headers["X-User-Id"].ToString().Trim();
        var role = context.Request.Headers["X-User-Role"].ToString().Trim();
        var markets = context.Request.Headers["X-Market-Codes"]
            .ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(code => code.ToUpperInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(userId) ||
            userId.Length > 100 ||
            userId.Any(char.IsControl) ||
            string.IsNullOrWhiteSpace(role) ||
            role.Length > 50 ||
            role.Any(char.IsControl) ||
            markets.Count == 0)
        {
            return null;
        }

        return new RequestUserContext(userId, role, markets);
    }

    public static RequestUserContext Get(HttpContext context) =>
        context.Items.TryGetValue(ItemKey, out var value) && value is RequestUserContext user
            ? user
            : throw new InvalidOperationException("The request role filter did not establish a user context.");

    public static void Set(HttpContext context, RequestUserContext user) =>
        context.Items[ItemKey] = user;
}
