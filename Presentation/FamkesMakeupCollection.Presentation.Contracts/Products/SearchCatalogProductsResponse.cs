namespace FamkesMakeupCollection.Presentation.Contracts.Products;

/// <summary>A product that matches the search, as the catalog (Open Beauty Facts) knows it.</summary>
public record SearchCatalogProductsResponse
{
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
}
