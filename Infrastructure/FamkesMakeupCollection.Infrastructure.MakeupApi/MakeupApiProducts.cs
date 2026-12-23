using System.Net;
using System.Text.RegularExpressions;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchMakeupApiProducts;
using FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.MakeupApi;

/// <summary>Turns a product of Makeup API into what this app knows about products.</summary>
internal static partial class MakeupApiProducts
{
    /// <summary>Brands that are called something else than Makeup API's name for them with capitals.</summary>
    private static readonly Dictionary<string, string> Brands = new(StringComparer.OrdinalIgnoreCase)
    {
        ["benefit"] = "Benefit Cosmetics",
        ["colourpop"] = "ColourPop",
        ["covergirl"] = "CoverGirl",
        ["e.l.f."] = "e.l.f. Cosmetics",
        ["fenty"] = "Fenty Beauty",
        ["l'oreal"] = "L'Oréal Paris",
        ["lotus cosmetics usa"] = "Lotus Cosmetics USA",
        ["nyx"] = "NYX Professional Makeup",
        ["wet n wild"] = "Wet n wild"
    };

    /// <summary>Empty when Makeup API doesn't tell what the product is called.</summary>
    public static SearchMakeupApiProductsQueryReply? ToReply(MakeupApiProduct product)
    {
        if (NameOf(product.Name) is not { Length: > 0 } name)
            return null;

        var type = TypeOf(product.ProductType, product.Category, name);

        return new SearchMakeupApiProductsQueryReply
        {
            Name = CatalogTexts.Limit(name, CollectionItemLimits.MaxNameLength)!,
            Brand = CatalogTexts.Limit(BrandOf(product.Brand), CollectionItemLimits.MaxShortTextLength),
            Category = CatalogCategories.CategoryOf(new[] { product.ProductType, type }.OfType<string>().ToList()),
            Type = CatalogTexts.Limit(type, CollectionItemLimits.MaxShortTextLength),
            Labels = CatalogLabels.KnownOf(product.Tags),
            ThumbnailUrl = CatalogTexts.PictureUrlOrNull(product.FeaturedImage is { } url && url.StartsWith("//") ? $"https:{url}" : product.FeaturedImage)
        };
    }

    /// <summary>On one line and without HTML: "Age Defense BB Cream SPF 30" for "Age Defense BB Cream&lt;BR&gt;SPF 30".</summary>
    private static string? NameOf(string? name) =>
        name is null ? null : SpacesPattern().Replace(WebUtility.HtmlDecode(TagPattern().Replace(name, " ")), " ").Trim();

    /// <summary>With capitals: "Burt's Bees" for "burt's bees".</summary>
    private static string? BrandOf(string? brand) =>
        brand is null ? null
            : Brands.GetValueOrDefault(brand) ?? string.Join(' ', brand.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Capitalise));

    /// <summary>What it is, as this app calls it. Empty when Makeup API only tells what it is for.</summary>
    private static string? TypeOf(string? productType, string? category, string name) => (productType, category) switch
    {
        (_, "bb_cc") => name.Contains("CC", StringComparison.Ordinal) ? "CC cream" : "BB cream",
        (_, "concealer") => "Concealer",
        (_, "contour") => "Contour",
        (_, "highlighter") => "Highlighter",
        (_, "lip_gloss") => "Lip gloss",
        (_, "lip_stain") => "Lip tint",
        ("eyebrow", "pencil") => "Brow pencil",
        ("eyebrow", _) => null,
        ("eyeshadow", "palette") => "Eyeshadow palette",
        ("lipstick", "liquid") => "Liquid lipstick",
        // The other categories tell what it is like, e.g. "powder" for a foundation.
        _ => productType is null ? null : Capitalise(productType.Replace('_', ' '))
    };

    private static string Capitalise(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpacesPattern();
}
