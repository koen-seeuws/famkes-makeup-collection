using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions.Services;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.OpenBeautyFacts;

/// <summary>Finds products on Open Beauty Facts.</summary>
/// <remarks>It allows about 10 searches and 100 lookups a minute, so it must not be asked on every key press.</remarks>
internal sealed class OpenBeautyFactsClient(HttpClient httpClient, IOptions<OpenBeautyFactsOptions> options, ILogger<OpenBeautyFactsClient> logger)
{
    private const string ByHand = "You can still enter products by hand.";

    /// <summary>The product with a barcode. Empty when Open Beauty Facts does not know it.</summary>
    /// <exception cref="CatalogUnavailableException">Open Beauty Facts could not be reached or refused the lookup.</exception>
    public async Task<OpenBeautyFactsProduct?> FindProductAsync(Barcode barcode, CancellationToken cancellationToken)
    {
        // It answers 404 for a barcode it does not know, or knows as something else than a beauty product.
        var reply = await GetAsync($"api/v2/product/{Uri.EscapeDataString(barcode.Value)}.json?fields={OpenBeautyFactsProduct.Fields}",
            allowNotFound: true, options.Value.LookupTimeout, OpenBeautyFactsProduct.ReadOne, cancellationToken);

        logger.LogDebug("Open Beauty Facts knows barcode {Barcode} as {ProductName}.", barcode, reply?.Name);
        return reply;
    }

    /// <summary>The products that match all words, the best known ones first.</summary>
    /// <exception cref="CatalogUnavailableException">Open Beauty Facts could not be reached or refused the search.</exception>
    public Task<IReadOnlyList<OpenBeautyFactsProduct>> SearchProductsAsync(string words, CancellationToken cancellationToken) =>
        // Not api/v2/search: that one ignores the words, and replies with all products there are.
        GetAsync($"cgi/search.pl?action=process&search_simple=1&json=1&sort_by=unique_scans_n&page_size={options.Value.SearchLimit}"
            + $"&fields={OpenBeautyFactsProduct.Fields}&search_terms={Uri.EscapeDataString(words)}",
            allowNotFound: false, options.Value.SearchTimeout, OpenBeautyFactsProduct.ReadAll, cancellationToken);

    /// <summary>Asks Open Beauty Facts something, reporting it being unreachable, slow or incomprehensible as unavailable.</summary>
    private async Task<T> GetAsync<T>(string pathAndQuery, bool allowNotFound, TimeSpan timeLimit, Func<JsonElement, T> read,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(timeLimit);

        // With exactly one slash in between, however BaseUrl is written.
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{options.Value.BaseUrl.AbsoluteUri.TrimEnd('/')}/{pathAndQuery}");
        request.Headers.TryAddWithoutValidation("User-Agent", options.Value.UserAgent);

        try
        {
            using var response = await httpClient.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode && !(allowNotFound && response.StatusCode == HttpStatusCode.NotFound))
                throw Refused(response);

            return read(await ReadJsonAsync(response, timeout.Token));
        }
        catch (HttpRequestException ex)
        {
            throw new CatalogUnavailableException($"Open Beauty Facts could not be reached. Try again later. {ByHand}", ex);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new CatalogUnavailableException($"Open Beauty Facts took too long to answer. Try again later. {ByHand}", ex);
        }
        catch (JsonException ex)
        {
            // Also when it is too busy: it can reply with a web page that says so.
            throw new CatalogUnavailableException($"Open Beauty Facts sent an answer that could not be read. Try again later. {ByHand}", ex);
        }
    }

    private CatalogUnavailableException Refused(HttpResponseMessage response)
    {
        logger.LogWarning("Open Beauty Facts replied {StatusCode}.", (int)response.StatusCode);

        var reason = response.StatusCode switch
        {
            HttpStatusCode.TooManyRequests => "Open Beauty Facts is receiving too many requests right now. Try again in a minute.",
            >= HttpStatusCode.InternalServerError => "Open Beauty Facts has a problem right now. Try again later.",
            _ => $"Open Beauty Facts refused to answer (HTTP {(int)response.StatusCode})."
        };
        return new CatalogUnavailableException($"{reason} {ByHand}");
    }

    /// <exception cref="JsonException">It is not JSON, or in a character set that .NET does not know.</exception>
    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        }
        catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException)
        {
            throw new JsonException(ex.Message, ex);
        }
    }
}
