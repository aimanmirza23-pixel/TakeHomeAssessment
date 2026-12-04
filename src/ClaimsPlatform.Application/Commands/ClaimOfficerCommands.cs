namespace ClaimsPlatform.Application.Commands;

public sealed record AssignClaimCommand(
    Guid ClaimId,
    string MarketCode,
    string OfficerId);

public sealed record RequestInformationCommand(
    Guid ClaimId,
    string MarketCode,
    string OfficerId,
    string Question);

public sealed record AssessClaimCommand(
    Guid ClaimId,
    string MarketCode,
    string OfficerId,
    string Notes,
    decimal RecommendedAmount);

public sealed record SettleClaimCommand(
    Guid ClaimId,
    string MarketCode,
    string OfficerId,
    decimal Amount,
    string Reason);

public sealed record RejectClaimCommand(
    Guid ClaimId,
    string MarketCode,
    string OfficerId,
    string Reason);
