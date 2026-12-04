using ClaimsPlatform.Domain.Common;
using ClaimsPlatform.Domain.Enums;
using ClaimsPlatform.Domain.Exceptions;
using ClaimsPlatform.Domain.ValueObjects;

namespace ClaimsPlatform.Domain.Entities;

/// <summary>
/// Aggregate root for a claim.
/// Every claim belongs to exactly one market.
/// </summary>
public class Claim : AggregateRoot
{
    public string ReferenceNumber { get; private set; } = string.Empty;
    public string MarketCode { get; private set; } = string.Empty;
    public ClaimType Type { get; private set; }
    public ClaimStatus Status { get; private set; }
    public Guid ClaimantId { get; private set; }
    public DateTime IncidentDate { get; private set; }
    public DateTime ReportedAt { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal EstimatedLiability { get; private set; }
    public decimal ReserveAmount { get; private set; }
    public string? AssignedOfficerId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Concurrency token
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    // Navigation / child collections
    private readonly List<InformationRequest> _informationRequests = new();
    public IReadOnlyCollection<InformationRequest> InformationRequests => _informationRequests.AsReadOnly();

    public Assessment? Assessment { get; private set; }
    public Decision? Decision { get; private set; }

    private Claim() { } // EF

    /// <summary>
    /// Factory used when a claimant submits a new claim.
    /// Behaviour methods (Assign, RequestInformation, etc.) will be added in Step 2.
    /// </summary>
    public static Claim Submit(
        string marketCode,
        ClaimType type,
        Guid claimantId,
        DateTime incidentDate,
        string description,
        decimal estimatedLiability,
        string? referenceNumber = null)
    {
        if (!Market.IsValidCode(marketCode))
            throw new DomainException("INVALID_MARKET", $"Market code '{marketCode}' is not supported.");

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("INVALID_DESCRIPTION", "Description is required.");

        if (estimatedLiability < 0)
            throw new DomainException("INVALID_AMOUNT", "Estimated liability cannot be negative.");

        if (incidentDate > DateTime.UtcNow.Date.AddDays(1))
            throw new DomainException("INVALID_INCIDENT_DATE", "Incident date cannot be in the future.");

        var claim = new Claim
        {
            MarketCode = marketCode.ToUpperInvariant(),
            Type = type,
            Status = ClaimStatus.Submitted,
            ClaimantId = claimantId,
            IncidentDate = incidentDate.Date,
            ReportedAt = DateTime.UtcNow,
            Description = description.Trim(),
            EstimatedLiability = estimatedLiability,
            ReserveAmount = estimatedLiability, // initial reserve = estimate
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ReferenceNumber = referenceNumber ?? GenerateReferenceNumber(marketCode, type)
        };

        return claim;
    }

    private static string GenerateReferenceNumber(string marketCode, ClaimType type)
    {
        var typeCode = type == ClaimType.Motor ? "M" : "P";
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var suffix = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        return $"{marketCode.ToUpperInvariant()}-{typeCode}-{timestamp}-{suffix}";
    }

    // Placeholder for Step 2 – behaviour methods will be added here
    // public void Assign(...)
    // public void RequestInformation(...)
    // public void ProvideInformation(...)
    // public void Assess(...)
    // public void Settle(...)
    // public void Reject(...)
}
