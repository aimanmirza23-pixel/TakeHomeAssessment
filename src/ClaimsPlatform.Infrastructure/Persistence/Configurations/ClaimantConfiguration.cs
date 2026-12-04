using ClaimsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimsPlatform.Infrastructure.Persistence.Configurations;

public sealed class ClaimantConfiguration : IEntityTypeConfiguration<Claimant>
{
    public void Configure(EntityTypeBuilder<Claimant> builder)
    {
        builder.ToTable("Claimants");
        builder.HasKey(claimant => claimant.Id);
        builder.Property(claimant => claimant.FullName).HasMaxLength(200).IsRequired();
        builder.Property(claimant => claimant.Email).HasMaxLength(320).IsRequired();
        builder.Property(claimant => claimant.Phone).HasMaxLength(40);
        builder.Property(claimant => claimant.PreferredMarketCode).HasMaxLength(2).IsRequired();
        builder.HasOne<MarketRecord>()
            .WithMany()
            .HasForeignKey(claimant => claimant.PreferredMarketCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(claimant => claimant.Email);
    }
}