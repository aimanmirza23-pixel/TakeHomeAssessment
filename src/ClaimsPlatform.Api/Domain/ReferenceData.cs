namespace ClaimsPlatform.Api.Domain;

public sealed record Market(string Code, string Name, string Currency);

public static class MarketCatalog
{
    public static IReadOnlyList<Market> All { get; } =
    [
        new("SG", "Singapore", "SGD"),
        new("MY", "Malaysia", "MYR"),
        new("TH", "Thailand", "THB"),
        new("HK", "Hong Kong", "HKD"),
        new("ID", "Indonesia", "IDR"),
        new("VN", "Vietnam", "VND")
    ];

    public static Market? Find(string? code) =>
        All.FirstOrDefault(market =>
            string.Equals(market.Code, code, StringComparison.OrdinalIgnoreCase));
}
