using ClaimsPlatform.Application.Commands;
using ClaimsPlatform.Domain.ValueObjects;
using FluentValidation;

namespace ClaimsPlatform.Application.Validators;

public sealed class SubmitClaimCommandValidator : AbstractValidator<SubmitClaimCommand>
{
    public SubmitClaimCommandValidator()
    {
        RuleFor(command => command.MarketCode)
            .NotEmpty()
            .Must(Market.IsValidCode)
            .WithMessage("A supported market code is required.");

        RuleFor(command => command.Type)
            .IsInEnum();

        RuleFor(command => command.ClaimantId)
            .NotEmpty();

        RuleFor(command => command.IncidentDate)
            .NotEqual(default(DateTime))
            .LessThanOrEqualTo(DateTime.UtcNow.Date.AddDays(1));

        RuleFor(command => command.Description)
            .NotEmpty()
            .MaximumLength(4_000);

        RuleFor(command => command.EstimatedLiability)
            .GreaterThanOrEqualTo(0);
        RuleFor(command => command.EstimatedLiability)
            .LessThanOrEqualTo(9_999_999_999_999_999.99m)
            .Must(amount => decimal.Round(amount, 2) == amount)
            .WithMessage("Estimated liability must fit the currency's two-decimal database precision.");

        RuleFor(command => command.ReferenceNumber)
            .MaximumLength(64)
            .Must(referenceNumber =>
                referenceNumber is null || !string.IsNullOrWhiteSpace(referenceNumber))
            .WithMessage("A supplied reference number cannot be blank.");
    }
}
