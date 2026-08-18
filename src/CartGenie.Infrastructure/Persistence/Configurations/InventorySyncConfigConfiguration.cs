using CartGenie.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CartGenie.Infrastructure.Persistence.Configurations;

public class InventorySyncConfigConfiguration : IEntityTypeConfiguration<InventorySyncConfig>
{
    public void Configure(EntityTypeBuilder<InventorySyncConfig> builder)
    {
        builder.ToTable("InventorySyncConfigs");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.ConnectionString).IsRequired().HasMaxLength(2000);
        builder.Property(c => c.TableName).IsRequired().HasMaxLength(200);

        builder.Property(c => c.ColExternalId).HasMaxLength(100);
        builder.Property(c => c.ColName).HasMaxLength(100);
        builder.Property(c => c.ColDescription).HasMaxLength(100);
        builder.Property(c => c.ColCategory).HasMaxLength(100);
        builder.Property(c => c.ColBrand).HasMaxLength(100);
        builder.Property(c => c.ColPrice).HasMaxLength(100);
        builder.Property(c => c.ColStockQuantity).HasMaxLength(100);
        builder.Property(c => c.ColImageUrl).HasMaxLength(100);
        builder.Property(c => c.ColFeatures).HasMaxLength(100);
        builder.Property(c => c.ColRating).HasMaxLength(100);
        builder.Property(c => c.ColReviewCount).HasMaxLength(100);

        builder.Property(c => c.LastSyncStatus).HasMaxLength(500);
    }
}
