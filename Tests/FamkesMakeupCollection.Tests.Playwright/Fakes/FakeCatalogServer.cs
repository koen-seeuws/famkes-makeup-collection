using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FamkesMakeupCollection.Tests.Playwright.Fakes;

/// <summary>
/// Stands in for INCI API: answers the few kinds of requests the app sends it, from <see cref="FakeCatalog"/>.
/// </summary>
public sealed class FakeCatalogServer : IAsyncDisposable
{
    /// <summary>The key of the app's account: requests without it are refused.</summary>
    public const string ApiKey = "test-key";

    private readonly WebApplication _server;
    private readonly ConcurrentQueue<string> _lookups = new();
    private readonly ConcurrentDictionary<string, string> _suggestions = new();

    public FakeCatalogServer()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _server = builder.Build();

        _server.Use(RefuseWithoutKeyAsync);
        _server.MapGet("/v1/products/{barcode}", FindProduct);
        _server.MapPost("/v1/products/submit", SuggestProductAsync);
    }

    /// <summary>What the app is told INCI API's address is.</summary>
    public string Url => $"{_server.Urls.Single()}/v1/";

    /// <summary>The barcodes that were looked up, each as often as it was.</summary>
    public IReadOnlyCollection<string> Lookups => _lookups;

    /// <summary>What users suggested, by barcode: everything the app sent.</summary>
    public IReadOnlyDictionary<string, string> Suggestions => _suggestions;

    public Task StartAsync() => _server.StartAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    private static async Task RefuseWithoutKeyAsync(HttpContext context, RequestDelegate next)
    {
        if (context.Request.Headers["X-API-Key"] == ApiKey)
            await next(context);
        else
            await Error(StatusCodes.Status401Unauthorized, "invalid_api_key", "Invalid API key.").ExecuteAsync(context);
    }

    private IResult FindProduct(string barcode)
    {
        _lookups.Enqueue(barcode);

        return barcode switch
        {
            FakeCatalog.FailingBarcode => Error(StatusCodes.Status500InternalServerError, "internal_error", "Something went wrong."),
            FakeCatalog.TooManyBarcode => Error(StatusCodes.Status429TooManyRequests, "quota_exhausted", "Monthly quota exhausted."),
            _ when FakeCatalog.Products.TryGetValue(barcode, out var reply) => Results.Json(reply),
            _ => Error(StatusCodes.Status404NotFound, "product_not_found", "Product not found.")
        };
    }

    private async Task<IResult> SuggestProductAsync(HttpRequest request)
    {
        using var reader = new StreamReader(request.Body);
        var body = await reader.ReadToEndAsync();
        using var suggestion = JsonDocument.Parse(body);
        var barcode = suggestion.RootElement.GetProperty("barcode").GetString()!;
        if (barcode == FakeCatalog.RefusedBarcode)
            return Error(StatusCodes.Status400BadRequest, "validation_error", "This barcode is not allowed.");

        _suggestions[barcode] = body;
        return Results.Json(new { status = "pending" }, statusCode: StatusCodes.Status201Created);
    }

    private static IResult Error(int statusCode, string code, string message) =>
        Results.Json(new { statusCode, code, message }, statusCode: statusCode);
}
