using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchMakeupApiProducts;
using FamkesMakeupCollection.Application.Abstractions.Services;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.MakeupApi;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// Searching products on Makeup API, through the dispatcher. A stub answers instead of Makeup API itself, which is never
/// called.
/// </summary>
public sealed class MakeupApiTests : IDisposable
{
    private const string ByHand = "You can still enter products by hand.";

    private const string Products = """
        [
          {
            "id": 1048, "brand": "colourpop", "name": " Lippie Pencil ", "price": "5.0", "currency": "CAD", "image_link": "https://gone.example.com/lippie.jpg",
            "category": "pencil", "product_type": "lip_liner", "tag_list": ["cruelty free", "Vegan", "Canadian"],
            "api_featured_image": "//s3.example.com/1048/data?1514072258", "product_colors": [{ "hex_value": "#B28378", "colour_name": "BFF Pencil" }]
          },
          { "id": 1, "brand": "l'oreal", "name": "Self Glow Blush", "category": null, "product_type": "blush", "tag_list": [] },
          { "id": 2, "brand": "e.l.f.", "name": "Baked Blush", "category": "powder", "product_type": "blush", "tag_list": [] },
          { "id": 3, "brand": "e.l.f.", "name": "BAKED BLUSH", "category": "cream", "product_type": "blush", "tag_list": [] },
          { "id": 4, "brand": "clinique", "name": "", "category": null, "product_type": "blush", "tag_list": [] },
          { "id": 5, "brand": null, "name": "Stay-Matte Crème Quad", "category": null, "product_type": "eyeshadow", "tag_list": [] }
        ]
        """;

    private readonly StubMakeupApi _makeupApi = new();
    private readonly List<ServiceProvider> _services = [];

    private IUseCaseDispatcher Dispatcher => field ??= CreateDispatcher();

