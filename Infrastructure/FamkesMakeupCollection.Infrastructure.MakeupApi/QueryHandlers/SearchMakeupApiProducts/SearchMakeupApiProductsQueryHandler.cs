using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchMakeupApiProducts;

namespace FamkesMakeupCollection.Infrastructure.MakeupApi.QueryHandlers.SearchMakeupApiProducts;

/// <summary>
/// Searches the products of Makeup API. It can't do that itself, so this gets all of them, and keeps them for a while (see
/// <see cref="MakeupApiOptions"/>): only the first search has to wait for that.
/// </summary>
internal sealed class SearchMakeupApiProductsQueryHandler(MakeupApiClient makeupApi, IMemoryCache cache, IOptions<MakeupApiOptions> options)
    : IQueryHandler<SearchMakeupApiProductsQuery, IReadOnlyList<SearchMakeupApiProductsQueryReply>>
{
    private const string CacheKey = "makeup-api:products";

    public async Task<IReadOnlyList<SearchMakeupApiProductsQueryReply>> HandleAsync(SearchMakeupApiProductsQuery query, CancellationToken cancellationToken)
    {
        var words = SearchableProduct.WordsOf(query.Search);
        if (words.Count == 0)
            return [];

        return (await GetProductsAsync(cancellationToken))
            .Where(product => product.Matches(words))
            .OrderByDescending(product => product.CountWholeWords(words))
            .Take(options.Value.SearchLimit)
            .Select(product => product.Product)
            .ToList();
    }

    private async Task<IReadOnlyList<SearchableProduct>> GetProductsAsync(CancellationToken cancellationToken) =>
        // Failures throw and are not cached, so the next search tries again.
        (await cache.GetOrCreateAsync<IReadOnlyList<SearchableProduct>>(CacheKey, async entry =>
        {
            var products = await makeupApi.GetProductsAsync(cancellationToken);
            entry.AbsoluteExpirationRelativeToNow = options.Value.ProductsCacheDuration;

            // Some are in it twice, with other colours. Colours are not used, so there would be nothing to choose between.
            return products.Select(MakeupApiProducts.ToReply).OfType<SearchMakeupApiProductsQueryReply>()
                .DistinctBy(product => (product.Name.ToUpperInvariant(), product.Brand))
                .Select(product => new SearchableProduct(product))
                .ToList();
        }))!;
}
