namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>Stops sharing the collection with somebody.</summary>
    public MakeupCollection RemoveMember(string userId) => this with { Members = Members.RemoveAt(IndexOfMember(userId)) };
}
