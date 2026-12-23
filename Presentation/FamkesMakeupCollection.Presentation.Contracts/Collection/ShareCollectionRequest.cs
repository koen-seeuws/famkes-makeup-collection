namespace FamkesMakeupCollection.Presentation.Contracts.Collection;

/// <summary>Who to share the signed-in user's collection with.</summary>
public record ShareCollectionRequest
{
    /// <summary>The email address they sign in with.</summary>
    public required string Email { get; init; }

    /// <summary><see cref="CollectionRole.Viewer"/> or <see cref="CollectionRole.Editor"/>.</summary>
    public required CollectionRole Role { get; init; }
}
