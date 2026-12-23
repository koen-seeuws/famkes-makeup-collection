namespace FamkesMakeupCollection.Presentation.Contracts.Collection;

/// <summary>A collection the signed-in user can open: their own, or one that is shared with them.</summary>
public record GetMyCollectionsResponse
{
    /// <summary>Opens the collection when it is sent along as <c>?collection=</c>.</summary>
    public required string Key { get; init; }

    public required string OwnerName { get; init; }

    /// <summary>What the user may do with it.</summary>
    public required CollectionRole Role { get; init; }
}
