namespace FamkesMakeupCollection.Tests.Playwright.Fakes;

/// <summary>
/// The products <see cref="FakeCatalogServer"/> knows, as INCI API describes them. They are made up, and so are their
/// barcodes: shops use the ones that start with a 2 for themselves, so no real product has them.
/// </summary>
public static class FakeCatalog
{
    /// <summary>A lipstick, with everything the app reads about a product.</summary>
    public const string LipstickBarcode = "2000000000015";

    /// <summary>A day cream of a well-known brand, which INCI API spells in another way.</summary>
    public const string DayCreamBarcode = "2000000000022";

    /// <summary>INCI API only knows what this one is called.</summary>
    public const string MysteryBarcode = "2000000000039";

    /// <summary>A perfume for the test that counts how often INCI API is asked about it.</summary>
    public const string PerfumeBarcode = "2000000000046";

    /// <summary>INCI API doesn't know this one, and doesn't let it be suggested either.</summary>
    public const string RefusedBarcode = "2000000000053";

    /// <summary>Looking this up makes INCI API fail.</summary>
    public const string FailingBarcode = "2000000000060";

    /// <summary>Looking this up is one lookup more than there were left this month.</summary>
    public const string TooManyBarcode = "2000000000077";

    /// <summary>A blush with a word without a capital letter in its name.</summary>
    public const string BlushBarcode = "2000000000084";

    /// <summary>A powder that Open Beauty Facts knows too, by another name.</summary>
    public const string PowderBarcode = "2000000000299";

    /// <summary>What INCI API replies for each barcode it knows.</summary>
    public static IReadOnlyDictionary<string, object> Products { get; } = new Dictionary<string, object>
    {
        [LipstickBarcode] = Reply(new
        {
            barcode = LipstickBarcode,
            name = "Velvet Kiss Lipstick",
            brand = "Bloomly",
            category = new[] { "Cosmetics", "Makeup", "Lips", "Lipstick" },
            vertical = "makeup",
            labels = new[] { "Vegan", "Cruelty-free" },
            ingredients = new[] { new { name = "Ricinus Communis Seed Oil", position = 1 } },
            details = new { periodAfterOpening = "18M", spf = (string?)null },
            imageUrls = new[] { "https://images.example.com/lipstick.jpg" }
        }),
        [DayCreamBarcode] = Reply(new
        {
            barcode = DayCreamBarcode,
            name = "Morning Glow Day Cream",
            brand = "LOREAL PARIS",
            category = new[] { "Cosmetics", "Skincare", "Day cream" },
            vertical = "skincare",
            labels = new[] { "Fragrance-free" },
            details = new { periodAfterOpening = "6M", spf = "30" }
        }),
        [MysteryBarcode] = Reply(new { barcode = MysteryBarcode, name = "Mystery Palette" }),
        [PerfumeBarcode] = Reply(new
        {
            barcode = PerfumeBarcode,
            name = "Garden at Dusk",
            brand = "Bloomly",
            category = new[] { "Cosmetics", "Fragrance", "Eau de parfum" },
            vertical = "fragrance"
        }),
        [BlushBarcode] = Reply(new { barcode = BlushBarcode, name = "Touch of Rose Blush", brand = "Bloomly", category = new[] { "Blush" } }),
        [PowderBarcode] = Reply(new
        {
            barcode = PowderBarcode,
            name = "Cloud Veil Setting Powder",
            brand = "Bloomly",
            category = new[] { "Cosmetics", "Makeup", "Face", "Setting powder" },
            vertical = "makeup"
        })
    };

    private static object Reply(object product) => new { product };
}
