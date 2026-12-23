using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.ConfigureCollectionItem();

        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Brand).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Type).HasMaxLength(100);
        builder.Property(p => p.Line).HasMaxLength(100);
        builder.Property(p => p.Shade).HasMaxLength(100);
        builder.Property(p => p.Finish).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Edition).HasMaxLength(100);
        builder.Property(p => p.Size).HasMaxLength(100);
        builder.Property(p => p.Barcode).HasMaxLength(14);
        builder.Property(p => p.UsageStatus).HasConversion<string>().HasMaxLength(20);
    }
}
