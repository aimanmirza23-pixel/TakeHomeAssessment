using ClaimsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimsPlatform.Infrastructure.Persistence.Configurations;

public sealed class AssessmentConfiguration : IEntityTypeConfiguration<Assessment>
{
    public void Configure(EntityTypeBuilder<Assessment> builder)
    {
        builder.ToTable("Assessments");
        builder.HasKey(assessment => assessment.Id);
        builder.Property(assessment => assessment.Id).ValueGeneratedNever();
        builder.Property(assessment => assessment.Notes).HasMaxLength(4_000).IsRequired();
        builder.Property(assessment => assessment.RecommendedAmount).HasPrecision(18, 2);
        builder.Property(assessment => assessment.AssessedByOfficerId).HasMaxLength(100).IsRequired();
        builder.Property(assessment => assessment.AssessedAt).HasColumnType("timestamp with time zone");
        builder.HasIndex(assessment => assessment.ClaimId).IsUnique();
    }
}