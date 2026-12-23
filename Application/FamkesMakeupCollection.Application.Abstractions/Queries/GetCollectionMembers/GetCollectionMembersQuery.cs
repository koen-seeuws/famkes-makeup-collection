namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetCollectionMembers;

/// <summary>Who the signed-in user shares their collection with, in the order they were added.</summary>
public record GetCollectionMembersQuery : IQuery<IReadOnlyList<GetCollectionMembersQueryReply>>;
