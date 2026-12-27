namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyColourFamilies;

/// <summary>A colour family products can belong to.</summary>
public record GetMyColourFamiliesQueryReply
{
    public required Guid Key { get; init; }

    /// <summary>What it is called, e.g. "Red".</summary>
    public required string Name { get; init; }

    /// <summary>How many products have it, on the wishlist too.</summary>
    public required int ProductCount { get; init; }
}
