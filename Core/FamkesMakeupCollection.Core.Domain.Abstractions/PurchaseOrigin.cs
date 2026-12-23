namespace FamkesMakeupCollection.Core.Domain.Abstractions;

/// <summary>How an item was come by.</summary>
public enum PurchaseOrigin
{
    /// <summary>Bought new, from a shop.</summary>
    New,

    /// <summary>Got as a present, or as a free sample.</summary>
    Gift,

    /// <summary>Bought or taken over from somebody else.</summary>
    Secondhand
}
