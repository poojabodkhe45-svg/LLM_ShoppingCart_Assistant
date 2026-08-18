using CartGenie.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CartGenie.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Description).IsRequired().HasMaxLength(2000);
        builder.Property(p => p.Category).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Brand).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Price).HasColumnType("decimal(18,2)");
        builder.Property(p => p.ImageUrl).HasMaxLength(500);
        builder.Property(p => p.Features).HasMaxLength(1000);

        // Embedding stored as a plain text column (comma separated floats).
        // Kept as nvarchar(max) rather than a vector type so this runs on
        // any SQL Server / LocalDB instance without extra extensions.
        builder.Property(p => p.EmbeddingCsv).HasColumnType("nvarchar(max)");

        builder.HasIndex(p => p.Category);
        builder.HasIndex(p => p.Brand);
    }
}
