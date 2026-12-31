using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>
/// Calls the server's API and turns its error replies back into the exceptions the use cases threw, so pages handle
/// them like before: their messages are meant for the user.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>400: <see cref="ApiValidationException"/> when the reply lists errors, otherwise <see cref="ArgumentException"/>.</item>
/// <item>401: the login cookie expired; the user is sent to the sign-in page.</item>
/// <item>403: <see cref="UnauthorizedAccessException"/>.</item>
/// <item>404: <see cref="KeyNotFoundException"/>.</item>
/// <item>409: <see cref="InvalidOperationException"/>.</item>
/// <item>503, or no reply at all: <see cref="ServiceUnavailableException"/>.</item>
/// <item>Anything else: <see cref="ApiException"/>.</item>
/// </list>
/// </remarks>
public abstract class ApiServiceBase
{
    /// <summary>The server's JSON conventions: camelCase names, enums by name.</summary>
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>How long sending pictures and getting a reply may take: a phone's connection can be slow.</summary>
    public static readonly TimeSpan UploadTimeout = TimeSpan.FromMinutes(10);

    /// <summary>How long everything else may take.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(100);

    private readonly HttpClient _http;
    private readonly NavigationManager _navigation;

    protected ApiServiceBase(HttpClient http, NavigationManager navigation)
    {
        _http = http;
        _navigation = navigation;
    }

    protected async Task<T> GetAsync<T>(string uri, CancellationToken cancellationToken = default) =>
        await GetOrDefaultAsync<T>(uri, cancellationToken)
        ?? throw new ApiException($"The server sent no reply to GET {uri}.", HttpStatusCode.NoContent);

    /// <summary>The reply of a GET, or <c>default</c> when the server replies 204 No Content (nothing found).</summary>
    protected async Task<T?> GetOrDefaultAsync<T>(string uri, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Get, uri), cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    /// <summary>The reply of a GET, or <c>default</c> when the server replies 401 Unauthorized (nobody is signed in).</summary>
    protected async Task<T?> GetOrDefaultWhenSignedOutAsync<T>(string uri, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        using var response = await SendInTimeAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return default;
        if (!response.IsSuccessStatusCode)
            throw await ToExceptionAsync(response, cancellationToken);

        return await ReadAsync<T>(response, cancellationToken);
    }

