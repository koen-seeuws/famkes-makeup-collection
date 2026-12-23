using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>What somebody may do with the collection. Empty when it is not shared with them.</summary>
    public CollectionRole? RoleOf(string userId) =>
        IsSameUser(Key, userId) ? CollectionRole.Owner : Members.Find(m => IsSameUser(m.UserId, userId))?.Role;

    /// <summary>Account ids are the same in upper and lower case.</summary>
    private static bool IsSameUser(string userId, string otherUserId) =>
        string.Equals(userId, otherUserId, StringComparison.OrdinalIgnoreCase);
}
