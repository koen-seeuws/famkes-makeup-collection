using FamkesMakeupCollection.Application.Abstractions.Queries.SearchCatalogProducts;
using FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.OpenBeautyFacts;

/// <summary>Turns a product of Open Beauty Facts into what this app knows about products.</summary>
internal static class OpenBeautyFactsProducts
{
    private const string English = "en:";

    /// <summary>
    /// Categories that only group products, on top of the ones in <see cref="CatalogCategories"/>, or that are about the
    /// website itself.
    /// </summary>
    private static readonly HashSet<string> Groups = new(StringComparer.OrdinalIgnoreCase)
    {
        "lip makeup", "eyes makeup", "eye makeup", "face makeup", "nail makeup", "lip cosmetics", "in sun protections",
        "non food products", "non open products facts", "open beauty facts", "incorrect product type"
    };

    /// <summary>
    /// The labels worth keeping, as this app writes them. The others are mostly about the packaging or the country it was
    /// made in, or are whole sentences.
    /// </summary>
    private static readonly Dictionary<string, string> KnownLabels = new(StringComparer.OrdinalIgnoreCase)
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

    /// <summary>Empty when Open Beauty Facts has a page for the product, but not what it is called.</summary>
    public static SearchCatalogProductsQueryReply? ToReply(OpenBeautyFactsProduct product)
    {
        if (product.Name is not { } name)
            return null;

        return new SearchCatalogProductsQueryReply
        {
            Barcode = Barcode.TryParse(product.Code, out var barcode) ? barcode.Value.Value : null,
            Name = CatalogTexts.Limit(name, CollectionItemLimits.MaxNameLength)!,
            Brand = CatalogTexts.Limit(FirstOf(product.Brands), CollectionItemLimits.MaxShortTextLength),
            // Words like "lip" and "mascara" also tell the category in other languages.
            Category = CatalogCategories.CategoryOf(product.Categories.Select(NameOf).ToList()),
            Type = CatalogTexts.Limit(TypeOf(product.Categories), CollectionItemLimits.MaxShortTextLength),
            Size = CatalogTexts.Limit(product.Quantity, CollectionItemLimits.MaxShortTextLength),
            Labels = product.Labels.Select(label => KnownLabels.GetValueOrDefault(NameOf(label))).OfType<string>().Distinct().ToList(),
            PeriodAfterOpeningMonths = CatalogTexts.ToMonths(product.PeriodAfterOpening is { } period ? NameOf(period) : null),
            PreviewUrl = CatalogTexts.PictureUrlOrNull(product.SmallImageUrl),
            ThumbnailUrl = CatalogTexts.PictureUrlOrNull(product.ImageUrl)
        };
    }

    /// <summary>The most specific category in English, which the app is in, e.g. "Lipsticks". Empty when that is only a group of products.</summary>
    private static string? TypeOf(IReadOnlyList<string> categories)
    {
        var path = categories
            .Where(category => category.StartsWith(English, StringComparison.OrdinalIgnoreCase))
            .Select(NameOf)
            .Where(name => name.Length > 0 && !Groups.Contains(name))
            .ToList();

        // Categories that aren't in the right order, as somebody typed them, can end with a group.
        while (path.Count > 0 && CatalogCategories.TypeOf(path) is null)
            path.RemoveAt(path.Count - 1);

        return path.Count > 0 ? char.ToUpperInvariant(path[^1][0]) + path[^1][1..] : null;
    }

    /// <summary>What a tag is called: "lip balms" for "en:lip-balms".</summary>
    private static string NameOf(string tag) => tag[(tag.IndexOf(':') + 1)..].Replace('-', ' ').Trim();

    /// <summary>The first of the texts between commas.</summary>
    private static string? FirstOf(string? texts) =>
        texts?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
}
