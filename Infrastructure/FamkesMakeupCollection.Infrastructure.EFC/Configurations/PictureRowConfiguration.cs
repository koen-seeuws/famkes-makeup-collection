using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

/// <summary>Maps the columns shared by the pictures of products and tools (each still gets its own table).</summary>
internal static class PictureRowConfiguration
{
    public static void ConfigurePictureRow<TPicture>(this EntityTypeBuilder<TPicture> builder) where TPicture : PictureRow
    {
        builder.HasKey(p => p.Id);
        builder.HasIndex(p => p.Key).IsUnique();

        builder.Property(p => p.ContentType).HasMaxLength(50).IsRequired();
    }
}
