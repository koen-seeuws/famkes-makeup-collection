namespace FamkesMakeupCollection.Core.Domain.Abstractions;

/// <summary>What somebody may do with a collection.</summary>
public enum CollectionRole
{
    /// <summary>Looks at the items, without their prices and notes.</summary>
    Viewer,

    /// <summary>Also sees prices and notes, and adds, changes and deletes items.</summary>
    Editor,

    /// <summary>Whose collection it is. Also decides who it is shared with.</summary>
    Owner
}

public static class CollectionRoleExtensions
{
    public static bool CanEdit(this CollectionRole role) => role is CollectionRole.Editor or CollectionRole.Owner;

    /// <summary>What was paid and what the owner wrote down is not for everybody who may look.</summary>
    public static bool SeesPricesAndNotes(this CollectionRole role) => role is CollectionRole.Editor or CollectionRole.Owner;
}
