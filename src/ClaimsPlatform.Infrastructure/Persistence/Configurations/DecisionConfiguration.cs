using ClaimsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimsPlatform.Infrastructure.Persistence.Configurations;

public sealed class DecisionConfiguration : IEntityTypeConfiguration<Decision>
{
    public void Configure(EntityTypeBuilder<Decision> builder)
    {
        builder.ToTable("Decisions");
        builder.HasKey(decision => decision.Id);
        builder.Property(decision => decision.Id).ValueGeneratedNever();
        builder.Property(decision => decision.Outcome).HasConversion<string>().HasMaxLength(32);
        builder.Property(decision => decision.Amount).HasPrecision(18, 2);
        builder.Property(decision => decision.Reason).HasMaxLength(2_000).IsRequired();
        builder.Property(decision => decision.DecidedByOfficerId).HasMaxLength(100).IsRequired();
        builder.Property(decision => decision.DecidedAt).HasColumnType("timestamp with time zone");
        builder.HasIndex(decision => decision.ClaimId).IsUnique();
    }
}