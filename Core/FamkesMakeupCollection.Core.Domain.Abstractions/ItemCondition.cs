namespace FamkesMakeupCollection.Core.Domain.Abstractions;

/// <summary>How worn a tool is.</summary>
public enum ItemCondition
{
    /// <summary>Not used yet.</summary>
    New,

    /// <summary>Used, and works as it should.</summary>
    Good,

    /// <summary>Shows its age, but still does the job.</summary>
    Worn,

    /// <summary>Sheds, tears or no longer comes clean: time for a new one.</summary>
    NeedsReplacing
}
