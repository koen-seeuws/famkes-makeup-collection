using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FamkesMakeupCollection.Tests.Playwright.Fakes;

/// <summary>
/// Stands in for Open Beauty Facts: answers the searches and lookups the app sends it, from <see cref="FakeOpenBeautyFacts"/>.
/// </summary>
public sealed class FakeOpenBeautyFactsServer : IAsyncDisposable
{
    private readonly WebApplication _server;
    private readonly ConcurrentQueue<string> _searches = new();

    public FakeOpenBeautyFactsServer()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _server = builder.Build();

        _server.MapGet("/api/v2/product/{barcode}.json", FindProduct);
        _server.MapGet("/cgi/search.pl", Search);
    }

    /// <summary>What the app is told Open Beauty Facts' address is.</summary>
    public string Url => _server.Urls.Single();

    /// <summary>The words that were searched for.</summary>
    public IReadOnlyCollection<string> Searches => _searches;

    public Task StartAsync() => _server.StartAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    private static IResult FindProduct(string barcode) => FakeOpenBeautyFacts.Products.GetValueOrDefault(barcode) is { } product
        ? Results.Json(new { code = barcode, status = 1, product })
        : Results.Json(new { code = barcode, status = 0, status_verbose = "product not found" }, statusCode: StatusCodes.Status404NotFound);

    private IResult Search([Microsoft.AspNetCore.Mvc.FromQuery(Name = "search_terms")] string words)
    {
        _searches.Enqueue(words);
        if (words is FakeOpenBeautyFacts.FailingWords or FakeMakeupApi.WordsThatFailElsewhere)
            return Results.Text("<html>Too busy</html>", "text/html", statusCode: StatusCodes.Status503ServiceUnavailable);

        var products = FakeOpenBeautyFacts.Products.Values
            .Where(product => words.Split(' ').All(word => $"{product.product_name} {product.brands}".Contains(word, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        return Results.Json(new { count = products.Count, products });
    }
}
