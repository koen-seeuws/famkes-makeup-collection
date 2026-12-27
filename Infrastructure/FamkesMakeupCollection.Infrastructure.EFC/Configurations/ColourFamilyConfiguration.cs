using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

public class ColourFamilyConfiguration : IEntityTypeConfiguration<ColourFamily>
{
    public void Configure(EntityTypeBuilder<ColourFamily> builder)
    {
        builder.ToTable("ColourFamilies");

        builder.ConfigureCollectionChoice(c => c.ColourFamilies);

        // Its products stay when it is deleted.
        builder.HasMany(f => f.Products)
            .WithOne(p => p.ColourFamily)
            .HasForeignKey(p => p.ColourFamilyId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
