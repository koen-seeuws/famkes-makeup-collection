using System.Collections.Immutable;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

/// <summary>
/// Whose collection it is, who else may look at it or change it, and the labels, colour families and finishes for its products. The products and tools in it are
/// aggregates of their own, which refer to it by its key (see <see cref="CollectionItem.CollectionKey"/>).
/// </summary>
public partial record MakeupCollection : IAggregate<string>
{
    /// <summary>The account id of its owner: everybody has one collection.</summary>
    public required string Key { get; init; }

    /// <summary>Who it is shared with, in the order they were added. The owner is not one of them.</summary>
    public ImmutableList<CollectionMember> Members { get; init; } = [];

    /// <summary>The colour families its products can belong to, in no particular order.</summary>
    public ImmutableList<ColourFamily> ColourFamilies { get; init; } = [];

    /// <summary>What its products can be marked with, in no particular order.</summary>
    public ImmutableList<CollectionLabel> Labels { get; init; } = [];

    /// <summary>The finishes its products can have, in no particular order.</summary>
    public ImmutableList<CollectionFinish> Finishes { get; init; } = [];

    string IAggregate<string>.AggregateKey
    {
        get => Key;
        init => Key = value;
    }
}
