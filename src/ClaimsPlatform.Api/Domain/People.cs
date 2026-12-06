namespace ClaimsPlatform.Api.Domain;

public sealed class Claimant
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MarketCode { get; set; } = string.Empty;
}

public sealed class Officer
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string MarketCode { get; set; } = string.Empty;
    public string Team { get; set; } = string.Empty;
    public string Role { get; set; } = "Officer";
}
