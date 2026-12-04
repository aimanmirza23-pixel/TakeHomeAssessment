using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaimsPlatform.Infrastructure.Persistence.Configurations;

public sealed class MarketRecordConfiguration : IEntityTypeConfiguration<MarketRecord>
{
    public void Configure(EntityTypeBuilder<MarketRecord> builder)
    {
        builder.ToTable("Markets");
        builder.HasKey(market => market.Code);
        builder.Property(market => market.Code).HasMaxLength(2).IsRequired();
        builder.Property(market => market.Name).HasMaxLength(80).IsRequired();
        builder.Property(market => market.Currency).HasMaxLength(3).IsRequired();
        builder.Property(market => market.TimeZone).HasMaxLength(80).IsRequired();
        builder.HasData(
            new MarketRecord { Code = "SG", Name = "Singapore", Currency = "SGD", TimeZone = "Asia/Singapore" },
            new MarketRecord { Code = "MY", Name = "Malaysia", Currency = "MYR", TimeZone = "Asia/Kuala_Lumpur" },
            new MarketRecord { Code = "TH", Name = "Thailand", Currency = "THB", TimeZone = "Asia/Bangkok" },
            new MarketRecord { Code = "HK", Name = "Hong Kong", Currency = "HKD", TimeZone = "Asia/Hong_Kong" },
            new MarketRecord { Code = "ID", Name = "Indonesia", Currency = "IDR", TimeZone = "Asia/Jakarta" },
            new MarketRecord { Code = "VN", Name = "Vietnam", Currency = "VND", TimeZone = "Asia/Ho_Chi_Minh" });
    }
}