using ClaimsPlatform.Application.Queries;
using ClaimsPlatform.Domain.ValueObjects;
using FluentValidation;

namespace ClaimsPlatform.Application.Validators;

public sealed class GetClaimQueryValidator : AbstractValidator<GetClaimQuery>
{
    public GetClaimQueryValidator()
    {
        RuleFor(query => query.ClaimId).NotEmpty();
        RuleFor(query => query.MarketCode).NotEmpty().Must(Market.IsValidCode);
    }
}

public sealed class ClaimWorkloadQueryValidator : AbstractValidator<ClaimWorkloadQuery>
{
    public ClaimWorkloadQueryValidator()
    {
        RuleFor(query => query.MarketCode).NotEmpty().Must(Market.IsValidCode);
        RuleFor(query => query.Page).InclusiveBetween(1, 1_000_000);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        RuleFor(query => query.AssignedOfficerId).MaximumLength(100);
        RuleFor(query => query.Status)
            .Must(status => !status.HasValue || Enum.IsDefined(status.Value));
    }
}

public sealed class ClaimantClaimsQueryValidator : AbstractValidator<ClaimantClaimsQuery>
{
    public ClaimantClaimsQueryValidator()
    {
        RuleFor(query => query.ClaimantId).NotEmpty();
        RuleFor(query => query.MarketCode).NotEmpty().Must(Market.IsValidCode);
        RuleFor(query => query.Page).InclusiveBetween(1, 1_000_000);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class LiabilityExposureQueryValidator : AbstractValidator<LiabilityExposureQuery>
{
    public LiabilityExposureQueryValidator()
    {
        RuleFor(query => query.MarketCodes)
            .NotEmpty()
            .Must(codes => codes is not null && codes.All(Market.IsValidCode))
            .WithMessage("All requested market codes must be supported.");
    }
}

public sealed class WorkloadSummaryQueryValidator : AbstractValidator<WorkloadSummaryQuery>
{
    public WorkloadSummaryQueryValidator()
    {
        RuleFor(query => query.MarketCodes)
            .NotEmpty()
            .Must(codes => codes is not null && codes.All(Market.IsValidCode))
            .WithMessage("All requested market codes must be supported.");
    }
}
