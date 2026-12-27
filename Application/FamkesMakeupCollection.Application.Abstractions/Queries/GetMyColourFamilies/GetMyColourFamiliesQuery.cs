namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyColourFamilies;

/// <summary>The colour families in the signed-in user's collection, or in one that is shared with them, by name.</summary>
public record GetMyColourFamiliesQuery : IQuery<IReadOnlyList<GetMyColourFamiliesQueryReply>>
{
    /// <summary>The collection to read: one that is shared with the user. Empty for their own.</summary>
    public string? CollectionKey { get; init; }
}
