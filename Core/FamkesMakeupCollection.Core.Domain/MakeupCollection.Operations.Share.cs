using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>Lets somebody look at the collection, or change it too.</summary>
    public MakeupCollection Share(string userId, CollectionRole role)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("Choose who to share the collection with.", nameof(userId));
        EnsureCanBeGiven(role);

        return RoleOf(userId) switch
        {
            CollectionRole.Owner => throw new InvalidOperationException("This is your own collection."),
            not null => throw new InvalidOperationException("The collection is already shared with them."),
            null => this with { Members = Members.Add(new CollectionMember { UserId = userId, Role = role }) }
        };
    }

    private static void EnsureCanBeGiven(CollectionRole role)
    {
        if (role is not (CollectionRole.Viewer or CollectionRole.Editor))
            throw new ArgumentOutOfRangeException(nameof(role), role, "Somebody can view or edit a collection; it has only one owner.");
    }
}
