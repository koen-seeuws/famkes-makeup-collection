using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

public class MakeupCollectionConfiguration : IEntityTypeConfiguration<MakeupCollection>
{
    public void Configure(EntityTypeBuilder<MakeupCollection> builder)
    {
        builder.ToTable("MakeupCollections");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Owner).HasMaxLength(256).IsRequired();
        builder.HasIndex(c => c.Owner).IsUnique();
    }
}
