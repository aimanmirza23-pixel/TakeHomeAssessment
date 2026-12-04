using ClaimsPlatform.Domain.Common;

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
            throw new ArgumentException("Question is required", nameof(question));
        if (string.IsNullOrWhiteSpace(requestedByOfficerId))
            throw new ArgumentException("Officer id is required", nameof(requestedByOfficerId));

        ClaimId = claimId;
        Question = question.Trim();
        RequestedByOfficerId = requestedByOfficerId;
        RequestedAt = DateTime.UtcNow;
    }

    public void ProvideResponse(string response)
    {
        if (IsAnswered)
            throw new InvalidOperationException("This information request has already been answered.");

        if (string.IsNullOrWhiteSpace(response))
            throw new ArgumentException("Response is required", nameof(response));

        Response = response.Trim();
        RespondedAt = DateTime.UtcNow;
    }
}
