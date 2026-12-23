namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProducts;

/// <summary>The products in the signed-in user's collection and wishlist, or in one that is shared with them.</summary>
public record GetMyProductsQuery : IQuery<IReadOnlyList<GetMyProductsQueryReply>>
{
    /// <summary>The collection to read: one that is shared with the user. Empty for their own.</summary>
    public string? CollectionKey { get; init; }
}
