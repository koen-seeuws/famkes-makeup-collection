using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchCatalogProducts;
using FamkesMakeupCollection.Application.Abstractions.Services;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.OpenBeautyFacts;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// Searching products on Open Beauty Facts, through the dispatcher. A stub answers instead of Open Beauty Facts itself,
/// which is never called.
/// </summary>
public sealed class OpenBeautyFactsTests : IDisposable
{
    private const string ByHand = "You can still enter products by hand.";
    private const string NothingFound = """{ "count": 0, "products": [] }""";

    private readonly StubOpenBeautyFacts _openBeautyFacts = new();
    private readonly List<ServiceProvider> _services = [];

    private IUseCaseDispatcher Dispatcher => field ??= CreateDispatcher();

    private IUseCaseDispatcher CreateDispatcher(params (string Key, string? Value)[] settings)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMakeupCollectionApplicationServices();
        services.AddOpenBeautyFactsServices(new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(s => new KeyValuePair<string, string?>(s.Key, s.Value)))
            .Build());
        services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => _openBeautyFacts));
        _services.Add(services.BuildServiceProvider());
        return _services[^1].GetRequiredService<IUseCaseDispatcher>();
    }

    public void Dispose() => _services.ForEach(s => s.Dispose());

    [Fact]
    public async Task Words_are_searched_and_what_is_known_is_filled_in()
    {
        _openBeautyFacts.Reply(HttpStatusCode.OK, """
            {
              "count": 3,
              "products": [
                {
                  "code": "3600531143459", "product_name": " Lash Sensational ", "product_name_en": "Something else", "brands": "Maybelline, L'Oréal",
                  "categories_tags": ["en:eyes", "en:makeup", "en:eyes-makeup", "en:mascara", "nl:Beauty"], "labels_tags": ["en:no-gluten", "en:green-dot"],
                  "quantity": "9,5ml", "periods_after_opening": "6 M", "periods_after_opening_tags": ["en:6-months"],
                  "image_front_small_url": "https://images.example.com/small.jpg", "image_front_url": "https://images.example.com/large.jpg"
                },
                { "code": "30153219", "product_name": "", "brands": "Nameless" },
                { "code": "30146754", "product_name": "", "product_name_en": "Teddy Tint" }
              ]
            }
            """);

        var products = await SearchAsync(" lash & sensational ");

        products.Should().BeEquivalentTo(
        [
            new SearchCatalogProductsQueryReply
            {
                Barcode = "3600531143459", Name = "Lash Sensational", Brand = "Maybelline", Category = ProductCategory.Eyes, Type = "Mascara",
                Size = "9,5ml", Labels = ["Gluten-free"], PeriodAfterOpeningMonths = 6,
                PreviewUrl = "https://images.example.com/small.jpg", ThumbnailUrl = "https://images.example.com/large.jpg"
            },
            new SearchCatalogProductsQueryReply { Barcode = "30146754", Name = "Teddy Tint" }
        ], options => options.WithStrictOrdering());
        _openBeautyFacts.Requests.Should().ContainSingle().Which.Should()
            .StartWith("https://world.openbeautyfacts.org/cgi/search.pl?").And.Contain("&page_size=20&").And.EndWith("&search_terms=lash%20%26%20sensational");
        _openBeautyFacts.UserAgents.Should().Equal("MakeupCollectionApp/1.0");
    }

    [Fact]
    public async Task A_barcode_is_looked_up_instead()
    {
        _openBeautyFacts.Reply(HttpStatusCode.OK, """{ "code": "30166967", "status": 1, "product": { "code": "30166967", "product_name": "Sky High" } }""");

        var products = await SearchAsync(" 00301-66967 ");

        products.Should().BeEquivalentTo([new SearchCatalogProductsQueryReply { Barcode = "0030166967", Name = "Sky High" }], "it is written as asked for");
        _openBeautyFacts.Requests.Should().ContainSingle().Which.Should().StartWith("https://world.openbeautyfacts.org/api/v2/product/0030166967.json?fields=code,");
    }

    [Theory]
    [InlineData(404, """{ "code": "12345678", "status": 0, "status_verbose": "product not found" }""")]
    [InlineData(404, """{ "code": "12345678", "status": 0, "status_verbose": "product found with a different product type: food" }""")]
    [InlineData(200, """{ "code": "12345678", "status": 0, "status_verbose": "no code or invalid code" }""")]
    [InlineData(200, """{ "code": "12345678", "status": 1, "product": { "code": "12345678", "brands": "Nameless" } }""")]
    public async Task A_barcode_that_is_not_known_has_no_products(int status, string reply)
    {
        _openBeautyFacts.Reply((HttpStatusCode)status, reply);

        (await SearchAsync("12345678")).Should().BeEmpty();
    }

    [Fact]
    public async Task Words_that_match_nothing_have_no_products()
    {
        _openBeautyFacts.Reply(HttpStatusCode.OK, NothingFound);

        (await SearchAsync("velvet lipstick")).Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Nothing_is_not_searched(string search)
    {
        (await SearchAsync(search)).Should().BeEmpty();

        _openBeautyFacts.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("https://beauty.example.com/obf")]
    [InlineData("https://beauty.example.com/obf/")]
    public async Task How_it_is_asked_can_be_set(string baseUrl)
    {
        _openBeautyFacts.Reply(HttpStatusCode.OK, NothingFound);

        await CreateDispatcher(("OpenBeautyFacts:BaseUrl", baseUrl), ("OpenBeautyFacts:UserAgent", "Mine/2.0 (me@example.com)"), ("OpenBeautyFacts:SearchLimit", "5"))
            .QueryAsync(new SearchCatalogProductsQuery { Search = "lipstick" });

        _openBeautyFacts.Requests.Should().ContainSingle().Which.Should().StartWith("https://beauty.example.com/obf/cgi/search.pl?").And.Contain("&page_size=5&");
        _openBeautyFacts.UserAgents.Should().Equal("Mine/2.0 (me@example.com)");
    }

    [Theory]
    [InlineData(429, "Open Beauty Facts is receiving too many requests right now. Try again in a minute.")]
    [InlineData(500, "Open Beauty Facts has a problem right now. Try again later.")]
    [InlineData(503, "Open Beauty Facts has a problem right now. Try again later.")]
    [InlineData(403, "Open Beauty Facts refused to answer (HTTP 403).")]
    [InlineData(404, "Open Beauty Facts refused to answer (HTTP 404).")]
    public async Task When_it_refuses_the_reason_is_told(int status, string expected)
    {
        _openBeautyFacts.Reply((HttpStatusCode)status, "<html>Sorry</html>");

        await this.Awaiting(t => t.SearchAsync("lipstick")).Should().ThrowAsync<CatalogUnavailableException>().WithMessage($"{expected} {ByHand}");
    }

    [Theory]
    [InlineData("lipstick", "<html>Too busy</html>")]
    [InlineData("lipstick", "")]
    [InlineData("lipstick", "{}")]
    [InlineData("12345678", "<html>Too busy</html>")]
    public async Task An_answer_that_can_not_be_read_is_a_problem_of_Open_Beauty_Facts(string search, string reply)
    {
        _openBeautyFacts.Reply(HttpStatusCode.OK, reply);

        await this.Awaiting(t => t.SearchAsync(search)).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"Open Beauty Facts sent an answer that could not be read. Try again later. {ByHand}");
    }

    [Fact]
    public async Task Without_a_connection_it_is_unavailable()
    {
        _openBeautyFacts.Failure = _ => new HttpRequestException("Connection refused");

        await this.Awaiting(t => t.SearchAsync("lipstick")).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"Open Beauty Facts could not be reached. Try again later. {ByHand}");
    }

    /// <summary>Searches can take a lot longer than lookups, so each has a time limit of its own.</summary>
    [Theory]
    [InlineData("lipstick", "OpenBeautyFacts:SearchTimeout", "OpenBeautyFacts:LookupTimeout")]
    [InlineData("12345678", "OpenBeautyFacts:LookupTimeout", "OpenBeautyFacts:SearchTimeout")]
    public async Task When_it_is_too_slow_it_is_unavailable(string search, string ownLimit, string otherLimit)
    {
        _openBeautyFacts.Reply(HttpStatusCode.OK, NothingFound);

        // Never answers, instead of just late: on a busy computer a late answer can still come before the time limit goes off.
        _openBeautyFacts.Delay = Timeout.InfiniteTimeSpan;
        await CreateDispatcher((ownLimit, "00:00:00.020"))
            .Awaiting(d => d.QueryAsync(new SearchCatalogProductsQuery { Search = search })).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"Open Beauty Facts took too long to answer. Try again later. {ByHand}");

        _openBeautyFacts.Delay = TimeSpan.FromMilliseconds(300);
        (await CreateDispatcher((otherLimit, "00:00:00.020")).QueryAsync(new SearchCatalogProductsQuery { Search = search })).Should().BeEmpty();
    }

    [Fact]
    public async Task A_browser_that_goes_away_is_not_a_problem_of_Open_Beauty_Facts()
    {
        using var browser = new CancellationTokenSource();
        _openBeautyFacts.Failure = cancellationToken =>
        {
            browser.Cancel();
            return new TaskCanceledException("The request was canceled.", null, cancellationToken);
        };

        await this.Awaiting(_ => Dispatcher.QueryAsync(new SearchCatalogProductsQuery { Search = "lipstick" }, browser.Token))
            .Should().ThrowAsync<OperationCanceledException>();
    }

    private Task<IReadOnlyList<SearchCatalogProductsQueryReply>> SearchAsync(string search) =>
        Dispatcher.QueryAsync(new SearchCatalogProductsQuery { Search = search });

    private sealed class StubOpenBeautyFacts : HttpMessageHandler
    {
        private Func<HttpResponseMessage> _reply = () => new HttpResponseMessage(HttpStatusCode.NotFound);

        public List<string> Requests { get; } = [];
        public List<string> UserAgents { get; } = [];

        /// <summary>What goes wrong while sending a request. Empty when nothing does.</summary>
        public Func<CancellationToken, Exception>? Failure { get; set; }

        /// <summary>How long it takes to answer. <see cref="Timeout.InfiniteTimeSpan"/> when it never does.</summary>
        public TimeSpan Delay { get; set; }

        public void Reply(HttpStatusCode status, string content) =>
            _reply = () => new HttpResponseMessage(status) { Content = new StringContent(content, Encoding.UTF8, "application/json") };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!.AbsoluteUri);
            UserAgents.Add(request.Headers.UserAgent.ToString());
            await Task.Delay(Delay, cancellationToken);
            return Failure is { } failure ? throw failure(cancellationToken) : _reply();
        }
    }
}
