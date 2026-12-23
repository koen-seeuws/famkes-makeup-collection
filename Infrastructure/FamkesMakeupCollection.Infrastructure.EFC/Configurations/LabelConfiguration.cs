using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

public class LabelConfiguration : IEntityTypeConfiguration<Label>
{
    public void Configure(EntityTypeBuilder<Label> builder)
    {
        builder.ToTable("Labels");

        builder.HasKey(l => l.Id);
        builder.HasIndex(l => l.Key).IsUnique();

        builder.Property(l => l.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(l => new { l.MakeupCollectionId, l.Name }).IsUnique();

        builder.HasOne(l => l.MakeupCollection)
            .WithMany(c => c.Labels)
            .HasForeignKey(l => l.MakeupCollectionId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // A label goes off its products when it is deleted, and the other way around.
        builder.HasMany(l => l.Products)
            .WithMany(p => p.Labels)
            .UsingEntity("ProductLabels",
                row => row.HasOne(typeof(Product)).WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Cascade),
                row => row.HasOne(typeof(Label)).WithMany().HasForeignKey("LabelId").OnDelete(DeleteBehavior.Cascade),
                row => row.HasKey("ProductId", "LabelId"));
    }
}
