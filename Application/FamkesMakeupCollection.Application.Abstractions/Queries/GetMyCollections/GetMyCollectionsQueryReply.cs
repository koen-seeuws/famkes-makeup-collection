using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollections;

public record GetMyCollectionsQueryReply
{
    /// <summary>The account id of its owner.</summary>
    public required string Key { get; init; }

    public required string OwnerName { get; init; }

    /// <summary>What the user may do with it.</summary>
    public required CollectionRole Role { get; init; }
}
