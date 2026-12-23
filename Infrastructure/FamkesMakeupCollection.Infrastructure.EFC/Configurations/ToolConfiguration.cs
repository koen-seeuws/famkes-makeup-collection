using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

public class ToolConfiguration : IEntityTypeConfiguration<Tool>
{
    public void Configure(EntityTypeBuilder<Tool> builder)
    {
        builder.ToTable("Tools");

        builder.ConfigureCollectionItem();

        builder.Property(t => t.Name).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Brand).HasMaxLength(100);
        builder.Property(t => t.Model).HasMaxLength(100);
        builder.Property(t => t.Colour).HasMaxLength(100);
        builder.Property(t => t.Condition).HasConversion<string>().HasMaxLength(20);
    }
}
