using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FamkesMakeupCollection.Tests.Playwright.Fakes;

/// <summary>Stands in for Makeup API: gives the app all products of <see cref="FakeMakeupApi"/>.</summary>
public sealed class FakeMakeupApiServer : IAsyncDisposable
{
    private readonly WebApplication _server;

    public FakeMakeupApiServer()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _server = builder.Build();

        _server.MapGet("/api/v1/products.json", () => Results.Json(FakeMakeupApi.Products));
    }

    /// <summary>What the app is told Makeup API's address is.</summary>
    public string Url => _server.Urls.Single();

    public Task StartAsync() => _server.StartAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();
}
