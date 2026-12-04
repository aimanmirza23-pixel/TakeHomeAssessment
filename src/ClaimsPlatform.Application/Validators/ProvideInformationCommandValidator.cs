using ClaimsPlatform.Application.Commands;
using FluentValidation;

namespace ClaimsPlatform.Application.Validators;

public sealed class ProvideInformationCommandValidator : AbstractValidator<ProvideInformationCommand>
{
    public ProvideInformationCommandValidator()
    {
        RuleFor(command => command.ClaimId).NotEmpty();
        RuleFor(command => command.InformationRequestId).NotEmpty();
        RuleFor(command => command.Response).NotEmpty().MaximumLength(4_000);
    }
}