    private IUseCaseDispatcher CreateDispatcher(params (string Key, string? Value)[] settings)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMakeupCollectionApplicationServices();
        services.AddMakeupApiServices(new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(s => new KeyValuePair<string, string?>(s.Key, s.Value)))
            .Build());
        services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => _makeupApi));
        _services.Add(services.BuildServiceProvider());
        return _services[^1].GetRequiredService<IUseCaseDispatcher>();
    }

    public void Dispose() => _services.ForEach(s => s.Dispose());

    [Fact]
    public async Task What_is_known_about_a_product_is_filled_in()
    {
        _makeupApi.Reply(HttpStatusCode.OK, Products);

        (await SearchAsync(" lippie colourpop ")).Should().BeEquivalentTo(
        [
            new SearchMakeupApiProductsQueryReply
            {
                Name = "Lippie Pencil", Brand = "ColourPop", Category = ProductCategory.Lips, Type = "Lip liner", Labels = ["Cruelty-free", "Vegan"],
                ThumbnailUrl = "https://s3.example.com/1048/data?1514072258"
            }
        ]);
        _makeupApi.Requests.Should().Equal("https://makeup-api.herokuapp.com/api/v1/products.json");
    }

    [Theory]
    [InlineData("LOREAL", "Self Glow Blush")]
    [InlineData("l’oréal glow", "Self Glow Blush")]
    [InlineData("elf", "Baked Blush", "Self Glow Blush")] // The brand comes before a part of another word.
    [InlineData("blush", "Self Glow Blush", "Baked Blush")] // The type counts too, and what is in it twice is found once.
    [InlineData("shadow", "Stay-Matte Crème Quad")]
    [InlineData("matte creme", "Stay-Matte Crème Quad")]
    [InlineData("stay-matte", "Stay-Matte Crème Quad")]
    [InlineData("baked & blush", "Baked Blush")]
    [InlineData("baked lipstick")] // Not only one of the words.
    [InlineData("3600531143459")]
    public async Task Products_are_found_the_way_people_type_them(string search, params string[] expected)
    {
        _makeupApi.Reply(HttpStatusCode.OK, Products);

        (await SearchAsync(search)).Select(product => product.Name).Should().Equal(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("&")]
    public async Task Nothing_is_not_searched(string search)
    {
        (await SearchAsync(search)).Should().BeEmpty();

        _makeupApi.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task The_products_are_only_downloaded_once()
    {
        _makeupApi.Reply(HttpStatusCode.OK, Products);

        await SearchAsync("blush");
        await SearchAsync("lippie");

        _makeupApi.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task The_products_are_downloaded_again_after_a_while()
    {
        _makeupApi.Reply(HttpStatusCode.OK, Products);
        var dispatcher = CreateDispatcher(("MakeupApi:ProductsCacheDuration", "00:00:00.001"));

        await dispatcher.QueryAsync(new SearchMakeupApiProductsQuery { Search = "blush" });
        await Task.Delay(50);
        await dispatcher.QueryAsync(new SearchMakeupApiProductsQuery { Search = "blush" });

        _makeupApi.Requests.Should().HaveCount(2);
    }

    [Theory]
    [InlineData("https://beauty.example.com/makeup")]
    [InlineData("https://beauty.example.com/makeup/")]
    public async Task How_it_is_asked_can_be_set(string baseUrl)
    {
        _makeupApi.Reply(HttpStatusCode.OK, Products);

        var products = await CreateDispatcher(("MakeupApi:BaseUrl", baseUrl), ("MakeupApi:SearchLimit", "1"))
            .QueryAsync(new SearchMakeupApiProductsQuery { Search = "blush" });

        products.Should().ContainSingle();
        _makeupApi.Requests.Should().Equal("https://beauty.example.com/makeup/api/v1/products.json");
    }

    /// <summary>It can fail while it wakes up.</summary>
    [Fact]
    public async Task When_it_has_a_problem_it_is_asked_once_more()
    {
        _makeupApi.Reply(HttpStatusCode.OK, Products);
        _makeupApi.FirstStatus = HttpStatusCode.ServiceUnavailable;

        (await SearchAsync("lippie")).Should().ContainSingle();

        _makeupApi.Requests.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(500, 2, "Makeup API has a problem right now. Try again later.")]
    [InlineData(503, 2, "Makeup API has a problem right now. Try again later.")]
    [InlineData(404, 1, "Makeup API refused to answer (HTTP 404).")]
    public async Task When_it_refuses_the_reason_is_told_and_the_next_search_tries_again(int status, int requests, string expected)
    {
        _makeupApi.Reply((HttpStatusCode)status, "<html>Sorry</html>");

        await this.Awaiting(t => t.SearchAsync("lippie")).Should().ThrowAsync<CatalogUnavailableException>().WithMessage($"{expected} {ByHand}");
        _makeupApi.Requests.Should().HaveCount(requests);

        _makeupApi.Reply(HttpStatusCode.OK, Products);
        (await SearchAsync("lippie")).Should().ContainSingle();
    }

    [Theory]
    [InlineData("<html>Too busy</html>")]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("[]")]
    public async Task An_answer_that_can_not_be_read_is_a_problem_of_Makeup_API(string reply)
    {
        _makeupApi.Reply(HttpStatusCode.OK, reply);

        await this.Awaiting(t => t.SearchAsync("lippie")).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"Makeup API sent an answer that could not be read. Try again later. {ByHand}");
    }

    [Fact]
    public async Task Without_a_connection_it_is_unavailable()
    {
        _makeupApi.Failure = _ => new HttpRequestException("Connection refused");

        await this.Awaiting(t => t.SearchAsync("lippie")).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"Makeup API could not be reached. Try again later. {ByHand}");
    }

    [Fact]
    public async Task When_it_is_too_slow_it_is_unavailable()
    {
        _makeupApi.Reply(HttpStatusCode.OK, Products);
        _makeupApi.Delay = Timeout.InfiniteTimeSpan;

        await CreateDispatcher(("MakeupApi:DownloadTimeout", "00:00:00.020"))
            .Awaiting(d => d.QueryAsync(new SearchMakeupApiProductsQuery { Search = "lippie" })).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"Makeup API took too long to answer. Try again later. {ByHand}");
    }

    [Fact]
    public async Task A_browser_that_goes_away_is_not_a_problem_of_Makeup_API()
    {
        using var browser = new CancellationTokenSource();
        _makeupApi.Failure = cancellationToken =>
        {
            browser.Cancel();
            return new TaskCanceledException("The request was canceled.", null, cancellationToken);
        };

        await this.Awaiting(_ => Dispatcher.QueryAsync(new SearchMakeupApiProductsQuery { Search = "lippie" }, browser.Token))
            .Should().ThrowAsync<OperationCanceledException>();
    }

    private Task<IReadOnlyList<SearchMakeupApiProductsQueryReply>> SearchAsync(string search) =>
        Dispatcher.QueryAsync(new SearchMakeupApiProductsQuery { Search = search });

    private sealed class StubMakeupApi : HttpMessageHandler
    {
        private Func<HttpResponseMessage> _reply = () => new HttpResponseMessage(HttpStatusCode.NotFound);

        public List<string> Requests { get; } = [];

        /// <summary>What goes wrong while sending a request. Empty when nothing does.</summary>
        public Func<CancellationToken, Exception>? Failure { get; set; }

        /// <summary>How long it takes to answer. <see cref="Timeout.InfiniteTimeSpan"/> when it never does.</summary>
        public TimeSpan Delay { get; set; }

        /// <summary>What the first request gets instead of the reply. Empty when it gets the reply too.</summary>
        public HttpStatusCode? FirstStatus { get; set; }

        public void Reply(HttpStatusCode status, string content) =>
            _reply = () => new HttpResponseMessage(status) { Content = new StringContent(content, Encoding.UTF8, "application/json") };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!.AbsoluteUri);
            await Task.Delay(Delay, cancellationToken);
            if (Failure is { } failure)
                throw failure(cancellationToken);

            return FirstStatus is { } status && Requests.Count == 1 ? new HttpResponseMessage(status) : _reply();
        }
    }
}
