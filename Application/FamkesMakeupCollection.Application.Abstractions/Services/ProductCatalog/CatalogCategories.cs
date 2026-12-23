using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;

/// <summary>Turns the category path of a product in an external catalog into a category and a type of this app.</summary>
public static class CatalogCategories
{
    /// <summary>
    /// Words (or how they start) that tell the category, whatever the vertical is: a lip balm is for the lips, also when
    /// it is skincare. The first match counts, so the order matters, e.g. for nail polish remover and hair perfume.
    /// </summary>
    private static readonly (ProductCategory Category, string[] Words)[] Distinct =
    [
        (ProductCategory.Nails, ["nail", "manicure", "cuticle"]),
        (ProductCategory.Skincare, ["makeup remover", "make up remover"]),
        (ProductCategory.Brows, ["brow", "eyebrow"]),
        (ProductCategory.Eyes, ["mascara", "eyeshadow", "eye shadow", "eyeliner", "eye liner", "eye primer", "kohl", "kajal", "lash", "eyelash"]),
        (ProductCategory.Lips, ["lip"]),
        (ProductCategory.Hair, ["hair", "shampoo", "conditioner"]),
        (ProductCategory.SunCare, ["sun", "self tan", "tanning"]),
        (ProductCategory.Fragrance, ["perfume", "parfum", "fragrance", "eau de", "cologne", "body mist"]),
        (ProductCategory.Cheeks, ["blush", "bronz", "highlight", "contour", "cheek"]),
        (ProductCategory.Face, ["foundation", "concealer", "tinted", "bb cream", "cc cream"]),
        (ProductCategory.Body, ["body", "bath", "shower", "hand", "foot", "deodorant"])
    ];

    /// <summary>Words that only tell the category when the vertical doesn't: a serum can be for the hair too.</summary>
    private static readonly (ProductCategory Category, string[] Words)[] General =
    [
        (ProductCategory.Skincare, ["skincare", "skin care", "cleans", "toner", "serum", "moisturi", "mask", "exfoli", "facial", "face cream", "eye cream", "micellar"]),
        (ProductCategory.Eyes, ["eye"]),
        (ProductCategory.Face, ["face", "complexion", "primer", "powder", "setting"])
    ];

    /// <summary>"makeup" is not one of them: that can be for the face, eyes, lips...</summary>
    private static readonly Dictionary<string, ProductCategory> Verticals = new(StringComparer.OrdinalIgnoreCase)
    {
        ["skincare"] = ProductCategory.Skincare,
        ["haircare"] = ProductCategory.Hair,
        ["bodycare"] = ProductCategory.Body,
        ["fragrance"] = ProductCategory.Fragrance,
        ["nailcare"] = ProductCategory.Nails,
        ["suncare"] = ProductCategory.SunCare,
        ["oralcare"] = ProductCategory.Other
    };

    /// <summary>Parts of a category path that group products, but don't say what a product is.</summary>
    private static readonly HashSet<string> Groups =
    [
        "cosmetics", "beauty", "personal care", "makeup", "make up", "face", "cheeks", "eyes", "eyebrows", "brows", "lips", "nails",
        "skincare", "skin care", "suncare", "sun care", "body", "bodycare", "body care", "hair", "haircare", "hair care",
        "nailcare", "nail care", "oralcare", "oral care", "fragrance", "fragrances", "other"
    ];

    /// <summary>Empty when neither the path nor the vertical tells.</summary>
    /// <param name="path">From general to specific, e.g. "Cosmetics", "Makeup", "Lips", "Lipstick".</param>
    /// <param name="vertical">The kind of product, e.g. "makeup" or "skincare". Empty when the catalog doesn't tell.</param>
    public static ProductCategory? CategoryOf(IReadOnlyList<string> path, string? vertical = null) =>
        Match(path, Distinct)
        ?? VerticalCategoryOf(vertical)
        ?? Match(path, General);

    /// <summary>The most specific part of the path, e.g. "Lipstick". Empty when that is only a group of products.</summary>
    public static string? TypeOf(IReadOnlyList<string> path) =>
        path.Count > 0 && !Groups.Contains(Normalise(path[^1])) ? path[^1] : null;

    private static ProductCategory? VerticalCategoryOf(string? vertical) =>
        vertical is not null && Verticals.TryGetValue(vertical, out var category) ? category : null;

    /// <summary>Looks at the most specific part of the path first.</summary>
    private static ProductCategory? Match(IReadOnlyList<string> path, (ProductCategory Category, string[] Words)[] rules)
    {
        foreach (var part in path.Reverse())
        {
            // The space makes every word start with one, so "lip" is found in "Lip balm" but not in "Clips".
            var text = " " + Normalise(part);
            foreach (var (category, words) in rules)
            {
                if (words.Any(word => text.Contains(" " + word, StringComparison.Ordinal)))
                    return category;
            }
        }

        return null;
    }

    private static string Normalise(string part) => part.Trim().ToLowerInvariant().Replace('-', ' ').Replace('_', ' ');
}
