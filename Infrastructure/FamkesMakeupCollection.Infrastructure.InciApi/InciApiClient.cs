using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions.Services;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Infrastructure.InciApi;

/// <summary>Looks up products on INCI API, and suggests ones it doesn't know yet.</summary>
internal sealed class InciApiClient(HttpClient httpClient, IOptions<InciApiOptions> options, ILogger<InciApiClient> logger)
{
    private const string ApiKeyHeader = "X-API-Key";
    private const string RemainingLookupsHeader = "X-RateLimit-Remaining";

    /// <summary>From how many lookups left this month on the log warns about it.</summary>
    private const int FewLookupsLeft = 100;

    private const string ByHand = "You can still enter products by hand.";

    /// <summary>The product with a barcode. Empty when INCI API does not know it.</summary>
    /// <exception cref="ArgumentException">INCI API does not take it for a barcode.</exception>
    /// <exception cref="CatalogUnavailableException">INCI API is not configured, could not be reached or refused the lookup.</exception>
    public async Task<InciApiProduct?> FindProductAsync(Barcode barcode, CancellationToken cancellationToken)
    {
        const string action = "look up the barcode";

        using var request = CreateRequest(HttpMethod.Get, $"products/{Uri.EscapeDataString(barcode.Value)}");

        var product = await SendAsync(request, action, async response =>
        {
            if (!response.IsSuccessStatusCode)
            {
                var error = await ReadErrorAsync(response, cancellationToken);

                // INCI API answers 404 for a barcode it does not know, but also when BaseUrl is wrong.
                if (response.StatusCode == HttpStatusCode.NotFound && error.Code != "route_not_found")
                    return null;
                if (response.StatusCode == HttpStatusCode.BadRequest)
                    throw new ArgumentException($"INCI API does not accept this barcode{(error.Message is { } reason ? $": {reason}" : ".")}");

                throw Refused(response, error, action);
            }

            return InciApiProduct.Read(await ReadJsonAsync(response, cancellationToken));
        }, cancellationToken);

        if (product is null)
            logger.LogInformation("INCI API does not know which product barcode {Barcode} is.", barcode);
        else
            logger.LogDebug("INCI API knows barcode {Barcode} as {ProductName}.", barcode, product.Name);

        return product;
    }

    /// <summary>Suggests a product. Somebody at INCI API looks at it first.</summary>
    /// <exception cref="CatalogUnavailableException">INCI API is not configured, could not be reached or refused the product.</exception>
    public async Task SubmitProductAsync(InciApiSubmission product, CancellationToken cancellationToken)
    {
        const string action = "take the suggestion";

        using var request = CreateRequest(HttpMethod.Post, "products/submit");
        request.Content = JsonContent.Create(product);

        await SendAsync<object?>(request, action, async response =>
        {
            return response.IsSuccessStatusCode
                ? null
                : throw Refused(response, await ReadErrorAsync(response, cancellationToken), action);
        }, cancellationToken);

        logger.LogInformation("Suggested barcode {Barcode} to INCI API as {ProductName}.", product.Barcode, product.Name);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        var settings = options.Value;
        if (!settings.IsConfigured)
            throw new CatalogUnavailableException($"INCI API is not set up yet. Configure InciApi:ApiKey to use it. {ByHand}");

        // With exactly one slash in between, however BaseUrl is written.
        var request = new HttpRequestMessage(method, $"{settings.BaseUrl.AbsoluteUri.TrimEnd('/')}/{path}");
        request.Headers.TryAddWithoutValidation(ApiKeyHeader, settings.ApiKey!.Trim());
        return request;
    }

    /// <summary>Sends a request to INCI API, reporting it being unreachable, slow or incomprehensible as unavailable.</summary>
    private async Task<T> SendAsync<T>(HttpRequestMessage request, string action,
        Func<HttpResponseMessage, Task<T>> read, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            WarnWhenFewLookupsAreLeft(response);
            return await read(response);
        }
        catch (HttpRequestException ex)
        {
            throw new CatalogUnavailableException($"INCI API could not be reached. Try again later. {ByHand}", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new CatalogUnavailableException($"INCI API took too long to {action}. Try again later. {ByHand}", ex);
        }
        catch (JsonException ex)
        {
            throw new CatalogUnavailableException($"INCI API sent an answer that could not be read. Try again later. {ByHand}", ex);
        }
    }

    /// <summary>Logs that INCI API refused a request, and tells the user why.</summary>
    private CatalogUnavailableException Refused(HttpResponseMessage response, InciApiError error, string action)
    {
        // Not INCI API's explanation: it could repeat what was sent, the key included.
        logger.LogWarning("INCI API could not {Action}: it replied {StatusCode} with code {ErrorCode}.",
            action, (int)response.StatusCode, error.Code);

        return new CatalogUnavailableException($"{Explain(response, error, action)} {ByHand}");
    }

    private static string Explain(HttpResponseMessage response, InciApiError error, string action) => response.StatusCode switch
    {
        HttpStatusCode.Unauthorized => "INCI API refused the key. Check InciApi:ApiKey.",
        HttpStatusCode.Forbidden => "The INCI API subscription does not allow this. Check the account on inciapi.com.",
        HttpStatusCode.PaymentRequired => LookupsUsedUp,
        HttpStatusCode.TooManyRequests when error.Code is "quota_exhausted" or "quota_and_credits_exhausted" => LookupsUsedUp,
        HttpStatusCode.TooManyRequests => $"INCI API is receiving too many requests right now. Try again {WhenToRetry(response)}.",
        >= HttpStatusCode.InternalServerError => "INCI API has a problem right now. Try again later.",
        HttpStatusCode.BadRequest or HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity when error.Message is { } reason =>
            $"INCI API could not {action}: {(reason.EndsWith('.') ? reason : reason + ".")}",
        _ => $"INCI API could not {action} (HTTP {(int)response.StatusCode})."
    };

    private const string LookupsUsedUp = "This month's lookups on INCI API are used up.";

    /// <summary>Follows "Try again": INCI API tells how many seconds to wait.</summary>
    private static string WhenToRetry(HttpResponseMessage response) => response.Headers.RetryAfter?.Delta switch
    {
        null => "in a moment",
        { TotalSeconds: <= 1 } => "in 1 second",
        { TotalSeconds: <= 90 } wait => $"in {Math.Ceiling(wait.TotalSeconds):0} seconds",
        { TotalMinutes: <= 90 } wait => $"in {Math.Ceiling(wait.TotalMinutes):0} minutes",
        _ => "later"
    };

    private static async Task<InciApiError> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return InciApiError.Read(await ReadJsonAsync(response, cancellationToken));
        }
        catch (JsonException)
        {
            return InciApiError.Unknown;
        }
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

    private void WarnWhenFewLookupsAreLeft(HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues(RemainingLookupsHeader, out var values)
            && int.TryParse(values.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var remaining)
            && remaining <= FewLookupsLeft)
            logger.LogWarning("Only {RemainingLookups} lookups on INCI API are left this month.", remaining);
    }
}
