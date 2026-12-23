namespace FamkesMakeupCollection.Presentation.Contracts.Products;

/// <summary>A product that matches the search, as Makeup API knows it.</summary>
public record SearchMakeupApiProductsResponse
{
    public required string Name { get; init; }
    public string? Brand { get; init; }
    public ProductCategory? Category { get; init; }
    public string? Type { get; init; }
    public IReadOnlyList<string> Labels { get; init; } = [];

    /// <summary>The picture for in the collection.</summary>
    public string? ThumbnailUrl { get; init; }
}
