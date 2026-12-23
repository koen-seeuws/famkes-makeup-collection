using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Internal;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.SubmitProductBarcode;
using FamkesMakeupCollection.Application.Abstractions.Queries.FindProductByBarcode;
using FamkesMakeupCollection.Application.Abstractions.Services;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.InciApi;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// Looking up and suggesting products on INCI API, through the dispatcher. A stub answers instead of INCI API itself, which
/// is never called.
/// </summary>
public sealed class InciApiTests : IDisposable
{
    private const string Key = "inci-test-key-4f1d";
    private const string Barcode = "3614273955539";
    private const string ByHand = "You can still enter products by hand.";

    private readonly StubInciApi _inciApi = new();
    private readonly CacheClock _clock = new();
    private readonly RecordedLogs _logs = new();
    private readonly List<ServiceProvider> _services = [];

    private IUseCaseDispatcher Dispatcher => field ??= CreateDispatcher(("InciApi:ApiKey", Key));

    private IUseCaseDispatcher CreateDispatcher(params (string Key, string? Value)[] settings)
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_logs));
        services.AddMakeupCollectionApplicationServices();
        services.AddInciApiServices(new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(s => new KeyValuePair<string, string?>(s.Key, s.Value)))
            .Build());
        services.Configure<MemoryCacheOptions>(options => options.Clock = _clock);
        services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => _inciApi));
        _services.Add(services.BuildServiceProvider());
        return _services[^1].GetRequiredService<IUseCaseDispatcher>();
    }

    public void Dispose()
    {
        _services.ForEach(s => s.Dispose());
        // Whatever a test does, the key stays out of the log.
        _logs.Entries.Should().NotContain(entry => entry.Message.Contains(Key));
    }

    // ---- Looking up ----

    [Fact]
    public async Task A_product_is_looked_up_with_the_key_and_what_is_known_is_filled_in()
    {
        _inciApi.Reply(HttpStatusCode.OK, """
            {
              "product": {
                "barcode": "3614273955539", "name": " Velvet Lipstick ", "brand": "Rose Atelier",
                "category": ["Cosmetics", "Makeup", "Lips", "Lipstick"], "vertical": "makeup",
                "labels": ["Vegan", "Cruelty-free"],
                "ingredients": [{ "name": "Ricinus communis seed oil" }],
                "details": { "periodAfterOpening": "18M", "spf": "15" },
                "imageUrls": ["https://images.example.com/front.jpg", "https://images.example.com/back.jpg"]
              }
            }
            """);

        var product = await FindAsync(" 3 614273-95553 9 ");

        product.Should().BeEquivalentTo(new FindProductByBarcodeQueryReply
        {
            Barcode = Barcode, Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Type = "Lipstick",
            Labels = ["Vegan", "Cruelty-free", "SPF 15"], PeriodAfterOpeningMonths = 18, ThumbnailUrl = "https://images.example.com/front.jpg"
        });
        _inciApi.Requests.Should().Equal($"GET https://inciapi.com/v1/products/{Barcode}");
        _inciApi.Keys.Should().Equal(Key);
    }

    [Theory]
    [InlineData("https://inci.example.com/v2")]
    [InlineData("https://inci.example.com/v2/")]
    [InlineData("https://inci.example.com/v2//")]
    public async Task Another_address_can_be_set_with_or_without_a_slash(string baseUrl)
    {
        await CreateDispatcher(("InciApi:ApiKey", $" {Key}\n"), ("InciApi:BaseUrl", baseUrl))
            .QueryAsync(new FindProductByBarcodeQuery { Barcode = Barcode });

        _inciApi.Requests.Should().Equal($"GET https://inci.example.com/v2/products/{Barcode}");
        _inciApi.Keys.Should().Equal([Key], "a line break pasted along with it is not part of the key");
    }

    [Theory]
    [InlineData("""{ "code": "product_not_found", "message": "No such product." }""")]
    [InlineData("""{ "code": "inci_data_unavailable" }""")]
    [InlineData("""{ "code": "invalid_barcode", "message": "Not a barcode." }""")]
    [InlineData("<html>Not found</html>")]
    [InlineData("")]
    public async Task A_barcode_that_is_not_known_has_no_product(string reply)
    {
        _inciApi.Reply(HttpStatusCode.NotFound, reply);

        (await FindAsync()).Should().BeNull();
    }

    [Theory]
    [InlineData("""{ "message": "Unknown barcode type" }""", "INCI API does not accept this barcode: Unknown barcode type")]
    [InlineData("""{ "message": ["Too short.", "Digits only."] }""", "INCI API does not accept this barcode: Too short. Digits only.")]
    [InlineData("oops", "INCI API does not accept this barcode.")]
    public async Task A_barcode_it_does_not_accept_is_an_invalid_one(string reply, string expected)
    {
        _inciApi.Reply(HttpStatusCode.BadRequest, reply);

        await this.Awaiting(t => t.FindAsync()).Should().ThrowAsync<ArgumentException>().WithMessage(expected);
    }

    [Fact]
    public async Task Something_else_than_a_barcode_is_not_looked_up()
    {
        await this.Awaiting(t => t.FindAsync("Velvet Lipstick")).Should().ThrowAsync<ArgumentException>();

        _inciApi.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData(401, "invalid_api_key", "INCI API refused the key. Check InciApi:ApiKey.")]
    [InlineData(403, "subscription_inactive", "The INCI API subscription does not allow this. Check the account on inciapi.com.")]
    [InlineData(402, "payment_required", "This month's lookups on INCI API are used up.")]
    [InlineData(429, "quota_exhausted", "This month's lookups on INCI API are used up.")]
    [InlineData(429, "quota_and_credits_exhausted", "This month's lookups on INCI API are used up.")]
    [InlineData(429, "ip_rate_limit_exceeded", "INCI API is receiving too many requests right now. Try again in a moment.")]
    [InlineData(418, "teapot", "INCI API could not look up the barcode (HTTP 418).")]
    [InlineData(302, null, "INCI API could not look up the barcode (HTTP 302).")]
    [InlineData(500, "internal_error", "INCI API has a problem right now. Try again later.")]
    [InlineData(503, null, "INCI API has a problem right now. Try again later.")]
    public async Task When_it_refuses_the_reason_is_told_and_logged(int status, string? code, string expected)
    {
        // What it says could repeat what was sent.
        _inciApi.Reply((HttpStatusCode)status, JsonSerializer.Serialize(new { code, message = $"Refused with key {Key}." }));

        var refusal = await this.Awaiting(t => t.FindAsync()).Should().ThrowAsync<CatalogUnavailableException>();

        refusal.WithMessage($"{expected} {ByHand}");
        refusal.Which.ToString().Should().NotContain(Key);
        _logs.Entries.Should().ContainSingle(e => e.Level == LogLevel.Warning).Which.Message.Should().Contain($"replied {status}")
            .And.Contain(code ?? "(null)").And.NotContain("Refused");
    }

    [Fact]
    public async Task A_wrong_address_is_not_an_unknown_barcode()
    {
        _inciApi.Reply(HttpStatusCode.NotFound, """{ "code": "route_not_found", "message": "Cannot GET /v2/products" }""");

        await this.Awaiting(t => t.FindAsync()).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"INCI API could not look up the barcode (HTTP 404). {ByHand}");
    }

    [Fact]
    public async Task The_log_tells_that_the_address_is_wrong()
    {
        _inciApi.Reply(HttpStatusCode.NotFound, """{ "code": "route_not_found" }""");

        await this.Awaiting(t => t.FindAsync()).Should().ThrowAsync<CatalogUnavailableException>();

        _logs.Entries.Should().ContainSingle(e => e.Level == LogLevel.Warning).Which.Message.Should().Contain("route_not_found");
    }

    [Theory]
    [InlineData(0, "in 1 second")]
    [InlineData(1, "in 1 second")]
    [InlineData(2, "in 2 seconds")]
    [InlineData(30, "in 30 seconds")]
    [InlineData(90, "in 90 seconds")]
    [InlineData(91, "in 2 minutes")]
    [InlineData(5400, "in 90 minutes")]
    [InlineData(5401, "later")]
    public async Task When_it_is_too_busy_it_tells_how_long_to_wait(int seconds, string expected)
    {
        _inciApi.Reply(HttpStatusCode.TooManyRequests, """{ "code": "rate_limit_exceeded" }""", ("Retry-After", $"{seconds}"));

        await this.Awaiting(t => t.FindAsync()).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"INCI API is receiving too many requests right now. Try again {expected}. {ByHand}");
    }

    [Fact]
    public async Task Without_a_connection_it_is_unavailable()
    {
        _inciApi.Failure = _ => new HttpRequestException("Connection refused");

        await this.Awaiting(t => t.FindAsync()).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"INCI API could not be reached. Try again later. {ByHand}");
    }

    [Fact]
    public async Task When_it_is_too_slow_it_is_unavailable()
    {
        // How HttpClient reports its own time limit.
        _inciApi.Failure = _ => new TaskCanceledException("The request was canceled.", new TimeoutException());

        await this.Awaiting(t => t.FindAsync()).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"INCI API took too long to look up the barcode. Try again later. {ByHand}");
    }

    [Fact]
    public async Task A_browser_that_goes_away_is_not_a_problem_of_INCI_API()
    {
        using var browser = new CancellationTokenSource();
        _inciApi.Failure = cancellationToken =>
        {
            browser.Cancel();
            return new TaskCanceledException("The request was canceled.", null, cancellationToken);
        };

        await this.Awaiting(_ => Dispatcher.QueryAsync(new FindProductByBarcodeQuery { Barcode = Barcode }, browser.Token))
            .Should().ThrowAsync<OperationCanceledException>();
    }

    [Theory]
    [InlineData("<html>Welcome</html>")]
    [InlineData("""{ "product": """)]
    [InlineData("")]
    public async Task An_answer_that_is_not_JSON_is_a_problem_of_INCI_API(string reply)
    {
        _inciApi.Reply(HttpStatusCode.OK, reply);

        await this.Awaiting(t => t.FindAsync()).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"INCI API sent an answer that could not be read. Try again later. {ByHand}");
    }

    [Fact]
    public async Task An_answer_in_an_unknown_character_set_is_a_problem_of_INCI_API()
    {
        _inciApi.Reply(HttpStatusCode.OK, "{}", ("Content-Type", "application/json; charset=nonsense"));

        await this.Awaiting(t => t.FindAsync()).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"INCI API sent an answer that could not be read. Try again later. {ByHand}");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Without_a_key_nothing_is_asked(string? key)
    {
        var dispatcher = CreateDispatcher(("InciApi:ApiKey", key));
        var expected = $"INCI API is not set up yet. Configure InciApi:ApiKey to use it. {ByHand}";

        await dispatcher.Awaiting(d => d.QueryAsync(new FindProductByBarcodeQuery { Barcode = Barcode }))
            .Should().ThrowAsync<CatalogUnavailableException>().WithMessage(expected);
        await dispatcher.Awaiting(d => d.SendAsync(Suggestion)).Should().ThrowAsync<CatalogUnavailableException>().WithMessage(expected);

        _inciApi.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("100", true)]
    [InlineData("101", false)]
    [InlineData("many", false)]
    [InlineData(null, false)]
    public async Task The_log_warns_when_few_lookups_are_left(string? remaining, bool isWarned)
    {
        _inciApi.Reply(HttpStatusCode.OK, Lipstick, remaining is null ? [] : [("X-RateLimit-Remaining", remaining)]);

        await FindAsync();

        _logs.Entries.Where(e => e.Level == LogLevel.Warning).Select(e => e.Message.Trim())
            .Should().Equal(isWarned ? [$"Only {remaining} lookups on INCI API are left this month."] : []);
    }

    // ---- Remembering ----

    [Fact]
    public async Task A_product_is_remembered_for_30_days()
    {
        _inciApi.Reply(HttpStatusCode.OK, Lipstick);

        var first = await FindAsync();
        _clock.UtcNow += TimeSpan.FromDays(30) - TimeSpan.FromMinutes(1);
        (await FindAsync("3-614273-955539")).Should().Be(first);
        _inciApi.Requests.Should().ContainSingle();

        _clock.UtcNow += TimeSpan.FromMinutes(1);
        await FindAsync();
        _inciApi.Requests.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, """{ "code": "product_not_found" }""")]
    [InlineData(HttpStatusCode.OK, """{ "product": { "barcode": "3614273955539", "brand": "Rose Atelier" } }""")]
    public async Task A_barcode_that_is_not_known_is_only_remembered_for_10_minutes(HttpStatusCode status, string reply)
    {
        _inciApi.Reply(status, reply);

        (await FindAsync()).Should().BeNull();
        _clock.UtcNow += TimeSpan.FromMinutes(9);
        (await FindAsync()).Should().BeNull();
        _inciApi.Requests.Should().ContainSingle();

        _inciApi.Reply(HttpStatusCode.OK, Lipstick);
        _clock.UtcNow += TimeSpan.FromMinutes(1);
        (await FindAsync())!.Name.Should().Be("Velvet Lipstick");
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task What_went_wrong_is_not_remembered(HttpStatusCode status)
    {
        _inciApi.Reply(status, "{}");
        await this.Awaiting(t => t.FindAsync()).Should().ThrowAsync<Exception>();

        _inciApi.Reply(HttpStatusCode.OK, Lipstick);

        (await FindAsync())!.Name.Should().Be("Velvet Lipstick");
    }

    [Fact]
    public async Task Every_barcode_is_looked_up_by_itself()
    {
        _inciApi.Reply(HttpStatusCode.OK, Lipstick);

        await FindAsync();
        (await FindAsync("12345678"))!.Barcode.Should().Be("12345678");

        _inciApi.Requests.Should().HaveCount(2);
    }

    // ---- Suggesting ----

    [Fact]
    public async Task A_product_is_suggested_with_only_what_INCI_API_takes()
    {
        _inciApi.Reply(HttpStatusCode.Accepted, """{ "status": "pending" }""");

        await Dispatcher.SendAsync(new SubmitProductBarcodeCommand { Barcode = " 3 614273 955539 ", Name = " Velvet Lipstick ", Brand = " Rose Atelier " });

        _inciApi.Requests.Should().Equal("POST https://inciapi.com/v1/products/submit");
        _inciApi.Keys.Should().Equal(Key);
        JsonSerializer.Deserialize<Dictionary<string, string>>(_inciApi.Bodies.Single()).Should().Equal(new Dictionary<string, string>
        {
            ["barcode"] = Barcode, ["name"] = "Velvet Lipstick", ["brand"] = "Rose Atelier"
        });
    }

    [Theory]
    [InlineData(400, """{ "message": ["name is too short", "brand is unknown"] }""", "INCI API could not take the suggestion: name is too short brand is unknown.")]
    [InlineData(409, """{ "message": "It is already suggested." }""", "INCI API could not take the suggestion: It is already suggested.")]
    [InlineData(422, """{ "message": "Not cosmetics" }""", "INCI API could not take the suggestion: Not cosmetics.")]
    [InlineData(422, "oops", "INCI API could not take the suggestion (HTTP 422).")]
    [InlineData(404, "{}", "INCI API could not take the suggestion (HTTP 404).")]
    [InlineData(401, "{}", "INCI API refused the key. Check InciApi:ApiKey.")]
    [InlineData(429, """{ "code": "quota_exhausted" }""", "This month's lookups on INCI API are used up.")]
    [InlineData(500, "{}", "INCI API has a problem right now. Try again later.")]
    public async Task A_suggestion_can_be_refused(int status, string reply, string expected)
    {
        _inciApi.Reply((HttpStatusCode)status, reply);

        await this.Awaiting(t => t.Dispatcher.SendAsync(Suggestion)).Should()
            .ThrowAsync<CatalogUnavailableException>().WithMessage($"{expected} {ByHand}");
    }

    [Fact]
    public async Task A_suggestion_that_takes_too_long_is_told()
    {
        _inciApi.Failure = _ => new TaskCanceledException();

        await this.Awaiting(t => t.Dispatcher.SendAsync(Suggestion)).Should().ThrowAsync<CatalogUnavailableException>()
            .WithMessage($"INCI API took too long to take the suggestion. Try again later. {ByHand}");
    }

    [Theory]
    [InlineData("", "Velvet Lipstick", "Rose Atelier", "Enter a barcode.")]
    [InlineData("1234", "Velvet Lipstick", "Rose Atelier", "This is not a barcode. Enter the 8 to 14 digits under the stripes.")]
    [InlineData(Barcode, " ", "Rose Atelier", "Name is required.")]
    [InlineData(Barcode, "Velvet Lipstick", "", "Brand is required.")]
    public async Task An_incomplete_suggestion_is_not_sent(string barcode, string name, string brand, string expected)
    {
        var refusal = await this.Awaiting(t => t.Dispatcher.SendAsync(new SubmitProductBarcodeCommand { Barcode = barcode, Name = name, Brand = brand }))
            .Should().ThrowAsync<CommandValidationException>();

        refusal.Which.Errors.Should().Equal(expected);
        _inciApi.Requests.Should().BeEmpty();
    }

    // ---- Helpers ----

    private const string Lipstick = """{ "product": { "name": "Velvet Lipstick", "brand": "Rose Atelier" } }""";

    private static SubmitProductBarcodeCommand Suggestion => new() { Barcode = Barcode, Name = "Velvet Lipstick", Brand = "Rose Atelier" };

    private Task<FindProductByBarcodeQueryReply?> FindAsync(string barcode = Barcode) =>
        Dispatcher.QueryAsync(new FindProductByBarcodeQuery { Barcode = barcode });

    private sealed class StubInciApi : HttpMessageHandler
    {
        private Func<HttpResponseMessage> _reply = () => new HttpResponseMessage(HttpStatusCode.NotFound);

        public List<string> Requests { get; } = [];
        public List<string> Keys { get; } = [];
        public List<string> Bodies { get; } = [];

        /// <summary>What goes wrong while sending a request. Empty when nothing does.</summary>
        public Func<CancellationToken, Exception>? Failure { get; set; }

        public void Reply(HttpStatusCode status, string content, params (string Name, string Value)[] headers) => _reply = () =>
        {
            var response = new HttpResponseMessage(status) { Content = new StringContent(content, Encoding.UTF8, "application/json") };
            foreach (var (name, value) in headers)
            {
                if (name == "Content-Type")
                    response.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(value);
                else
                    response.Headers.Add(name, value);
            }
            return response;
        };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri}");
            Keys.AddRange(request.Headers.GetValues("X-API-Key"));
            if (request.Content is { } content)
                Bodies.Add(await content.ReadAsStringAsync(cancellationToken));

            return Failure is { } failure ? throw failure(cancellationToken) : _reply();
        }
    }

    private sealed class CacheClock : ISystemClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
    }
}
