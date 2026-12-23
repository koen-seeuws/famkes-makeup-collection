namespace FamkesMakeupCollection.Tests.Playwright.Fakes;

/// <summary>
/// The products <see cref="FakeMakeupApiServer"/> knows, as Makeup API describes them. Made up, like the ones in
/// <see cref="FakeCatalog"/>.
/// </summary>
public static class FakeMakeupApi
{
    /// <summary>Finds a product here, but makes Open Beauty Facts fail.</summary>
    public const string WordsThatFailElsewhere = "stormy liner";

    public static IReadOnlyList<Product> Products { get; } =
    [
        // Everything the app reads about a product.
        new("Marble Haze Lip Lacquer<BR>Coral", "bloomly", "lipstick", "lip_gloss")
        {
            tag_list = ["Vegan", "Canadian"],
            api_featured_image = "//images.example.com/marble-haze.png"
        },
        // Open Beauty Facts has balms of the same range.
        new("Honey Dew Tinted Lipstick", "bloomly", "lipstick", null),
        new("Stormy Waterproof Liner", null, "eyeliner", "pencil")
    ];

    // Named like the properties in the JSON.
    public sealed record Product(string name, string? brand, string product_type, string? category)
    {
        public string[] tag_list { get; init; } = [];
        public string? api_featured_image { get; init; }
    }
}
