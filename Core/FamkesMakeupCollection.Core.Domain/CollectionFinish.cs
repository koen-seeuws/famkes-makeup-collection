using System.Collections.Immutable;

namespace FamkesMakeupCollection.Core.Domain;

/// <summary>How a product can look once it is on, e.g. "Matte" or "Glossy".</summary>
public record CollectionFinish : CollectionChoice
{
    /// <summary>The names of the finishes every collection starts with. Its owner can rename and delete them.</summary>
    public static IReadOnlyList<string> StarterNames { get; } =
    [
        "Matte", "Soft matte", "Velvet", "Satin", "Natural", "Cream", "Sheer", "Radiant", "Dewy", "Glossy",
        "Pearl", "Shimmer", "Metallic", "Glitter", "Duochrome", "Holographic"
    ];

    internal static ImmutableList<CollectionFinish> Starters(string collectionKey) =>
        StarterNames.Select(name => new CollectionFinish { Key = CollectionChoices.StarterKey(collectionKey, "finish", name), Name = name })
            .ToImmutableList();
}
