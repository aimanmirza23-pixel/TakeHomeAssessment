using ClaimsPlatform.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Api.Data;

public sealed class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Claimant> Claimants => Set<Claimant>();

    public DbSet<Officer> Officers => Set<Officer>();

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
    }
}
