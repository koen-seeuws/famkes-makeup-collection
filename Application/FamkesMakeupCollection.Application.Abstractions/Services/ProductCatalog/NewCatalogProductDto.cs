using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;

/// <summary>A product the catalog does not know yet.</summary>
public record NewCatalogProductDto
{
    public required Barcode Barcode { get; init; }
    public required string Name { get; init; }
    public required string Brand { get; init; }
}
