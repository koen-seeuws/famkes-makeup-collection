namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyFinishes;

/// <summary>A finish products can have.</summary>
public record GetMyFinishesQueryReply
{
    public required Guid Key { get; init; }

    /// <summary>What it is called, e.g. "Matte".</summary>
    public required string Name { get; init; }

    /// <summary>How many products have it, on the wishlist too.</summary>
    public required int ProductCount { get; init; }
}
