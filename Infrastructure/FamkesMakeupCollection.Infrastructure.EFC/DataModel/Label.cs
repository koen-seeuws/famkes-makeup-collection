namespace FamkesMakeupCollection.Infrastructure.EFC.DataModel;

/// <summary>Something the products of one collection can be marked with.</summary>
public class Label
{
    public int Id { get; set; }

    /// <summary>The domain key of the label (unique).</summary>
    public required Guid Key { get; set; }

    public required string Name { get; set; }

    public int MakeupCollectionId { get; set; }
    public MakeupCollection MakeupCollection { get; set; } = null!;

    /// <summary>The products that have it.</summary>
    public List<Product> Products { get; set; } = [];
}
