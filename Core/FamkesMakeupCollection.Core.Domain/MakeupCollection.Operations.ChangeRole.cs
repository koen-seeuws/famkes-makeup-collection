using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    public MakeupCollection ChangeRole(string userId, CollectionRole role)
    {
        EnsureCanBeGiven(role);
        var index = IndexOfMember(userId);

        return this with { Members = Members.SetItem(index, Members[index] with { Role = role }) };
    }

    private int IndexOfMember(string userId)
    {
        var index = Members.FindIndex(m => IsSameUser(m.UserId, userId));

        if (index < 0)
            throw new KeyNotFoundException("This collection is not shared with them (any more).");

        return index;
    }
}
