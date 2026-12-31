using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using FamkesMakeupCollection.Presentation.BlazorWasm.Services;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Tools;
using FamkesMakeupCollection.Presentation.Contracts.Collection;
using FamkesMakeupCollection.Presentation.Contracts.Products;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Which collection the pages show, and that everything they ask the server is about that one.</summary>
public sealed class OpenCollectionTests : IDisposable
{
    private const string Mine = "0b0f3a52-0000-0000-0000-000000000001";
    private const string Alices = "0b0f3a52-0000-0000-0000-000000000002";
    private const string Bobs = "0b0f3a52-0000-0000-0000-000000000003";

    private readonly RecordingServer _server = new();
    private readonly FakeNavigationManager _navigation = new();
    private readonly ServiceProvider _services;

    public OpenCollectionTests()
    {
        _services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(new HttpClient(_server) { BaseAddress = new Uri("http://localhost/") })
            .AddSingleton<NavigationManager>(_navigation)
            .AddMudBlazorSnackbar()
            .AddApiServices()
            .BuildServiceProvider();
    }

    public void Dispose() => _services.Dispose();

    private OpenCollection Collection => _services.GetRequiredService<OpenCollection>();

    private void LoadCollections() => Collection.SetAll(
    [
        new GetMyCollectionsResponse { Key = Mine, OwnerName = "Me", Role = CollectionRole.Owner },
        new GetMyCollectionsResponse { Key = Alices, OwnerName = "Alice", Role = CollectionRole.Viewer },
        new GetMyCollectionsResponse { Key = Bobs, OwnerName = "Bob", Role = CollectionRole.Editor }
    ]);

    [Theory]
    [InlineData("products", null, CollectionRole.Owner, true, true)]
    [InlineData("products?collection=", null, CollectionRole.Owner, true, true)]
    [InlineData($"products?collection={Mine}", null, CollectionRole.Owner, true, true)]
    [InlineData($"products?collection={Alices}", "Alice", CollectionRole.Viewer, false, false)]
    [InlineData($"products?collection={Bobs}", "Bob", CollectionRole.Editor, true, true)]
    [InlineData("products?collection=somebody-elses", null, null, false, false)]
    public void The_address_tells_which_collection_is_open(string address, string? ownerName, CollectionRole? role, bool canEdit, bool seesPrices)
    {
        LoadCollections();

        _navigation.NavigateTo(address);

        Collection.OwnerName.Should().Be(ownerName);
        Collection.Role.Should().Be(role);
        Collection.CanEdit.Should().Be(canEdit);
        Collection.SeesPricesAndNotes.Should().Be(seesPrices);
    }

    [Fact]
    public void Account_ids_are_the_same_in_upper_and_lower_case()
    {
        LoadCollections();

        _navigation.NavigateTo($"products?collection={Bobs.ToUpperInvariant()}");

        Collection.OwnerName.Should().Be("Bob");
    }

    [Fact]
    public void Until_it_is_known_what_the_user_may_do_with_it_they_can_do_nothing()
    {
        _navigation.NavigateTo($"products?collection={Bobs}");

        Collection.IsOwn.Should().BeFalse();
        Collection.Role.Should().BeNull();
        Collection.CanEdit.Should().BeFalse();
    }

    [Theory]
    [InlineData("wishlist", "")]
    [InlineData($"wishlist?collection={Bobs}", $"?collection={Bobs}")]
    public async Task Everything_that_is_read_and_added_is_about_the_open_collection(string address, string expected)
    {
        LoadCollections();
        _navigation.NavigateTo(address);

        await _services.GetRequiredService<ProductsApiService>().GetMyProductsAsync();
        await _services.GetRequiredService<ToolsApiService>().GetMyToolsAsync();
        await _services.GetRequiredService<ProductsApiService>().AddProductAsync(
            new AddProductRequest { Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips }, []);
        await _services.GetRequiredService<ToolsApiService>().AddToolAsync(new AddToolRequest { Name = "Angled blush brush" }, []);
        // Only the address matters here, not that the reply is empty.
        await this.Awaiting(t => t._services.GetRequiredService<CollectionApiService>().GetMyCollectionSummaryAsync()).Should().ThrowAsync<Exception>();

        _server.Requests.Should().Equal(
            $"GET /api/products{expected}", $"GET /api/tools{expected}",
            $"POST /api/products{expected}", $"POST /api/tools{expected}",
            $"GET /api/collection/summary{expected}");
    }

    private sealed class RecordingServer : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri!.PathAndQuery}");
            return Task.FromResult(request.Method == HttpMethod.Get
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(Array.Empty<object>()) }
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new AddItemResponse { Key = Guid.NewGuid() }) });
        }
    }

    private sealed class FakeNavigationManager : NavigationManager
    {
        public FakeNavigationManager() => Initialize("http://localhost/", "http://localhost/");

        protected override void NavigateToCore(string uri, NavigationOptions options) => Uri = ToAbsoluteUri(uri).ToString();
    }
}
