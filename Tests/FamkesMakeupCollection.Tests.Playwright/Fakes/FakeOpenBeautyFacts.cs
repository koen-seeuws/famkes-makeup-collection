namespace FamkesMakeupCollection.Tests.Playwright.Fakes;

/// <summary>
/// The products <see cref="FakeOpenBeautyFactsServer"/> knows, as Open Beauty Facts describes them. Made up, like the ones in
/// <see cref="FakeCatalog"/>.
/// </summary>
public static class FakeOpenBeautyFacts
{
    /// <summary>A lip balm that INCI API doesn't know, with everything the app reads about a product.</summary>
    public const string LipBalmBarcode = "2000000000305";

    /// <summary>Another one of the same range, of which hardly anything is known.</summary>
    public const string OtherLipBalmBarcode = "2000000000312";

    /// <summary>A powder that INCI API knows too, by another name (see <see cref="FakeCatalog"/>).</summary>
    public const string PowderBarcode = FakeCatalog.PowderBarcode;

    /// <summary>Searching for this makes Open Beauty Facts fail.</summary>
    public const string FailingWords = "too busy";

    public static IReadOnlyDictionary<string, Product> Products { get; } = new[]
    {
        new Product(LipBalmBarcode, "Honey Dew Lip Balm Vanilla", "Bloomly, Bloomly Benelux")
        {
            categories_tags = ["en:makeup", "en:lip-makeup", "en:lip-balms", "nl:Beauty"],
            labels_tags = ["en:vegan", "en:green-dot"],
            quantity = "4,8g",
            periods_after_opening_tags = ["en:12-months"],
            image_front_small_url = "https://images.example.com/lip-balm.200.jpg",
            image_front_url = "https://images.example.com/lip-balm.400.jpg"
        },
        new Product(OtherLipBalmBarcode, "Honey Dew Lip Balm Cherry", null),
        new Product(PowderBarcode, "Cloud Veil Loose Powder 10 g", "Bloomly") { quantity = "10 g" }
    }.ToDictionary(product => product.code);

    // Named like the properties in the JSON.
    public sealed record Product(string code, string product_name, string? brands)
    {
        public string[] categories_tags { get; init; } = [];
        public string[] labels_tags { get; init; } = [];
        public string? quantity { get; init; }
        public string[] periods_after_opening_tags { get; init; } = [];
        public string? image_front_small_url { get; init; }
        public string? image_front_url { get; init; }
    }
}
