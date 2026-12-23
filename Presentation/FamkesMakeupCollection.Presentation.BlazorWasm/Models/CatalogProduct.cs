namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>A product in one of the external catalogs, to prefill the product form from.</summary>
public sealed record CatalogProduct
{
    public const string InciApi = "INCI API";
    public const string OpenBeautyFacts = "Open Beauty Facts";
    public const string MakeupApi = "Makeup API";

    /// <summary>The name of the catalog it is in.</summary>
    public required string Source { get; init; }

    public string? Barcode { get; init; }
    public required string Name { get; init; }
    public string? Brand { get; init; }
    public ProductCategory? Category { get; init; }
    public string? Type { get; init; }
    public string? Size { get; init; }
    public IReadOnlyList<string> Labels { get; init; } = [];
    public int? PeriodAfterOpeningMonths { get; init; }

    /// <summary>A small picture, to recognise it in a list.</summary>
    public string? PreviewUrl { get; init; }

    /// <summary>The picture for in the collection.</summary>
    public string? ThumbnailUrl { get; init; }

    public static CatalogProduct From(FindProductByBarcodeResponse product) => new()
    {
        Source = InciApi,
        Barcode = product.Barcode,
        Name = product.Name,
        Brand = product.Brand,
        Category = product.Category,
        Type = product.Type,
        Labels = product.Labels,
        PeriodAfterOpeningMonths = product.PeriodAfterOpeningMonths,
        // INCI API has no smaller ones.
        PreviewUrl = product.ThumbnailUrl,
        ThumbnailUrl = product.ThumbnailUrl
    };

    public static CatalogProduct From(SearchCatalogProductsResponse product) => new()
    {
        Source = OpenBeautyFacts,
        Barcode = product.Barcode,
        Name = product.Name,
        Brand = product.Brand,
        Category = product.Category,
        Type = product.Type,
        Size = product.Size,
        Labels = product.Labels,
        PeriodAfterOpeningMonths = product.PeriodAfterOpeningMonths,
        PreviewUrl = product.PreviewUrl,
        ThumbnailUrl = product.ThumbnailUrl
    };

    public static CatalogProduct From(SearchMakeupApiProductsResponse product) => new()
    {
        Source = MakeupApi,
        Name = product.Name,
        Brand = product.Brand,
        Category = product.Category,
        Type = product.Type,
        Labels = product.Labels,
        // Makeup API has no smaller ones, but they are small already.
        PreviewUrl = product.ThumbnailUrl,
        ThumbnailUrl = product.ThumbnailUrl
    };
}
