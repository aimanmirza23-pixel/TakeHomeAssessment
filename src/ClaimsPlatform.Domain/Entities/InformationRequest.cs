using ClaimsPlatform.Domain.Common;
using ClaimsPlatform.Domain.Exceptions;

namespace ClaimsPlatform.Domain.Entities;

public class InformationRequest : Entity
{
    public Guid ClaimId { get; private set; }
    public string Question { get; private set; } = string.Empty;
    public string? Response { get; private set; }
    public DateTime RequestedAt { get; private set; }
    public DateTime? RespondedAt { get; private set; }
    public string RequestedByOfficerId { get; private set; } = string.Empty;
    public bool IsAnswered => RespondedAt.HasValue;

    private InformationRequest() { } // EF

    public InformationRequest(Guid claimId, string question, string requestedByOfficerId)
    {
        if (string.IsNullOrWhiteSpace(question))
            throw new DomainException("INVALID_INFORMATION_QUESTION", "Question is required.");
        if (string.IsNullOrWhiteSpace(requestedByOfficerId))
            throw new DomainException("INVALID_OFFICER", "Officer id is required.");

        ClaimId = claimId;
        Question = question.Trim();
        RequestedByOfficerId = requestedByOfficerId;
        RequestedAt = DateTime.UtcNow;
    }

    public void ProvideResponse(string response)
    {
        if (IsAnswered)
            throw new DomainException("INFORMATION_ALREADY_ANSWERED", "This information request has already been answered.");

        if (string.IsNullOrWhiteSpace(response))
            throw new DomainException("INVALID_INFORMATION_RESPONSE", "Response is required.");

        Response = response.Trim();
        RespondedAt = DateTime.UtcNow;
    }
}
