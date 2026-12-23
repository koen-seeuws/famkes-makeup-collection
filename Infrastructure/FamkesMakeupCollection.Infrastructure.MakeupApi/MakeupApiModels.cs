using System.Text.Json;

namespace FamkesMakeupCollection.Infrastructure.MakeupApi;

/// <summary>
/// The subset of a product on Makeup API this app uses. Values are read leniently: what is missing or of another type than
/// expected counts as unknown, so it never gets in the way of the rest.
/// </summary>
internal sealed record MakeupApiProduct
{
    /// <summary>As it is on the website it comes from, so it can have HTML and line breaks in it.</summary>
    public string? Name { get; init; }

    /// <summary>In lower case, e.g. "l'oreal".</summary>
    public string? Brand { get; init; }

    /// <summary>One of ten kinds, e.g. "lipstick" or "nail_polish".</summary>
    public string? ProductType { get; init; }

    /// <summary>What it is within its type, e.g. "lip_gloss" for a lipstick or "liquid" for a foundation.</summary>
    public string? Category { get; init; }

    /// <summary>What it says about itself, e.g. "Gluten Free", and who says so, e.g. "CertClean".</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>
    /// Makeup API's own copy of the picture, without "https:" in front. The original (image_link) is not used: many of
    /// those are gone.
    /// </summary>
    public string? FeaturedImage { get; init; }

    /// <summary>The products in a reply.</summary>
    /// <exception cref="JsonException">It is something else, or there are none: Makeup API always has products.</exception>
    public static IReadOnlyList<MakeupApiProduct> ReadAll(JsonElement reply) =>
        reply.ValueKind == JsonValueKind.Array && reply.GetArrayLength() > 0
            ? reply.EnumerateArray().Select(Read).ToList()
            : throw new JsonException("There is no list of products in the reply.");

    private static MakeupApiProduct Read(JsonElement product) => new()
    {
        Name = product.Text("name"),
        Brand = product.Text("brand"),
        ProductType = product.Text("product_type"),
        Category = product.Text("category"),
        Tags = product.Texts("tag_list"),
        FeaturedImage = product.Text("api_featured_image")
    };
}

internal static class JsonElementExtensions
{
    /// <summary>The value of a property that is a text. Empty when there is nothing in it.</summary>
    public static string? Text(this JsonElement element, string name) => element.Property(name)?.Text();

    /// <summary>The texts of a property that is a list.</summary>
    public static IReadOnlyList<string> Texts(this JsonElement element, string name) =>
        element.Property(name) is { ValueKind: JsonValueKind.Array } list
            ? list.EnumerateArray().Select(Text).OfType<string>().ToList()
            : [];

    private static JsonElement? Property(this JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : null;

    private static string? Text(this JsonElement value) =>
        value.ValueKind == JsonValueKind.String && value.GetString() is { } text && !string.IsNullOrWhiteSpace(text) ? text.Trim() : null;
}
