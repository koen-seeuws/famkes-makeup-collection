namespace FamkesMakeupCollection.Core.Domain.Abstractions;

/// <summary>How far a product is through its life.</summary>
public enum UsageStatus
{
    /// <summary>Still new: a backup, or saved for later.</summary>
    Unopened,

    /// <summary>Opened, and used now and then.</summary>
    InUse,

    /// <summary>Used up: an empty.</summary>
    Finished,

    /// <summary>Given away, sold or thrown out before it was empty.</summary>
    Decluttered
}
