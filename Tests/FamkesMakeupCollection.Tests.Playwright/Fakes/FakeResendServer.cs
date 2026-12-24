using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Fakes;

/// <summary>Stands in for Resend: keeps the emails the app sends, instead of delivering them.</summary>
public sealed partial class FakeResendServer : IAsyncDisposable
{
    /// <summary>Emails to addresses that start with this are refused.</summary>
    public const string RefusedRecipient = "refused.";

    private readonly WebApplication _server;
    private readonly ConcurrentQueue<SentEmail> _emails = new();

    public FakeResendServer()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _server = builder.Build();

        _server.MapPost("/emails", ReceiveAsync);
    }

    public string BaseUrl => _server.Urls.Single();

    public Task StartAsync() => _server.StartAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    /// <summary>All emails to this address until now, oldest first.</summary>
    public IReadOnlyList<SentEmail> EmailsTo(string address) =>
        _emails.Where(e => string.Equals(e.To, address, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>The first email to this address, which may still have to arrive.</summary>
    public async Task<SentEmail> WaitForEmailToAsync(string address)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < TestEnvironment.Timeout)
        {
            if (EmailsTo(address) is [var email, ..])
                return email;
            await Task.Delay(50);
        }

        throw new TimeoutException($"No email to {address} arrived.");
    }

    private async Task<IResult> ReceiveAsync(HttpRequest request)
    {
        using var body = await JsonDocument.ParseAsync(request.Body);
        var email = body.RootElement;

        // One address, or a list of them.
        var to = email.GetProperty("to") is { ValueKind: JsonValueKind.Array } list ? list[0].GetString()! : email.GetProperty("to").GetString()!;
        if (to.StartsWith(RefusedRecipient))
            return Results.Json(new { statusCode = 403, name = "validation_error", message = "The example.com domain is not verified." },
                statusCode: StatusCodes.Status403Forbidden);

        _emails.Enqueue(new SentEmail(to, email.GetProperty("subject").GetString()!, email.GetProperty("text").GetString()!));
        return Results.Json(new { id = Guid.NewGuid() });
    }

    [GeneratedRegex(@"https?://[^/\s]+(/account/\S+)")]
    internal static partial Regex AccountLink();
}

public sealed record SentEmail(string To, string Subject, string Text)
{
    /// <summary>Without the address: the server links to an IP address, and the browser uses "localhost".</summary>
    public string LinkPath => FakeResendServer.AccountLink().Match(Text).Groups[1].Value;
}
