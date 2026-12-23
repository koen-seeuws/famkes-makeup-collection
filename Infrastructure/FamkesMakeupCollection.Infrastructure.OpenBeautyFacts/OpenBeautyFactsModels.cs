using System.Text.Json;

namespace FamkesMakeupCollection.Infrastructure.OpenBeautyFacts;

/// <summary>
/// The subset of a product on Open Beauty Facts this app uses. Values are read leniently: what is missing or of another
/// type than expected counts as unknown, so it never gets in the way of the rest.
/// </summary>
internal sealed record OpenBeautyFactsProduct
{
    /// <summary>What to ask for; a whole product is a lot more.</summary>
    public const string Fields = "code,product_name,product_name_en,brands,categories_tags,labels_tags,quantity,"
        + "periods_after_opening,periods_after_opening_tags,image_front_small_url,image_front_url";

    /// <summary>The barcode, mostly.</summary>
    public string? Code { get; init; }

    /// <summary>In the main language of the product, or else in English.</summary>
    public string? Name { get; init; }

    /// <summary>One or more, separated by commas, e.g. "Maybelline, L'Oréal".</summary>
    public string? Brands { get; init; }

    /// <summary>
    /// From general to specific, each with its language, e.g. "en:makeup", "en:lip-makeup", "en:lipsticks". The ones that
    /// Open Beauty Facts doesn't know come last, as they were typed, e.g. "nl:Lipmake-up".
    /// </summary>
    public IReadOnlyList<string> Categories { get; init; } = [];

    /// <summary>What it says about itself, written like <see cref="Categories"/>, e.g. "en:vegan".</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];

    /// <summary>How much is in it, as it was typed, e.g. "9,5ml".</summary>
    public string? Quantity { get; init; }

    /// <summary>How long it keeps once opened, e.g. "12m".</summary>
    public string? PeriodAfterOpening { get; init; }

    /// <summary>The front of the packaging, 200 pixels high or wide.</summary>
    public string? SmallImageUrl { get; init; }

    /// <summary>The front of the packaging, 400 pixels high or wide.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>The product in a reply to a lookup by barcode. Empty when there is none in it.</summary>
    public static OpenBeautyFactsProduct? ReadOne(JsonElement reply) =>
        reply.Property("product") is { ValueKind: JsonValueKind.Object } product ? Read(product) : null;

    /// <summary>The products in a reply to a search.</summary>
    /// <exception cref="JsonException">It is something else.</exception>
    public static IReadOnlyList<OpenBeautyFactsProduct> ReadAll(JsonElement reply) =>
        reply.Property("products") is { ValueKind: JsonValueKind.Array } products
            ? products.EnumerateArray().Select(Read).ToList()
            : throw new JsonException("There is no list of products in the reply.");

    private static OpenBeautyFactsProduct Read(JsonElement product) => new()
    {
        Code = product.Text("code"),
        Name = product.Text("product_name") ?? product.Text("product_name_en"),
        Brands = product.Text("brands"),
        Categories = product.Texts("categories_tags"),
        Labels = product.Texts("labels_tags"),
        Quantity = product.Text("quantity"),
        // The tag is always written the same way, e.g. "en:12-months", but it is not always there.
        PeriodAfterOpening = product.Texts("periods_after_opening_tags").FirstOrDefault() ?? product.Text("periods_after_opening"),
        SmallImageUrl = product.Text("image_front_small_url"),
        ImageUrl = product.Text("image_front_url")
    };
}

internal static class JsonElementExtensions
{
    public static JsonElement? Property(this JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : null;

    /// <summary>The value of a property that is a text or a number. Empty when there is nothing in it.</summary>
    public static string? Text(this JsonElement element, string name) => element.Property(name)?.Text();

    /// <summary>The texts of a property that is a list.</summary>
    public static IReadOnlyList<string> Texts(this JsonElement element, string name) =>
        element.Property(name) is { ValueKind: JsonValueKind.Array } list
            ? list.EnumerateArray().Select(Text).OfType<string>().ToList()
            : [];

    private static string? Text(this JsonElement value)
    {
        var text = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null
        };
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
