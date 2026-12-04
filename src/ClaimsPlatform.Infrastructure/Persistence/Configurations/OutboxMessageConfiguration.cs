using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimsPlatform.Infrastructure.Persistence.Configurations;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");
        builder.HasKey(message => message.EventId);
        builder.Property(message => message.EventType).HasMaxLength(200).IsRequired();
        builder.Property(message => message.Payload).HasColumnType("text").IsRequired();
        builder.Property(message => message.TraceId).HasMaxLength(64);
        builder.Property(message => message.OccurredAt).IsRequired();
        builder.Property(message => message.NextAttemptAt).IsRequired();
        builder.Property(message => message.AttemptCount).IsRequired();
        builder.Property(message => message.LastError).HasMaxLength(2_000);
        builder.HasIndex(message => new
        {
            message.PublishedAt,
            message.NextAttemptAt,
            message.LockedUntil,
            message.OccurredAt
        });
    }
}
