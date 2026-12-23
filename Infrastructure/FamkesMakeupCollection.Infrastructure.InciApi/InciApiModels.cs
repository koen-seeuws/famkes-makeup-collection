using System.Text.Json;
using System.Text.Json.Serialization;

namespace FamkesMakeupCollection.Infrastructure.InciApi;

// The subset of INCI API's response shapes this app uses. Values are read leniently: what is missing or of another type
// than expected counts as unknown, so it never gets in the way of the rest.

/// <summary>A product as INCI API knows it. Its ingredients are left out: they are not used.</summary>
internal sealed record InciApiProduct
{
    public string? Name { get; init; }
    public string? Brand { get; init; }

    /// <summary>From general to specific, e.g. "Cosmetics", "Makeup", "Lips", "Lipstick".</summary>
    public IReadOnlyList<string> Category { get; init; } = [];

    /// <summary>The kind of product, e.g. "makeup" or "skincare".</summary>
    public string? Vertical { get; init; }

    /// <summary>What it says about itself, e.g. "Vegan".</summary>
    public IReadOnlyList<string> Labels { get; init; } = [];

    /// <summary>How long it keeps once opened, e.g. "12M".</summary>
    public string? PeriodAfterOpening { get; init; }

    /// <summary>The sun protection factor, e.g. "30".</summary>
    public string? Spf { get; init; }

    /// <summary>The addresses of its pictures. INCI API only sends them to subscriptions that include pictures (Starter and up).</summary>
    public IReadOnlyList<string> ImageUrls { get; init; } = [];

    /// <summary>The product in a reply to a lookup. Empty when there is none in it.</summary>
    public static InciApiProduct? Read(JsonElement reply)
    {
        if (reply.Property("product") is not { ValueKind: JsonValueKind.Object } product)
            return null;

        var details = product.Property("details");

        return new InciApiProduct
        {
            Name = product.Text("name"),
            Brand = product.Text("brand"),
            Category = product.Texts("category"),
            Vertical = product.Text("vertical"),
            Labels = product.Texts("labels"),
            PeriodAfterOpening = details?.Text("periodAfterOpening"),
            Spf = details?.Text("spf"),
            ImageUrls = product.Texts("imageUrls")
        };
    }
}

/// <summary>Why INCI API refused a request: a fixed code (e.g. "product_not_found") and an explanation.</summary>
internal sealed record InciApiError(string? Code, string? Message)
{
    public static readonly InciApiError Unknown = new(null, null);

    public static InciApiError Read(JsonElement reply)
    {
        var message = string.Join(" ", reply.Texts("message"));
        return new InciApiError(reply.Text("code"), message.Length == 0 ? null : message);
    }
}

/// <summary>A product to suggest. INCI API refuses requests with any other properties.</summary>
internal sealed record InciApiSubmission(
    [property: JsonPropertyName("barcode")] string Barcode,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("brand")] string Brand);

internal static class JsonElementExtensions
{
    public static JsonElement? Property(this JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : null;

    /// <summary>The value of a property that is a text or a number.</summary>
    public static string? Text(this JsonElement element, string name) => element.Property(name)?.Text();

    /// <summary>The texts of a property that is a list, or just one text.</summary>
    public static IReadOnlyList<string> Texts(this JsonElement element, string name) => element.Property(name) switch
    {
        { ValueKind: JsonValueKind.Array } list => list.EnumerateArray().Select(Text).OfType<string>().ToList(),
        { } value when value.Text() is { } text => [text],
        _ => []
    };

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
