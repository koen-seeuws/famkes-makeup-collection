using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetCollectionMembers;

public record GetCollectionMembersQueryReply
{
    /// <summary>Their account id.</summary>
    public required string UserId { get; init; }

    /// <summary>Their name and email address. Empty when their account no longer exists.</summary>
    public string? Name { get; init; }
    public string? Email { get; init; }

    public required CollectionRole Role { get; init; }
}
