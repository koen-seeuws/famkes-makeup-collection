namespace FamkesMakeupCollection.Core.Domain;

/// <summary>Something the owner of a collection manages to describe products with, such as a label.</summary>
public abstract record CollectionChoice
{
    /// <summary>What products refer to it by, so it can be renamed.</summary>
    public required Guid Key { get; init; }

    /// <summary>Unique among the ones of its kind in the collection, whatever the case.</summary>
    public required string Name { get; init; }
}
