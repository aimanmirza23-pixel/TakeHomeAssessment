using ClaimsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimsPlatform.Infrastructure.Persistence.Configurations;

public sealed class InformationRequestConfiguration : IEntityTypeConfiguration<InformationRequest>
{
    public void Configure(EntityTypeBuilder<InformationRequest> builder)
    {
        builder.ToTable("InformationRequests");
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id).ValueGeneratedNever();
        builder.Property(request => request.Question).HasMaxLength(2_000).IsRequired();
        builder.Property(request => request.Response).HasMaxLength(4_000);
        builder.Property(request => request.RequestedByOfficerId).HasMaxLength(100).IsRequired();
        builder.Property(request => request.RequestedAt).HasColumnType("timestamp with time zone");
        builder.Property(request => request.RespondedAt).HasColumnType("timestamp with time zone");
        builder.Ignore(request => request.IsAnswered);
        builder.HasIndex(request => new { request.ClaimId, request.RequestedAt });
    }
}