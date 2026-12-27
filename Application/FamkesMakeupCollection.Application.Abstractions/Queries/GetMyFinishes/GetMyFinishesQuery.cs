namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyFinishes;

/// <summary>The finishes in the signed-in user's collection, or in one that is shared with them, by name.</summary>
public record GetMyFinishesQuery : IQuery<IReadOnlyList<GetMyFinishesQueryReply>>
{
    /// <summary>The collection to read: one that is shared with the user. Empty for their own.</summary>
    public string? CollectionKey { get; init; }
}
