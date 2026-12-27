namespace FamkesMakeupCollection.Infrastructure.EFC.DataModel;

/// <summary>The columns of everything the owner of a collection manages to describe products with.</summary>
public abstract class CollectionChoice
{
    public int Id { get; set; }

    /// <summary>The domain key (unique).</summary>
    public required Guid Key { get; set; }

    public required string Name { get; set; }

    public int MakeupCollectionId { get; set; }
    public MakeupCollection MakeupCollection { get; set; } = null!;

    /// <summary>The products that have it.</summary>
    public List<Product> Products { get; set; } = [];
}
