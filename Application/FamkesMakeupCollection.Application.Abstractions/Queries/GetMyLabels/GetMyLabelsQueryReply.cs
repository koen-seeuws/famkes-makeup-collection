namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyLabels;

/// <summary>A label products can be marked with.</summary>
public record GetMyLabelsQueryReply
{
    public required Guid Key { get; init; }

    /// <summary>What it is called, e.g. "Vegan".</summary>
    public required string Name { get; init; }

    /// <summary>How many products have it, on the wishlist too.</summary>
    public required int ProductCount { get; init; }
}
