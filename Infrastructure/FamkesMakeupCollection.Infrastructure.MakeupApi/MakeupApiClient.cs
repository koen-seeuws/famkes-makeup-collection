using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions.Services;

namespace FamkesMakeupCollection.Infrastructure.MakeupApi;

/// <summary>Gets the products of Makeup API.</summary>
internal sealed class MakeupApiClient(HttpClient httpClient, IOptions<MakeupApiOptions> options, ILogger<MakeupApiClient> logger)
{
    private const string ByHand = "You can still enter products by hand.";

    /// <summary>
    /// All products there are, about 900. Makeup API can only filter them by exact brand, type and tags, not search them
    /// by name.
    /// </summary>
    /// <exception cref="CatalogUnavailableException">Makeup API could not be reached or refused to answer.</exception>
    public async Task<IReadOnlyList<MakeupApiProduct>> GetProductsAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.DownloadTimeout);

        try
        {
            using var response = await SendAsync(timeout.Token);
            if (!response.IsSuccessStatusCode)
                throw Refused(response);

            var products = MakeupApiProduct.ReadAll(await ReadJsonAsync(response, timeout.Token));
            logger.LogInformation("Got {ProductCount} products from Makeup API.", products.Count);
            return products;
        }
        catch (HttpRequestException ex)
        {
            throw new CatalogUnavailableException($"Makeup API could not be reached. Try again later. {ByHand}", ex);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new CatalogUnavailableException($"Makeup API took too long to answer. Try again later. {ByHand}", ex);
        }
        catch (JsonException ex)
        {
            throw new CatalogUnavailableException($"Makeup API sent an answer that could not be read. Try again later. {ByHand}", ex);
        }
    }

    /// <summary>Tries a second time when it fails: Makeup API sleeps when nobody uses it, and can fail while it wakes up.</summary>
    private async Task<HttpResponseMessage> SendAsync(CancellationToken cancellationToken)
    {
        // With exactly one slash in between, however BaseUrl is written.
        var url = $"{options.Value.BaseUrl.AbsoluteUri.TrimEnd('/')}/api/v1/products.json";

        var response = await httpClient.GetAsync(url, cancellationToken);
        if (response.StatusCode < HttpStatusCode.InternalServerError)
            return response;

        logger.LogInformation("Makeup API replied {StatusCode}. Trying once more.", (int)response.StatusCode);
        response.Dispose();
        return await httpClient.GetAsync(url, cancellationToken);
    }

    private CatalogUnavailableException Refused(HttpResponseMessage response)
    {
        logger.LogWarning("Makeup API replied {StatusCode}.", (int)response.StatusCode);

        var reason = response.StatusCode >= HttpStatusCode.InternalServerError
            ? "Makeup API has a problem right now. Try again later."
            : $"Makeup API refused to answer (HTTP {(int)response.StatusCode}).";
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
