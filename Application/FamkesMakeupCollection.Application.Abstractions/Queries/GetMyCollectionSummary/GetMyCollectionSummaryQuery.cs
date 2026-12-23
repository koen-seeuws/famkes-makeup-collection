namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollectionSummary;

/// <summary>Key figures about the signed-in user's collection, or one that is shared with them, for the dashboard.</summary>
public record GetMyCollectionSummaryQuery : IQuery<GetMyCollectionSummaryQueryReply>
{
    /// <summary>The collection to read: one that is shared with the user. Empty for their own.</summary>
    public string? CollectionKey { get; init; }
}
