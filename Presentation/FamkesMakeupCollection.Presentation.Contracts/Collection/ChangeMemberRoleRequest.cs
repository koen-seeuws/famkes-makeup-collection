namespace FamkesMakeupCollection.Presentation.Contracts.Collection;

public record ChangeMemberRoleRequest
{
    /// <summary><see cref="CollectionRole.Viewer"/> or <see cref="CollectionRole.Editor"/>.</summary>
    public required CollectionRole Role { get; init; }
}
