namespace FamkesMakeupCollection.Presentation.Contracts.Finishes;

/// <summary>A finish products can have.</summary>
public record GetMyFinishesResponse
{
    public required Guid Key { get; init; }

    /// <summary>What it is called, e.g. "Matte".</summary>
    public required string Name { get; init; }

    /// <summary>How many products have it, on the wishlist too.</summary>
    public required int ProductCount { get; init; }
}
