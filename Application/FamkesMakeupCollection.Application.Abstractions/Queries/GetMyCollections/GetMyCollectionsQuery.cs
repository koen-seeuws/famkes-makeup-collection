namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollections;

/// <summary>The collections the signed-in user can open: their own first, then the ones shared with them by their owner's name.</summary>
public record GetMyCollectionsQuery : IQuery<IReadOnlyList<GetMyCollectionsQueryReply>>;
