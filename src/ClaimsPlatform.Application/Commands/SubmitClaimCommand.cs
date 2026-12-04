using ClaimsPlatform.Domain.Enums;

namespace ClaimsPlatform.Application.Commands;

public sealed record SubmitClaimCommand(
    string MarketCode,
    ClaimType Type,
    Guid ClaimantId,
    DateTime IncidentDate,
    string Description,
    decimal EstimatedLiability,
    string? ReferenceNumber = null);
