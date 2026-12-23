namespace FamkesMakeupCollection.Presentation.Contracts;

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
