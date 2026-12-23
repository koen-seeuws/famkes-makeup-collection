using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.DownloadPicture;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business.QueryHandlers.DownloadPicture;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.PictureDownload;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Getting a picture from a URL: only pictures, not too large, and only from the public internet.</summary>
public class PictureDownloadTests
{
    private const string Url = "https://example.com/box.jpg";

    [Fact]
    public async Task The_picture_at_a_url_is_downloaded()
    {
        var picture = await QueryAsync($" {Url} ", new StubHandler(() => Reply(PictureSamples.Png)));

        picture.Content.Should().Equal(PictureSamples.Png);
        picture.ContentType.Should().Be("image/png", "that is what it is, whatever the URL or the website says");
    }

    [Theory]
    [InlineData(null)] // The browser app never sends it, but another program could.
    [InlineData("")]
    [InlineData("box.jpg")]
    [InlineData("example.com/box.jpg")]
    [InlineData("/etc/passwd")]
    [InlineData("file:///etc/passwd")]
    [InlineData("ftp://example.com/box.jpg")]
    [InlineData("data:image/png;base64,iVBORw0KGgo=")]
    public async Task Only_web_addresses_are_downloaded(string? url)
    {
        var handler = new StubHandler(() => Reply(PictureSamples.Jpeg));

        await FluentActions.Awaiting(() => QueryAsync(url, handler))
            .Should().ThrowAsync<PictureDownloadException>().WithMessage("Enter the full URL*");
        handler.Requests.Should().Be(0);
    }

    [Fact]
    public async Task A_web_page_is_not_a_picture()
    {
        // Also when the website claims it is one.
        var page = Reply("<html><script>alert(1)</script></html>"u8.ToArray());
        page.Content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");

        await FluentActions.Awaiting(() => QueryAsync(Url, new StubHandler(() => page)))
            .Should().ThrowAsync<PictureDownloadException>().WithMessage("*not a JPEG, PNG or WebP*");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_picture_that_is_too_large_is_refused(bool saysHowLarge)
    {
        var reply = Reply(new byte[CollectionItemLimits.MaxPictureBytes + 1]);
        if (!saysHowLarge)
            reply.Content = new StreamContent(new UnknownLengthStream(CollectionItemLimits.MaxPictureBytes + 1));

        await FluentActions.Awaiting(() => QueryAsync(Url, new StubHandler(() => reply)))
            .Should().ThrowAsync<PictureDownloadException>().WithMessage("*larger than 10 MB*");
    }

    [Fact]
    public async Task A_website_that_fails_or_does_not_answer_is_explained()
    {
        Func<HttpResponseMessage>[] failures =
        [
            () => new HttpResponseMessage(HttpStatusCode.NotFound),
            () => throw new HttpRequestException("No such host is known."),
            () => throw new TaskCanceledException("Too slow.")
        ];

        foreach (var failure in failures)
            await FluentActions.Awaiting(() => QueryAsync(Url, new StubHandler(failure)))
                .Should().ThrowAsync<PictureDownloadException>().WithMessage("That picture could not be downloaded.*");
    }

    [Theory]
    [InlineData("1.1.1.1")]
    [InlineData("100.63.255.255")]
    [InlineData("100.128.0.1")]
    [InlineData("172.15.255.255")]
    [InlineData("172.32.0.1")]
    [InlineData("192.167.1.1")]
    [InlineData("223.255.255.255")]
    public void Addresses_on_the_public_internet_are_allowed(string address) =>
        PublicInternet.Contains(IPAddress.Parse(address)).Should().BeTrue();

    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("10.0.0.5")]
    [InlineData("100.100.100.100")]
    [InlineData("127.0.0.1")]
    [InlineData("127.8.8.8")]
    [InlineData("169.254.169.254")]
    [InlineData("172.17.0.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.1")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("::1")]
    [InlineData("::ffff:192.168.1.1")]
    [InlineData("fd00::1")]
    [InlineData("fe80::1")]
    [InlineData("2606:4700:4700::1111")]
    public void Addresses_on_the_servers_own_network_are_not(string address) =>
        PublicInternet.Contains(IPAddress.Parse(address)).Should().BeFalse();

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("localhost")]
    [InlineData("2130706433")] // 127.0.0.1 as one number
    [InlineData("0x7f.1")]
    [InlineData("[::1]")]
    [InlineData("[::ffff:127.0.0.1]")]
    public async Task The_server_itself_is_never_contacted(string host)
    {
        using var server = new TcpListener(IPAddress.IPv6Any, 0);
        server.Server.DualMode = true;
        server.Start();
        await using var services = new ServiceCollection().AddLogging().AddPictureDownload().BuildServiceProvider();
        var downloads = services.GetRequiredService<IPictureDownloadService>();

        await FluentActions.Awaiting(() => downloads.DownloadAsync(new Uri($"http://{host}:{Port(server)}/box.jpg"), 1000))
            .Should().ThrowAsync<PictureDownloadException>();
        server.Pending().Should().BeFalse("nothing may connect to it");
    }

    [Fact]
    public async Task A_website_cannot_redirect_to_the_server_itself()
    {
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var website = Task.Run(async () =>
        {
            using var client = await server.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            using var request = new StreamReader(stream, leaveOpen: true);
            while (await request.ReadLineAsync() is { Length: > 0 })
            {
                // Until the empty line at the end of the request.
            }

            await stream.WriteAsync(Encoding.ASCII.GetBytes(
                $"HTTP/1.1 302 Found\r\nLocation: http://127.0.0.1:{Port(server)}/secret\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"));
        });
        using var http = new HttpClient(new SocketsHttpHandler
        {
            // The test server plays a website on the public internet; any other connection is checked for real.
            ConnectCallback = async (context, cancellationToken) =>
            {
                if (context.DnsEndPoint.Host != "website.test")
                    return await PublicInternet.ConnectAsync(context, cancellationToken);

                var client = new TcpClient();
                await client.ConnectAsync(IPAddress.Loopback, Port(server), cancellationToken);
                return client.GetStream();
            }
        });

        await FluentActions.Awaiting(() => Service(http).DownloadAsync(new Uri("http://website.test/box.jpg"), 1000))
            .Should().ThrowAsync<PictureDownloadException>();
        await website;
        server.Pending().Should().BeFalse("the redirect may not be followed");
    }

    private static Task<DownloadPictureQueryReply> QueryAsync(string? url, HttpMessageHandler handler) =>
        new DownloadPictureQueryHandler(Service(new HttpClient(handler)))
            .HandleAsync(new DownloadPictureQuery { Url = url! }, CancellationToken.None);

    private static HttpPictureDownloadService Service(HttpClient http) =>
        new(http, NullLogger<HttpPictureDownloadService>.Instance);

    private static HttpResponseMessage Reply(byte[] content) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(content) };

    private static int Port(TcpListener listener) => ((IPEndPoint)listener.LocalEndpoint).Port;

    private sealed class StubHandler(Func<HttpResponseMessage> reply) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            await Task.Yield();
            return reply();
        }
    }

    /// <summary>Zeros, without telling beforehand how many.</summary>
    private sealed class UnknownLengthStream(int length) : MemoryStream(new byte[length])
    {
        public override bool CanSeek => false;
    }
}
