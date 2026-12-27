using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC.Configurations;

/// <summary>Maps the columns of everything the owner of a collection manages (each kind gets its own table).</summary>
internal static class CollectionChoiceConfiguration
{
    /// <param name="ofCollection">The ones of this kind in a collection.</param>
    public static void ConfigureCollectionChoice<TChoice>(this EntityTypeBuilder<TChoice> builder,
        Expression<Func<MakeupCollection, IEnumerable<TChoice>?>> ofCollection) where TChoice : CollectionChoice
    {
        builder.HasKey(c => c.Id);
        builder.HasIndex(c => c.Key).IsUnique();

        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(c => new { c.MakeupCollectionId, c.Name }).IsUnique();

        builder.HasOne(c => c.MakeupCollection)
            .WithMany(ofCollection)
            .HasForeignKey(c => c.MakeupCollectionId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
