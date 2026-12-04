using ClaimsPlatform.Application.Commands;
using ClaimsPlatform.Application.Queries;
using ClaimsPlatform.Application.Validators;
using ClaimsPlatform.Domain.Enums;
using Xunit;

namespace ClaimsPlatform.Application.Tests;

public sealed class ClaimValidatorTests
{
    private readonly SubmitClaimCommandValidator _submitValidator = new();

    [Fact]
    public void SubmitClaimValidator_AcceptsAValidThailandClaim()
    {
        var command = new SubmitClaimCommand(
            "TH",
            ClaimType.Motor,
            Guid.NewGuid(),
            DateTime.UtcNow.Date.AddDays(-1),
            "Vehicle collision",
            1_000m);

        var result = _submitValidator.Validate(command);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void SubmitClaimValidator_RejectsUnsupportedMarketAndNegativeLiability()
    {
        var command = new SubmitClaimCommand(
            "XX",
            ClaimType.Motor,
            Guid.NewGuid(),
            DateTime.UtcNow.Date.AddDays(-1),
            "Vehicle collision",
            -1m);

        var result = _submitValidator.Validate(command);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(command.MarketCode));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(command.EstimatedLiability));
    }

    [Fact]
    public void SubmitClaimValidator_RejectsFutureIncidentDates()
    {
        var command = new SubmitClaimCommand(
            "TH",
            ClaimType.Motor,
            Guid.NewGuid(),
            DateTime.UtcNow.Date.AddDays(2),
            "Vehicle collision",
            1_000m);

        var result = _submitValidator.Validate(command);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(command.IncidentDate));
    }

    [Fact]
    public void SubmitClaimValidator_RejectsAmountsThatCannotBeStoredAtCurrencyPrecision()
    {
        var command = new SubmitClaimCommand(
            "TH",
            ClaimType.Motor,
            Guid.NewGuid(),
            DateTime.UtcNow.Date.AddDays(-1),
            "Vehicle collision",
            1.001m);

        var result = _submitValidator.Validate(command);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(command.EstimatedLiability));
    }

    [Fact]
    public void WorkloadValidator_EnforcesPageSizeLimit()
    {
        var validator = new ClaimWorkloadQueryValidator();
        var query = new ClaimWorkloadQuery("TH", Page: 1, PageSize: 101);

        var result = validator.Validate(query);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(query.PageSize));
    }

    [Fact]
    public void ClaimantClaimsValidator_RejectsInvalidMarketAndPageSize()
    {
        var validator = new ClaimantClaimsQueryValidator();
        var query = new ClaimantClaimsQuery(Guid.NewGuid(), "XX", PageSize: 101);

        var result = validator.Validate(query);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(query.MarketCode));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(query.PageSize));
    }
}
