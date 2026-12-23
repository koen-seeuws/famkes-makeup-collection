using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.FindProductByBarcode;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.InciApi.QueryHandlers.FindProductByBarcode;

/// <summary>
/// Looks up a barcode on INCI API, and keeps the answer for a while (see <see cref="InciApiOptions"/>): only so many
/// lookups can be done in a month.
/// </summary>
internal sealed class FindProductByBarcodeQueryHandler(InciApiClient inciApi, IMemoryCache cache, IOptions<InciApiOptions> options)
    : IQueryHandler<FindProductByBarcodeQuery, FindProductByBarcodeQueryReply?>
{
    public async Task<FindProductByBarcodeQueryReply?> HandleAsync(FindProductByBarcodeQuery query, CancellationToken cancellationToken)
    {
        var barcode = Barcode.Parse(query.Barcode);

        // Failures throw and are not cached, so the next lookup tries again.
        return await cache.GetOrCreateAsync(CacheKey(barcode), async entry =>
        {
            var product = await inciApi.FindProductAsync(barcode, cancellationToken);
            var reply = product is null ? null : InciApiProducts.ToReply(barcode, product);

            entry.AbsoluteExpirationRelativeToNow = reply is null
                ? options.Value.UnknownBarcodeCacheDuration
                : options.Value.ProductCacheDuration;
            return reply;
        });
    }

    internal static string CacheKey(Barcode barcode) => $"inci-api:product:{barcode}";
}
