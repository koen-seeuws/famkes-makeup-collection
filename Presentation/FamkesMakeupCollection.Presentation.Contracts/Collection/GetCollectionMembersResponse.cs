namespace FamkesMakeupCollection.Presentation.Contracts.Collection;

/// <summary>Somebody the signed-in user shares their collection with.</summary>
public record GetCollectionMembersResponse
{
    public required string UserId { get; init; }

    /// <summary>Their name and email address. Empty when their account no longer exists.</summary>
    public string? Name { get; init; }
    public string? Email { get; init; }

    public required CollectionRole Role { get; init; }
}
