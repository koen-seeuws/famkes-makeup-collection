namespace FamkesMakeupCollection.Application.Abstractions.Queries.SearchCatalogProducts;

/// <summary>
/// Products in the external catalog that can be searched by words and by barcode (Open Beauty Facts), to choose one from to
/// prefill the product form. Empty when nothing matches.
/// </summary>
/// <exception cref="Services.CatalogUnavailableException">The catalog could not be reached, or was asked too much.</exception>
public record SearchCatalogProductsQuery : IQuery<IReadOnlyList<SearchCatalogProductsQueryReply>>
{
    /// <summary>Words to search for, e.g. a brand and a name, or an EAN or UPC barcode as typed or scanned.</summary>
    public required string Search { get; init; }
}
