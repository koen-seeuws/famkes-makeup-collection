namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Common kinds of products within each category, offered as suggestions when entering a product.</summary>
public static class KnownProductTypes
{
    public static IReadOnlyList<string> For(ProductCategory category) => category switch
    {
        ProductCategory.Face =>
        [
            "Foundation", "Concealer", "Primer", "Powder", "Setting powder", "Setting spray", "BB cream", "CC cream",
            "Tinted moisturiser", "Colour corrector", "Face palette"
        ],
        ProductCategory.Cheeks =>
        [
            "Blush", "Bronzer", "Highlighter", "Contour", "Lip and cheek tint", "Cheek palette"
        ],
        ProductCategory.Eyes =>
        [
            "Eyeshadow", "Eyeshadow palette", "Eyeshadow stick", "Eyeshadow primer", "Eyeliner", "Kohl pencil", "Mascara",
            "False lashes", "Lash glue", "Lash serum", "Pigment", "Eye glitter"
        ],
        ProductCategory.Brows =>
        [
            "Brow pencil", "Brow gel", "Brow pomade", "Brow powder", "Brow pen", "Brow wax", "Brow serum"
        ],
        ProductCategory.Lips =>
        [
            "Lipstick", "Liquid lipstick", "Lip gloss", "Lip liner", "Lip balm", "Lip oil", "Lip tint", "Lip plumper",
            "Lip mask", "Lip scrub"
        ],
        ProductCategory.Nails =>
        [
            "Nail polish", "Gel polish", "Base coat", "Top coat", "Nail treatment", "Cuticle oil", "Nail polish remover",
            "Press-on nails", "Nail art"
        ],
        ProductCategory.Skincare =>
        [
            "Cleanser", "Makeup remover", "Micellar water", "Toner", "Exfoliant", "Serum", "Moisturiser", "Night cream",
            "Eye cream", "Face oil", "Face mask", "Sheet mask", "Face mist", "Spot treatment"
        ],
        ProductCategory.SunCare =>
        [
            "Sunscreen", "After sun", "Self tan"
        ],
        ProductCategory.Body =>
        [
            "Body lotion", "Body butter", "Body oil", "Body scrub", "Shower gel", "Bath bomb", "Hand cream", "Foot cream",
            "Deodorant"
        ],
        ProductCategory.Hair =>
        [
            "Shampoo", "Conditioner", "Leave-in conditioner", "Dry shampoo", "Hair mask", "Hair oil", "Heat protectant",
            "Styling cream", "Mousse", "Hairspray", "Hair colour"
        ],
        ProductCategory.Fragrance =>
        [
            "Eau de parfum", "Eau de toilette", "Body mist", "Perfume oil", "Hair mist", "Perfume set"
        ],
        _ =>
        [
            "Mixed palette", "Gift set", "Advent calendar", "Travel set", "Sample set"
        ]
    };

    /// <summary>The category a well-known type belongs to. Empty for any other type.</summary>
    public static ProductCategory? CategoryOf(string? type) =>
        Enum.GetValues<ProductCategory>().Cast<ProductCategory?>()
            .FirstOrDefault(category => For(category!.Value).Contains(type?.Trim(), StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// The well-known type that is meant, also when it is written as several of them ("Lip balms" becomes "Lip balm"), else
    /// the type as it is, trimmed.
    /// </summary>
    public static string Normalize(string type)
    {
        var trimmed = type.Trim();
        return Enum.GetValues<ProductCategory>().SelectMany(For)
            .FirstOrDefault(known => SearchText.AreSame(known, trimmed) || SearchText.AreSame(known + "s", trimmed)) ?? trimmed;
    }

    /// <summary>
    /// Suggestions matching <paramref name="search"/>: the well-known types of the category, or of all of them while none
    /// is chosen.
    /// </summary>
    public static IEnumerable<string> Suggest(ProductCategory? category, string? search) =>
        (category is { } chosen ? For(chosen) : Enum.GetValues<ProductCategory>().SelectMany(For))
            .Where(type => SearchText.Contains(type, search));
}
