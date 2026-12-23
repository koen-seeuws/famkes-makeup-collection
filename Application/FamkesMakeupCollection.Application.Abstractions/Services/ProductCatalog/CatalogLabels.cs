namespace FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;

/// <summary>Turns what an external catalog says about a product into labels of this app.</summary>
public static class CatalogLabels
{
    /// <summary>
    /// The labels worth keeping, as this app writes them. The others are mostly about the packaging or the country it was
    /// made in, or are whole sentences.
    /// </summary>
    private static readonly Dictionary<string, string> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["alcohol free"] = "Alcohol-free", ["no alcohol"] = "Alcohol-free",
        ["cruelty free"] = "Cruelty-free", ["crueltyfree"] = "Cruelty-free", ["not tested on animals"] = "Cruelty-free",
        ["dermatologically tested"] = "Dermatologically tested",
        ["fragrance free"] = "Fragrance-free", ["no fragrance"] = "Fragrance-free", ["no perfume"] = "Fragrance-free",
        ["gluten free"] = "Gluten-free", ["no gluten"] = "Gluten-free",
        ["hypoallergenic"] = "Hypoallergenic",
        ["natural"] = "Natural",
        ["non comedogenic"] = "Non-comedogenic",
        ["oil free"] = "Oil-free",
        ["organic"] = "Organic",
        ["paraben free"] = "Paraben-free", ["no parabens"] = "Paraben-free",
        ["silicone free"] = "Silicone-free", ["no silicones"] = "Silicone-free",
        ["sulfate free"] = "Sulphate-free", ["no sulfates"] = "Sulphate-free",
        ["vegan"] = "Vegan",
        ["waterproof"] = "Waterproof"
    };

    /// <summary>The ones worth keeping, each once.</summary>
    /// <param name="labels">In English, with spaces between the words, e.g. "gluten free".</param>
    public static IReadOnlyList<string> KnownOf(IEnumerable<string> labels) =>
        labels.Select(label => Known.GetValueOrDefault(label)).OfType<string>().Distinct().ToList();
}
