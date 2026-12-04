using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimsPlatform.Application.Commands;
using ClaimsPlatform.Application.Common;
using ClaimsPlatform.Application.DTOs;
using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Application.Models;
using ClaimsPlatform.Application.Queries;
using ClaimsPlatform.Domain.Entities;
using ClaimsPlatform.Domain.Exceptions;
using FluentValidation;

namespace ClaimsPlatform.Application.Services;

public sealed class ClaimsApplicationService(
    IClaimRepository claimRepository,
    IUnitOfWork unitOfWork,
    IIdempotencyStore idempotencyStore,
    IEnumerable<IValidator> validators) : IClaimsApplicationService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<ClaimDetailsDto> SubmitClaimAsync(
        SubmitClaimCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(command, cancellationToken);
        return await ExecuteIdempotentlyAsync(
            idempotencyKey,
            command,
            201,
            async () =>
            {
                var claim = Claim.Submit(
                    command.MarketCode,
                    command.Type,
                    command.ClaimantId,
                    command.IncidentDate,
                    command.Description,
                    command.EstimatedLiability,
                    command.ReferenceNumber);
                await claimRepository.AddAsync(claim, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return await LoadDetailsAsync(
                    new GetClaimQuery(claim.Id, claim.MarketCode),
                    cancellationToken);
            },
            cancellationToken);
    }

    public async Task<ClaimDetailsDto?> GetClaimAsync(
        GetClaimQuery query,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(query, cancellationToken);
        return await claimRepository.GetDetailsAsync(query, cancellationToken);
    }

    public Task<IReadOnlyList<DemoClaimantProfileDto>> GetSeededClaimantsAsync(
        CancellationToken cancellationToken) =>
        claimRepository.GetSeededClaimantsAsync(cancellationToken);

    public async Task<PagedResult<ClaimSummaryDto>> GetClaimantClaimsAsync(
        ClaimantClaimsQuery query,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(query, cancellationToken);
        return await claimRepository.GetClaimantClaimsAsync(query, cancellationToken);
    }

    public Task<ClaimDetailsDto> AssignClaimAsync(
        AssignClaimCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        MutateAsync(
            command.ClaimId,
            command.MarketCode,
            command,
            idempotencyKey,
            claim => claim.Assign(command.OfficerId, command.MarketCode),
            cancellationToken);

    public Task<ClaimDetailsDto> RequestInformationAsync(
        RequestInformationCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        MutateAsync(
            command.ClaimId,
            command.MarketCode,
            command,
            idempotencyKey,
            claim => claim.RequestInformation(command.Question, command.OfficerId, command.MarketCode),
            cancellationToken);

    public Task<ClaimDetailsDto> ProvideInformationAsync(
        ProvideInformationCommand command,
        string marketCode,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        MutateAsync(
            command.ClaimId,
            marketCode,
            command,
            idempotencyKey,
            claim => claim.ProvideInformation(command.InformationRequestId, command.Response),
            cancellationToken);

    public Task<ClaimDetailsDto> AssessClaimAsync(
        AssessClaimCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        MutateAsync(
            command.ClaimId,
            command.MarketCode,
            command,
            idempotencyKey,
            claim => claim.Assess(
                command.Notes,
                command.RecommendedAmount,
                command.OfficerId,
                command.MarketCode),
            cancellationToken);

    public Task<ClaimDetailsDto> SettleClaimAsync(
        SettleClaimCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        MutateAsync(
            command.ClaimId,
            command.MarketCode,
            command,
            idempotencyKey,
            claim => claim.Settle(
                command.Amount,
                command.Reason,
                command.OfficerId,
                command.MarketCode),
            cancellationToken);

    public Task<ClaimDetailsDto> RejectClaimAsync(
        RejectClaimCommand command,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        MutateAsync(
            command.ClaimId,
            command.MarketCode,
            command,
            idempotencyKey,
            claim => claim.Reject(command.Reason, command.OfficerId, command.MarketCode),
            cancellationToken);

    public async Task<PagedResult<ClaimSummaryDto>> GetWorkloadAsync(
        ClaimWorkloadQuery query,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(query, cancellationToken);
        return await claimRepository.GetWorkloadAsync(query, cancellationToken);
    }

    public async Task<IReadOnlyList<LiabilityExposureDto>> GetLiabilityExposureAsync(
        LiabilityExposureQuery query,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(query, cancellationToken);
        return await claimRepository.GetLiabilityExposureAsync(query, cancellationToken);
    }

    public async Task<IReadOnlyList<WorkloadSummaryDto>> GetWorkloadSummaryAsync(
        WorkloadSummaryQuery query,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(query, cancellationToken);
        return await claimRepository.GetWorkloadSummaryAsync(query, cancellationToken);
    }

    private async Task<ClaimDetailsDto> MutateAsync<TCommand>(
        Guid claimId,
        string marketCode,
        TCommand command,
        string idempotencyKey,
        Action<Claim> action,
        CancellationToken cancellationToken)
    {
        await ValidateAsync(command, cancellationToken);
        return await ExecuteIdempotentlyAsync(
            idempotencyKey,
            command,
            200,
            async () =>
            {
                var query = new GetClaimQuery(claimId, marketCode);
                var claim = await claimRepository.GetByIdAsync(query, cancellationToken)
                    ?? throw new KeyNotFoundException("The claim was not found in the requested market.");
                action(claim);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return await LoadDetailsAsync(query, cancellationToken);
            },
            cancellationToken);
    }

    private async Task<ClaimDetailsDto> LoadDetailsAsync(
        GetClaimQuery query,
        CancellationToken cancellationToken) =>
        await claimRepository.GetDetailsAsync(query, cancellationToken)
        ?? throw new InvalidOperationException("The claim could not be loaded after it was saved.");

    private async Task ValidateAsync<T>(
        T request,
        CancellationToken cancellationToken)
    {
        var validator = validators.SingleOrDefault(candidate =>
            candidate.CanValidateInstancesOfType(typeof(T)))
            ?? throw new InvalidOperationException(
                $"No FluentValidation validator is registered for '{typeof(T).Name}'.");
        var result = await validator.ValidateAsync(
            new ValidationContext<T>(request),
            cancellationToken);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);
    }

    private async Task<TResponse> ExecuteIdempotentlyAsync<TResponse, TRequest>(
        string idempotencyKey,
        TRequest request,
        int responseStatusCode,
        Func<Task<TResponse>> operation,
        CancellationToken cancellationToken)
        where TResponse : class
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 200)
            throw new DomainException("INVALID_IDEMPOTENCY_KEY", "A valid Idempotency-Key header is required.");

        var requestHash = Convert.ToHexString(SHA256.HashData(
            JsonSerializer.SerializeToUtf8Bytes(
                request,
                request is null ? typeof(TRequest) : request.GetType(),
                JsonOptions)));
        var existing = await idempotencyStore.GetAsync(idempotencyKey, cancellationToken);
        if (existing is not null)
            return Replay<TResponse>(existing, requestHash);

        var expiresAt = DateTimeOffset.UtcNow.AddHours(24);
        var reservation = new IdempotencyEntry(requestHash, 0, string.Empty, expiresAt);
        if (!await idempotencyStore.TryStoreAsync(idempotencyKey, reservation, cancellationToken))
        {
            existing = await idempotencyStore.GetAsync(idempotencyKey, cancellationToken);
            if (existing is null)
                throw new InvalidOperationException("An idempotency reservation conflicted but could not be read.");
            return Replay<TResponse>(existing, requestHash);
        }

        var completed = false;
        try
        {
            var response = await operation();
            var completedEntry = new IdempotencyEntry(
                requestHash,
                responseStatusCode,
                JsonSerializer.Serialize(response, JsonOptions),
                expiresAt);
            await idempotencyStore.CompleteAsync(idempotencyKey, completedEntry, cancellationToken);
            completed = true;
            return response;
        }
        finally
        {
            if (!completed)
                await idempotencyStore.RemoveAsync(idempotencyKey, requestHash, CancellationToken.None);
        }
    }

    private static TResponse Replay<TResponse>(IdempotencyEntry entry, string requestHash)
        where TResponse : class
    {
        if (!string.Equals(entry.RequestHash, requestHash, StringComparison.Ordinal))
            throw new DomainException(
                "IDEMPOTENCY_KEY_REUSED",
                "This Idempotency-Key has already been used with a different request.");
        if (entry.ResponseStatusCode == 0 || string.IsNullOrEmpty(entry.ResponseBody))
            throw new DomainException(
                "IDEMPOTENCY_REQUEST_IN_PROGRESS",
                "A request with this Idempotency-Key is still in progress.");

        return JsonSerializer.Deserialize<TResponse>(entry.ResponseBody, JsonOptions)
            ?? throw new InvalidOperationException("The stored idempotency response could not be deserialized.");
    }
}
