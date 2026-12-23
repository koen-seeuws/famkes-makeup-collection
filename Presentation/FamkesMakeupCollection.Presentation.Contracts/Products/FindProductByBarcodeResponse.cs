namespace FamkesMakeupCollection.Presentation.Contracts.Products;

/// <summary>The product with a barcode, as the catalog (INCI API) knows it.</summary>
public record FindProductByBarcodeResponse
{
    public required string Barcode { get; init; }
    public required string Name { get; init; }
    public string? Brand { get; init; }
    public ProductCategory? Category { get; init; }
    public string? Type { get; init; }
    public IReadOnlyList<string> Labels { get; init; } = [];
    public int? PeriodAfterOpeningMonths { get; init; }
    public string? ThumbnailUrl { get; init; }
}
