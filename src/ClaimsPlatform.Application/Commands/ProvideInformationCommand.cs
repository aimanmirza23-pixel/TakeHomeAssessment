namespace ClaimsPlatform.Application.Commands;

public sealed record ProvideInformationCommand(
    Guid ClaimId,
    Guid InformationRequestId,
    string Response);
