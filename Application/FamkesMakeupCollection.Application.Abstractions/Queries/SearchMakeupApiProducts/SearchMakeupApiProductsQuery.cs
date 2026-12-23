namespace FamkesMakeupCollection.Application.Abstractions.Queries.SearchMakeupApiProducts;

/// <summary>
/// Products on Makeup API, to choose one from to prefill the product form. It knows no barcodes, so they can only be
/// searched by words. Empty when nothing matches.
/// </summary>
/// <exception cref="Services.CatalogUnavailableException">Makeup API could not be reached.</exception>
public record SearchMakeupApiProductsQuery : IQuery<IReadOnlyList<SearchMakeupApiProductsQueryReply>>
{
    /// <summary>Words to search for, e.g. a brand and a name. A product has to match all of them.</summary>
    public required string Search { get; init; }
}
