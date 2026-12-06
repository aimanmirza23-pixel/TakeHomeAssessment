using ClaimsPlatform.Api.Domain;
using ClaimsPlatform.Api.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClaimsPlatform.Api.Data;

public sealed class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Claimant> Claimants => Set<Claimant>();

    public DbSet<Officer> Officers => Set<Officer>();

    public DbSet<Claim> Claims => Set<Claim>();

    public DbSet<ClaimEvidence> ClaimEvidence => Set<ClaimEvidence>();

    public DbSet<ClaimEvidenceFile> ClaimEvidenceFiles => Set<ClaimEvidenceFile>();

    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite cannot order or compare DateTimeOffset natively. Storing it as an integer
        // keeps chronological ordering and range queries working.
        configurationBuilder.Properties<DateTimeOffset>()
            .HaveConversion<DateTimeOffsetToBinaryConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Claimant>(entity =>
        {
            entity.ToTable("Claimants");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(120);
            entity.Property(x => x.Email).IsRequired().HasMaxLength(200);
            entity.Property(x => x.MarketCode).IsRequired().HasMaxLength(2);
        });

        modelBuilder.Entity<Officer>(entity =>
        {
            entity.ToTable("Officers");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).IsRequired().HasMaxLength(120);
            entity.Property(x => x.MarketCode).IsRequired().HasMaxLength(2);
            entity.Property(x => x.Team).IsRequired().HasMaxLength(80);
            entity.Property(x => x.Role).IsRequired().HasMaxLength(40);
        });

        modelBuilder.Entity<Claim>(entity =>
        {
            entity.ToTable("Claims");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.ReferenceNumber).IsRequired().HasMaxLength(40);
            entity.HasIndex(x => x.ReferenceNumber).IsUnique();
            entity.Property(x => x.MarketCode).IsRequired().HasMaxLength(2);
            entity.Property(x => x.Currency).IsRequired().HasMaxLength(3);
            entity.Property(x => x.Description).IsRequired().HasMaxLength(2000);
            entity.Property(x => x.AssessmentNotes).HasMaxLength(2000);
            entity.Property(x => x.DecisionReason).HasMaxLength(2000);
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Version).IsConcurrencyToken();

            entity.HasOne(x => x.Claimant)
                .WithMany()
                .HasForeignKey(x => x.ClaimantId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.AssignedOfficer)
                .WithMany()
                .HasForeignKey(x => x.AssignedOfficerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(x => x.InformationRequests)
                .WithOne()
                .HasForeignKey(x => x.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Timeline)
                .WithOne()
                .HasForeignKey(x => x.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InformationRequest>(entity =>
        {
            entity.ToTable("InformationRequests");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Question).IsRequired().HasMaxLength(1000);
            entity.Property(x => x.Response).HasMaxLength(2000);
            entity.Property(x => x.RequestedBy).IsRequired().HasMaxLength(120);
            entity.Ignore(x => x.IsOpen);
        });

        modelBuilder.Entity<ClaimTimelineEntry>(entity =>
        {
            entity.ToTable("ClaimTimeline");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Event).IsRequired().HasMaxLength(120);
            entity.Property(x => x.Detail).HasMaxLength(2000);
            entity.Property(x => x.Actor).IsRequired().HasMaxLength(120);
        });

        modelBuilder.Entity<ClaimEvidence>(entity =>
        {
            entity.ToTable("ClaimEvidence");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.FileName).IsRequired().HasMaxLength(255);
            entity.Property(x => x.Length).IsRequired();
            entity.Property(x => x.UploadedBy).IsRequired().HasMaxLength(120);
            entity.HasIndex(x => x.ClaimId);
            entity.HasOne<Claim>()
                .WithMany(x => x.Evidence)
                .HasForeignKey(x => x.ClaimId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ClaimEvidenceFile>(entity =>
        {
            entity.ToTable("ClaimEvidenceFiles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Content).IsRequired();
            entity.HasOne<ClaimEvidence>()
                .WithOne()
                .HasForeignKey<ClaimEvidenceFile>(x => x.Id)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("Outbox");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Type).IsRequired().HasMaxLength(100);
            entity.Property(x => x.Payload).IsRequired();
            entity.Property(x => x.LastError).HasMaxLength(500);
            entity.HasIndex(x => new { x.Published, x.OccurredAt });
        });
    }
}
