using ClaimsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClaimsPlatform.Infrastructure.Persistence;

public sealed class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<Claimant> Claimants => Set<Claimant>();
    public DbSet<InformationRequest> InformationRequests => Set<InformationRequest>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<Decision> Decisions => Set<Decision>();
    public DbSet<MarketRecord> Markets => Set<MarketRecord>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClaimsDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}