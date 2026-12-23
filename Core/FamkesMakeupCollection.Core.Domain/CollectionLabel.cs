namespace FamkesMakeupCollection.Core.Domain;

/// <summary>Something the owner of a collection marks products with, e.g. "Vegan" or "SPF 30".</summary>
public record CollectionLabel
{
    /// <summary>What products refer to it by, so it can be renamed.</summary>
    public required Guid Key { get; init; }

    /// <summary>Unique in the collection, whatever the case.</summary>
    public required string Name { get; init; }
}
