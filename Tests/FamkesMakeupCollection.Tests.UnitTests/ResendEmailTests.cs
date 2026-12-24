using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;
using FamkesMakeupCollection.Infrastructure.Resend;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>What is sent to Resend, and what becomes of its replies.</summary>
public sealed class ResendEmailTests
{
    private static readonly EmailDto Email = new()
    {
        To = "alice@example.com", Subject = "Hello", Text = "Hello Alice", Html = "<p>Hello Alice</p>"
    };

    [Fact]
    public async Task An_email_is_sent_from_the_configured_sender()
    {
        var resend = new StubResend(HttpStatusCode.OK, """{ "id": "49a3999c-0ce1-4ea6-ab68-afcd6dc2e794" }""");

        await Service(resend).SendAsync(Email);

        resend.Uri.Should().Be("https://api.resend.com/emails");
        resend.Authorization.Should().Be("Bearer secret-key");
        var body = JsonDocument.Parse(resend.Body!).RootElement;
        body.GetProperty("from").GetString().Should().Be("Famke's Makeup Collection <makeup@example.com>");
        body.GetProperty("to").ToString().Should().Contain("alice@example.com");
        body.GetProperty("subject").GetString().Should().Be("Hello");
        body.GetProperty("text").GetString().Should().Be("Hello Alice");
        body.GetProperty("html").GetString().Should().Be("<p>Hello Alice</p>");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "missing_api_key", "*Check Resend:ApiKey.")]
    [InlineData(HttpStatusCode.Forbidden, "invalid_api_key", "*Check Resend:ApiKey.")]
    [InlineData(HttpStatusCode.TooManyRequests, "rate_limit_exceeded", "*too many requests*")]
    [InlineData(HttpStatusCode.TooManyRequests, "daily_quota_exceeded", "*its limit is reached.")]
    [InlineData(HttpStatusCode.Forbidden, "validation_error", "*The example.com domain is not verified.")]
    [InlineData(HttpStatusCode.InternalServerError, "application_error", "Resend could not send the email*")]
    public async Task A_refused_email_is_reported_with_the_reason(HttpStatusCode status, string name, string expectedMessage)
    {
        var resend = new StubResend(status, $$"""
            { "statusCode": {{(int)status}}, "name": "{{name}}", "message": "The example.com domain is not verified." }
            """);

        await Service(resend).Awaiting(s => s.SendAsync(Email))
            .Should().ThrowAsync<EmailUnavailableException>().WithMessage(expectedMessage);
    }

    [Fact]
    public async Task Not_reaching_resend_is_reported()
    {
        await Service(new StubResend(new HttpRequestException("No route to host"))).Awaiting(s => s.SendAsync(Email))
            .Should().ThrowAsync<EmailUnavailableException>().WithMessage("Resend could not be reached*");

        await Service(new StubResend(new TaskCanceledException("Timeout"))).Awaiting(s => s.SendAsync(Email))
            .Should().ThrowAsync<EmailUnavailableException>().WithMessage("Resend took too long*");
    }

    [Theory]
    [InlineData("", "makeup@example.com")]
    [InlineData("secret-key", "")]
    public async Task Nothing_is_sent_until_it_is_set_up(string apiKey, string from)
    {
        var resend = new StubResend(HttpStatusCode.OK, "{}");
        var service = Service(resend, apiKey, from);

        service.IsConfigured.Should().BeFalse();
        await service.Awaiting(s => s.SendAsync(Email))
            .Should().ThrowAsync<EmailUnavailableException>().WithMessage("*Resend:ApiKey and Resend:From*");
        resend.Uri.Should().BeNull();
    }

    private static IEmailService Service(StubResend resend, string apiKey = "secret-key",
        string from = "Famke's Makeup Collection <makeup@example.com>")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Resend:ApiKey"] = apiKey, ["Resend:From"] = from })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => resend));
        services.AddResendServices(configuration);
        return services.BuildServiceProvider().GetRequiredService<IEmailService>();
    }

    private sealed class StubResend(HttpStatusCode status, string reply) : HttpMessageHandler
    {
        private readonly Exception? _failure;

        public StubResend(Exception failure) : this(default, string.Empty) => _failure = failure;

        public string? Uri { get; private set; }
        public string? Authorization { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uri = request.RequestUri!.ToString();
            Authorization = request.Headers.Authorization?.ToString();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            if (_failure is not null)
                throw _failure;

            return new HttpResponseMessage(status) { Content = new StringContent(reply, Encoding.UTF8, "application/json") };
        }
    }
}
