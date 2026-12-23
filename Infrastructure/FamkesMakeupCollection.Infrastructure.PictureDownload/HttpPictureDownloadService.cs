using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

namespace FamkesMakeupCollection.Infrastructure.PictureDownload;

internal sealed class HttpPictureDownloadService : IPictureDownloadService
{
    /// <summary>For everything together, so a website that sends a picture very slowly doesn't keep the server busy.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private readonly HttpClient _http;
    private readonly ILogger<HttpPictureDownloadService> _logger;

    public HttpPictureDownloadService(HttpClient http, ILogger<HttpPictureDownloadService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<byte[]> DownloadAsync(Uri url, int maxBytes, CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength > maxBytes)
                throw TooLarge(maxBytes);

            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            var content = await ReadAsync(stream, maxBytes, timeout.Token);
            _logger.LogDebug("Downloaded a picture of {Bytes} bytes from {Host}.", content.Length, url.Host);
            return content;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException
                                   || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // Mostly a mistake in the URL. Only its host is logged, as the rest can hold a secret.
            _logger.LogInformation("No picture could be downloaded from {Host}: {Reason}", url.Host, ex.Message);

            // The same message whatever the reason, so it doesn't tell what is on the server's own network.
            throw new PictureDownloadException(
                "That picture could not be downloaded. Check the URL, or save the picture on your device and add it from there.", ex);
        }
    }

    /// <summary>Reads everything, unless it is too much: not every website says beforehand how much it will send.</summary>
    private static async Task<byte[]> ReadAsync(Stream stream, int maxBytes, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (content.Length + read > maxBytes)
                throw TooLarge(maxBytes);
            content.Write(buffer, 0, read);
        }

        return content.ToArray();
    }

    private static PictureDownloadException TooLarge(int maxBytes) =>
        new($"That picture is larger than {maxBytes / 1024 / 1024} MB.");
}
