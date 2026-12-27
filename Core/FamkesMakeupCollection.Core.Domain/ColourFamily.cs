using System.Collections.Immutable;

namespace FamkesMakeupCollection.Core.Domain;

/// <summary>The colour of a product in one word, whatever its shade is called, e.g. "Red" or "Purple".</summary>
public record ColourFamily : CollectionChoice
{
    /// <summary>The names of the colour families every collection starts with. Its owner can rename and delete them.</summary>
    public static IReadOnlyList<string> StarterNames { get; } =
    [
        "Red", "Pink", "Fuchsia", "Purple", "Plum", "Burgundy", "Berry", "Coral", "Orange",
        "Peach", "Nude", "Beige", "Brown", "Taupe", "Bronze", "Gold", "Silver", "Yellow",
        "Green", "Turquoise", "Blue", "Grey", "Black", "White", "Clear", "Multicolour"
    ];

    internal static ImmutableList<ColourFamily> Starters(string collectionKey) =>
        StarterNames.Select(name => new ColourFamily { Key = CollectionChoices.StarterKey(collectionKey, "colour family", name), Name = name })
            .ToImmutableList();
}
