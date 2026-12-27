using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

public class FinishConfiguration : IEntityTypeConfiguration<Finish>
{
    public void Configure(EntityTypeBuilder<Finish> builder)
    {
        builder.ToTable("Finishes");

        builder.ConfigureCollectionChoice(c => c.Finishes);

        // Its products stay when it is deleted.
        builder.HasMany(f => f.Products)
            .WithOne(p => p.Finish)
            .HasForeignKey(p => p.FinishId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
