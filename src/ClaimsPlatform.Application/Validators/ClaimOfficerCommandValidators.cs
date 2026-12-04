using ClaimsPlatform.Application.Commands;
using ClaimsPlatform.Domain.ValueObjects;
using FluentValidation;

namespace ClaimsPlatform.Application.Validators;

public sealed class AssignClaimCommandValidator : AbstractValidator<AssignClaimCommand>
{
    public AssignClaimCommandValidator()
    {
        RuleFor(command => command.ClaimId).NotEmpty();
        RuleFor(command => command.MarketCode).NotEmpty().Must(Market.IsValidCode);
        RuleFor(command => command.OfficerId).NotEmpty().MaximumLength(100);
    }
}

public sealed class RequestInformationCommandValidator : AbstractValidator<RequestInformationCommand>
{
    public RequestInformationCommandValidator()
    {
        RuleFor(command => command.ClaimId).NotEmpty();
        RuleFor(command => command.MarketCode).NotEmpty().Must(Market.IsValidCode);
        RuleFor(command => command.OfficerId).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Question).NotEmpty().MaximumLength(2_000);
    }
}

public sealed class AssessClaimCommandValidator : AbstractValidator<AssessClaimCommand>
{
    public AssessClaimCommandValidator()
    {
        RuleFor(command => command.ClaimId).NotEmpty();
        RuleFor(command => command.MarketCode).NotEmpty().Must(Market.IsValidCode);
        RuleFor(command => command.OfficerId).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Notes).NotEmpty().MaximumLength(4_000);
        RuleFor(command => command.RecommendedAmount)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(9_999_999_999_999_999.99m)
            .Must(amount => decimal.Round(amount, 2) == amount)
            .WithMessage("Recommended amount must fit the currency's two-decimal database precision.");
    }
}

public sealed class SettleClaimCommandValidator : AbstractValidator<SettleClaimCommand>
{
    public SettleClaimCommandValidator()
    {
        RuleFor(command => command.ClaimId).NotEmpty();
        RuleFor(command => command.MarketCode).NotEmpty().Must(Market.IsValidCode);
        RuleFor(command => command.OfficerId).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Amount)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(9_999_999_999_999_999.99m)
            .Must(amount => decimal.Round(amount, 2) == amount)
            .WithMessage("Settlement amount must fit the currency's two-decimal database precision.");
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(2_000);
    }
}

public sealed class RejectClaimCommandValidator : AbstractValidator<RejectClaimCommand>
{
    public RejectClaimCommandValidator()
    {
        RuleFor(command => command.ClaimId).NotEmpty();
        RuleFor(command => command.MarketCode).NotEmpty().Must(Market.IsValidCode);
        RuleFor(command => command.OfficerId).NotEmpty().MaximumLength(100);
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(2_000);
    }
}