    protected async Task PostAsync<TBody>(string uri, TBody body, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Post, uri) { Content = Json(body) }, cancellationToken);
    }

    protected async Task<TReply> PostAsync<TBody, TReply>(string uri, TBody body, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Post, uri) { Content = Json(body) }, cancellationToken);
        return await ReadAsync<TReply>(response, cancellationToken)
            ?? throw new ApiException($"The server sent no reply to POST {uri}.", HttpStatusCode.NoContent);
    }

    /// <summary>A GET that is replied to with a file instead of JSON.</summary>
    protected async Task<byte[]> GetFileAsync(string uri, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Get, uri), cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    /// <summary>A POST that is replied to with a file instead of JSON.</summary>
    protected async Task<(byte[] Content, string ContentType)> PostForFileAsync<TBody>(string uri, TBody body, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Post, uri) { Content = Json(body) }, cancellationToken);
        return (await response.Content.ReadAsByteArrayAsync(cancellationToken),
            response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream");
    }

    /// <summary>A POST without a body.</summary>
    protected async Task PostAsync(string uri, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Post, uri), cancellationToken);
    }

    protected async Task PutAsync<TBody>(string uri, TBody body, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Put, uri) { Content = Json(body) }, cancellationToken);
    }

    /// <summary>A POST with an item, and new pictures of it as files.</summary>
    protected async Task<TReply> PostWithPicturesAsync<TItem, TReply>(string uri, TItem item, IReadOnlyList<NewPicture> pictures,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Post, uri) { Content = Form(item, pictures) }, cancellationToken);
        return await ReadAsync<TReply>(response, cancellationToken)
            ?? throw new ApiException($"The server sent no reply to POST {uri}.", HttpStatusCode.NoContent);
    }

    /// <summary>A PUT with an item, and new pictures of it as files.</summary>
    protected async Task PutWithPicturesAsync<TItem>(string uri, TItem item, IReadOnlyList<NewPicture> pictures,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Put, uri) { Content = Form(item, pictures) }, cancellationToken);
    }

    protected async Task DeleteAsync(string uri, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Delete, uri), cancellationToken);
    }

    /// <summary>Escapes a value for use as one segment of a URL path, or as a query string value.</summary>
    protected static string Escape(string value) => Uri.EscapeDataString(value);

    private static JsonContent Json<TBody>(TBody body) => JsonContent.Create(body, options: JsonOptions);

    /// <summary>An item and its new pictures in one request, the way <see cref="ItemUpload"/> describes.</summary>
    private static MultipartFormDataContent Form<TItem>(TItem item, IReadOnlyList<NewPicture> pictures)
    {
        var form = new MultipartFormDataContent { { Json(item), ItemUpload.ItemPart } };
        foreach (var picture in pictures)
        {
            var file = new ByteArrayContent(picture.Content);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(file, ItemUpload.PicturesPart, picture.Name);
        }

        return form;
    }

    private static async Task<T?> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken) =>
        response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0
            ? default
            : await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        {
            var response = await ReachAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
                return response;

            using (response)
                throw await ToExceptionAsync(response, cancellationToken);
        }
    }

    private async Task<HttpResponseMessage> ReachAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await SendInTimeAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new ServiceUnavailableException("The server can't be reached. Check your connection and try again.", ex);
        }
    }

    private async Task<HttpResponseMessage> SendInTimeAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(request.Content is MultipartFormDataContent ? UploadTimeout : Timeout);
        return await _http.SendAsync(request, timeout.Token);
    }

    private async Task<Exception> ToExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            SignInAgain();
            return new UnauthorizedAccessException("You were signed out. Sign in again to continue.");
        }

        var (detail, errors) = await ReadProblemAsync(response, cancellationToken);
        var message = detail ?? (errors.Count > 0 ? string.Join(" ", errors) : $"The server replied {(int)response.StatusCode} {response.ReasonPhrase}.");

        return response.StatusCode switch
        {
            HttpStatusCode.BadRequest when errors.Count > 0 => new ApiValidationException(errors),
            HttpStatusCode.BadRequest => new ArgumentException(message),
            HttpStatusCode.Forbidden => new UnauthorizedAccessException(message),
            HttpStatusCode.NotFound => new KeyNotFoundException(message),
            HttpStatusCode.Conflict => new InvalidOperationException(message),
            HttpStatusCode.ServiceUnavailable => new ServiceUnavailableException(message),
            _ => new ApiException(message, response.StatusCode)
        };
    }

    /// <summary>The <c>detail</c> and <c>errors</c> of a problem details reply (RFC 9457), when it is one.</summary>
    private static async Task<(string? Detail, IReadOnlyList<string> Errors)> ReadProblemAsync(HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            var root = problem.RootElement;
            var detail = root.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;

            List<string> errors = [];
            if (root.TryGetProperty("errors", out var e))
            {
                // A list from the command validators; ASP.NET Core's own validation groups them per field.
                if (e.ValueKind == JsonValueKind.Array)
                    errors.AddRange(e.EnumerateArray().Select(error => error.GetString()).OfType<string>());
                else if (e.ValueKind == JsonValueKind.Object)
                    errors.AddRange(e.EnumerateObject()
                        .SelectMany(field => field.Value.EnumerateArray().Select(error => error.GetString()).OfType<string>()));
            }

            return (detail, errors);
        }
        catch (JsonException)
        {
            return (null, []);
        }
    }

    private void SignInAgain()
    {
        var returnUrl = "/" + _navigation.ToBaseRelativePath(_navigation.Uri);
        _navigation.NavigateTo($"account/login?returnUrl={Uri.EscapeDataString(returnUrl)}", forceLoad: true);
    }
}
