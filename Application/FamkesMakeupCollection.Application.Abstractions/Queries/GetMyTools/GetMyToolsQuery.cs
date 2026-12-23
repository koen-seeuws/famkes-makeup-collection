namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyTools;

/// <summary>The tools in the signed-in user's collection and wishlist, or in one that is shared with them.</summary>
public record GetMyToolsQuery : IQuery<IReadOnlyList<GetMyToolsQueryReply>>
{
    /// <summary>The collection to read: one that is shared with the user. Empty for their own.</summary>
    public string? CollectionKey { get; init; }
}
