using ClaimsPlatform.Domain.Common;
using ClaimsPlatform.Domain.Exceptions;
using ClaimsPlatform.Domain.ValueObjects;

namespace ClaimsPlatform.Domain.Entities;

public class Claimant : Entity
{
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string PreferredMarketCode { get; private set; } = string.Empty;

    private Claimant() { } // EF

    public Claimant(string fullName, string email, string preferredMarketCode, string? phone = null)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name is required", nameof(fullName));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required", nameof(email));
        if (!Market.IsValidCode(preferredMarketCode))
            throw new DomainException("INVALID_MARKET", $"Market code '{preferredMarketCode}' is not supported.");

        FullName = fullName.Trim();
        Email = email.Trim().ToLowerInvariant();
        Phone = phone?.Trim();
        PreferredMarketCode = preferredMarketCode.ToUpperInvariant();
    }

    public void UpdateContact(string? phone, string? email)
    {
        if (!string.IsNullOrWhiteSpace(phone))
            Phone = phone.Trim();
        if (!string.IsNullOrWhiteSpace(email))
            Email = email.Trim().ToLowerInvariant();
    }
}
