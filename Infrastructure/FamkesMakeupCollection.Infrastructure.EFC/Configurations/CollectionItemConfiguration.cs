using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

/// <summary>Maps the columns shared by products and tools (each still gets its own table).</summary>
internal static class CollectionItemConfiguration
{
    public static void ConfigureCollectionItem<TItem>(this EntityTypeBuilder<TItem> builder) where TItem : CollectionItem
    {
        builder.HasKey(i => i.Id);
        builder.HasIndex(i => i.Key).IsUnique();

        // Enums are stored by name so the database stays readable.
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.PurchaseOrigin).HasConversion<string>().HasMaxLength(20);

        builder.Property(i => i.RetailPrice).HasPrecision(10, 2);
        builder.Property(i => i.PurchasePrice).HasPrecision(10, 2);
        builder.Property(i => i.Notes).HasMaxLength(2000);
        builder.Property(i => i.ThumbnailUrl).HasMaxLength(500);

        // Stored in UTC; SQLite forgets the kind, so restore it when reading.
        builder.Property(i => i.AddedAt).HasConversion(new ValueConverter<DateTime, DateTime>(
            v => v.ToUniversalTime(), v => DateTime.SpecifyKind(v, DateTimeKind.Utc)));

        builder.HasOne(i => i.MakeupCollection)
            .WithMany()
            .HasForeignKey(i => i.MakeupCollectionId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
