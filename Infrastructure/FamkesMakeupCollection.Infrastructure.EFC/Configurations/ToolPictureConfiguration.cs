using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

public class ToolPictureConfiguration : IEntityTypeConfiguration<ToolPicture>
{
    public void Configure(EntityTypeBuilder<ToolPicture> builder)
    {
        builder.ToTable("ToolPictures");

        builder.ConfigurePictureRow();

        builder.HasOne(p => p.Tool)
            .WithMany(i => i.Pictures)
            .HasForeignKey(p => p.ToolId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
