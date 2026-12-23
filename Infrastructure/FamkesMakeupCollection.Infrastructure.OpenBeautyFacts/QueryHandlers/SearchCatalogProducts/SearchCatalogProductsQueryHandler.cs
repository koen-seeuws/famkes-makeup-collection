using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchCatalogProducts;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.OpenBeautyFacts.QueryHandlers.SearchCatalogProducts;

/// <summary>Looks a barcode up on Open Beauty Facts, or searches it for anything else.</summary>
internal sealed class SearchCatalogProductsQueryHandler(OpenBeautyFactsClient openBeautyFacts)
    : IQueryHandler<SearchCatalogProductsQuery, IReadOnlyList<SearchCatalogProductsQueryReply>>
{
    public async Task<IReadOnlyList<SearchCatalogProductsQueryReply>> HandleAsync(SearchCatalogProductsQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.Search))
            return [];

        if (Barcode.TryParse(query.Search, out var barcode))
        {
            var product = await openBeautyFacts.FindProductAsync(barcode.Value, cancellationToken);

            // The barcode as asked for: Open Beauty Facts can write it with another number of leading zeros.
            return product is not null && OpenBeautyFactsProducts.ToReply(product) is { } reply
                ? [reply with { Barcode = barcode.Value.Value }]
                : [];
        }

        var products = await openBeautyFacts.SearchProductsAsync(query.Search.Trim(), cancellationToken);
        return products.Select(OpenBeautyFactsProducts.ToReply).OfType<SearchCatalogProductsQueryReply>().ToList();
    }
}
