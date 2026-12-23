using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

public class CollectionMemberConfiguration : IEntityTypeConfiguration<CollectionMember>
{
    public void Configure(EntityTypeBuilder<CollectionMember> builder)
    {
        builder.ToTable("CollectionMembers");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.UserId).HasMaxLength(256).IsRequired();
        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(m => new { m.MakeupCollectionId, m.UserId }).IsUnique();
        // To find what is shared with somebody.
        builder.HasIndex(m => m.UserId);

        builder.HasOne(m => m.MakeupCollection)
            .WithMany(c => c.Members)
            .HasForeignKey(m => m.MakeupCollectionId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
