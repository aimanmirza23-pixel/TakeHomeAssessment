using System.ComponentModel.DataAnnotations;
using ClaimsPlatform.Domain.Enums;

namespace ClaimsPlatform.Api.Contracts;

/// <summary>Payload for submitting a claim on behalf of the authenticated claimant.</summary>
public sealed record SubmitClaimRequest
{
    /// <summary>Two-letter code for the market that owns the claim.</summary>
    [Required, MaxLength(2)]
    public required string MarketCode { get; init; }

    /// <summary>Claim category.</summary>
    [EnumDataType(typeof(ClaimType))]
    public required ClaimType Type { get; init; }

    /// <summary>Identifier of the claimant profile submitting the claim.</summary>
    [Required]
    public required Guid ClaimantId { get; init; }

    /// <summary>Date of the incident, including its UTC offset.</summary>
    [Required]
    public required DateTimeOffset IncidentDate { get; init; }

    /// <summary>Description of the incident.</summary>
    [Required, MaxLength(4_000)]
    public required string Description { get; init; }

    /// <summary>Initial estimated liability in the market's local currency.</summary>
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public required decimal EstimatedLiability { get; init; }

    /// <summary>Optional claimant-provided reference.</summary>
    [MaxLength(64)]
    public string? ReferenceNumber { get; init; }
}

/// <summary>Payload for requesting additional claim information.</summary>
public sealed record RequestInformationRequest
{
    /// <summary>Question that the claimant must answer.</summary>
    [Required, MaxLength(2_000)]
    public required string Question { get; init; }
}

/// <summary>Payload for a claimant's response to an information request.</summary>
public sealed record ProvideInformationRequest
{
    /// <summary>Identifier of the outstanding information request.</summary>
    [Required]
    public required Guid InformationRequestId { get; init; }

    /// <summary>Claimant's response.</summary>
    [Required, MaxLength(4_000)]
    public required string Response { get; init; }
}

/// <summary>Payload for recording a claim assessment.</summary>
public sealed record AssessClaimRequest
{
    /// <summary>Assessment rationale.</summary>
    [Required, MaxLength(4_000)]
    public required string Notes { get; init; }

    /// <summary>Recommended amount in the market's local currency.</summary>
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public required decimal RecommendedAmount { get; init; }
}

/// <summary>Payload for settling or rejecting a claim.</summary>
public sealed record DecideClaimRequest
{
    /// <summary>Final decision outcome.</summary>
    [EnumDataType(typeof(DecisionOutcome))]
    public required DecisionOutcome Outcome { get; init; }

    /// <summary>Settlement amount; must be zero for a rejection.</summary>
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public required decimal Amount { get; init; }

    /// <summary>Reason for the decision.</summary>
    [Required, MaxLength(2_000)]
    public required string Reason { get; init; }
}

/// <summary>Payload for requesting a claim status transition.</summary>
public sealed record ClaimStatusRequest
{
    /// <summary>Requested status. Only UnderReview can be entered through this route.</summary>
    [EnumDataType(typeof(ClaimStatus))]
    public required ClaimStatus Status { get; init; }
}
