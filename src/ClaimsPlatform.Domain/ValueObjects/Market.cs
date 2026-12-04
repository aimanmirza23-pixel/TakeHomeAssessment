namespace ClaimsPlatform.Domain.ValueObjects;

/// <summary>
/// Represents one of the six APAC markets.
/// Treated as a first-class concept for multi-market support.
/// </summary>
public sealed class Market : IEquatable<Market>
{
    public string Code { get; }
    public string Name { get; }
    public string Currency { get; }
    public string TimeZone { get; }

    private Market(string code, string name, string currency, string timeZone)
    {
        Code = code;
        Name = name;
        Currency = currency;
        TimeZone = timeZone;
    }

    // The six markets required by the brief
    public static readonly Market Singapore = new("SG", "Singapore", "SGD", "Asia/Singapore");
    public static readonly Market Malaysia   = new("MY", "Malaysia",   "MYR", "Asia/Kuala_Lumpur");
    public static readonly Market Thailand   = new("TH", "Thailand",   "THB", "Asia/Bangkok");
    public static readonly Market HongKong   = new("HK", "Hong Kong",  "HKD", "Asia/Hong_Kong");
    public static readonly Market Indonesia  = new("ID", "Indonesia",  "IDR", "Asia/Jakarta");
    public static readonly Market Vietnam    = new("VN", "Vietnam",    "VND", "Asia/Ho_Chi_Minh");

    public static readonly IReadOnlyCollection<Market> All = new[]
    {
        Singapore, Malaysia, Thailand, HongKong, Indonesia, Vietnam
    };

    public static Market FromCode(string code)
    {
        var market = All.FirstOrDefault(m => 
            string.Equals(m.Code, code, StringComparison.OrdinalIgnoreCase));

        if (market is null)
            throw new ArgumentException($"Unknown market code: '{code}'. Valid codes: {string.Join(", ", All.Select(m => m.Code))}");

        return market;
    }

    public static bool IsValidCode(string code) =>
        All.Any(m => string.Equals(m.Code, code, StringComparison.OrdinalIgnoreCase));

    public bool Equals(Market? other) =>
        other is not null && string.Equals(Code, other.Code, StringComparison.OrdinalIgnoreCase);

    public override bool Equals(object? obj) => Equals(obj as Market);

    public override int GetHashCode() => Code.GetHashCode(StringComparison.OrdinalIgnoreCase);

    public override string ToString() => $"{Name} ({Code})";
}
