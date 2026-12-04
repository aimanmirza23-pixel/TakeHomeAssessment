using ClaimsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimsPlatform.Infrastructure.Persistence.Configurations;

public sealed class ClaimConfiguration : IEntityTypeConfiguration<Claim>
{
    public void Configure(EntityTypeBuilder<Claim> builder)
    {
        builder.ToTable("Claims");
        builder.HasKey(claim => claim.Id);
        builder.Ignore(claim => claim.DomainEvents);
        builder.Property(claim => claim.ReferenceNumber).HasMaxLength(64).IsRequired();
        builder.Property(claim => claim.MarketCode).HasMaxLength(2).IsRequired();
        builder.Property(claim => claim.Type).HasConversion<string>().HasMaxLength(32);
        builder.Property(claim => claim.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(claim => claim.IncidentDate).HasColumnType("timestamp with time zone");
        builder.Property(claim => claim.ReportedAt).HasColumnType("timestamp with time zone");
        builder.Property(claim => claim.CreatedAt).HasColumnType("timestamp with time zone");
        builder.Property(claim => claim.UpdatedAt).HasColumnType("timestamp with time zone");
        builder.Property(claim => claim.Description).HasMaxLength(4_000).IsRequired();
        builder.Property(claim => claim.EstimatedLiability).HasPrecision(18, 2);
        builder.Property(claim => claim.ReserveAmount).HasPrecision(18, 2);
        builder.Property(claim => claim.AssignedOfficerId).HasMaxLength(100);
        builder.Property(claim => claim.RowVersion).IsRowVersion();

        builder.HasOne<MarketRecord>()
            .WithMany()
            .HasForeignKey(claim => claim.MarketCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Claimant>()
            .WithMany()
            .HasForeignKey(claim => claim.ClaimantId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(claim => claim.InformationRequests)
            .WithOne()
            .HasForeignKey(request => request.ClaimId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(claim => claim.InformationRequests).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne(claim => claim.Assessment)
            .WithOne()
            .HasForeignKey<Assessment>(assessment => assessment.ClaimId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(claim => claim.Decision)
            .WithOne()
            .HasForeignKey<Decision>(decision => decision.ClaimId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(claim => new { claim.MarketCode, claim.ReferenceNumber }).IsUnique();
        builder.HasIndex(claim => new { claim.MarketCode, claim.Status, claim.ReportedAt });
        builder.HasIndex(claim => new { claim.MarketCode, claim.AssignedOfficerId, claim.Status });
        builder.HasIndex(claim => new { claim.MarketCode, claim.ClaimantId });
    }
}