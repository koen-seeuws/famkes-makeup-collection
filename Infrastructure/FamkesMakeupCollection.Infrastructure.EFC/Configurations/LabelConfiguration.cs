using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

public class LabelConfiguration : IEntityTypeConfiguration<Label>
{
    public void Configure(EntityTypeBuilder<Label> builder)
    {
        builder.ToTable("Labels");

        builder.ConfigureCollectionChoice(c => c.Labels);

        // A label goes off its products when it is deleted, and the other way around.
        builder.HasMany(l => l.Products)
            .WithMany(p => p.Labels)
            .UsingEntity("ProductLabels",
                row => row.HasOne(typeof(Product)).WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Cascade),
                row => row.HasOne(typeof(Label)).WithMany().HasForeignKey("LabelId").OnDelete(DeleteBehavior.Cascade),
                row => row.HasKey("ProductId", "LabelId"));
    }
}
