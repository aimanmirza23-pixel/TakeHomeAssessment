using ClaimsPlatform.Domain.Common;

namespace ClaimsPlatform.Domain.Entities;

public class Assessment : Entity
{
    public Guid ClaimId { get; private set; }
    public string Notes { get; private set; } = string.Empty;
    public decimal RecommendedAmount { get; private set; }
    public string AssessedByOfficerId { get; private set; } = string.Empty;
    public DateTime AssessedAt { get; private set; }

    private Assessment() { } // EF

    public Assessment(Guid claimId, string notes, decimal recommendedAmount, string assessedByOfficerId)
    {
        if (string.IsNullOrWhiteSpace(notes))
            throw new ArgumentException("Assessment notes are required", nameof(notes));
        if (recommendedAmount < 0)
            throw new ArgumentException("Recommended amount cannot be negative", nameof(recommendedAmount));
        if (string.IsNullOrWhiteSpace(assessedByOfficerId))
            throw new ArgumentException("Officer id is required", nameof(assessedByOfficerId));

        ClaimId = claimId;
        Notes = notes.Trim();
        RecommendedAmount = recommendedAmount;
        AssessedByOfficerId = assessedByOfficerId;
        AssessedAt = DateTime.UtcNow;
    }
}
