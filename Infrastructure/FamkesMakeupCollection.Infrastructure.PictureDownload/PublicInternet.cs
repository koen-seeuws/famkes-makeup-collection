using System.Net;
using System.Net.Http;
using System.Net.Sockets;

namespace FamkesMakeupCollection.Infrastructure.PictureDownload;

/// <summary>
/// Keeps requests to URLs that users typed on the public internet. Without this, they could make the server read what
/// only it can reach: itself, its database, or devices on the network it is in.
/// </summary>
internal static class PublicInternet
{
    /// <summary>The IPv4 addresses that are not on the public internet (IANA's special-purpose address registry).</summary>
    private static readonly IPNetwork[] NotPublic =
    [
        IPNetwork.Parse("0.0.0.0/8"), // this host
        IPNetwork.Parse("10.0.0.0/8"), // private network
        IPNetwork.Parse("100.64.0.0/10"), // shared by an internet provider, or a VPN like Tailscale
        IPNetwork.Parse("127.0.0.0/8"), // this host
        IPNetwork.Parse("169.254.0.0/16"), // link-local, including cloud metadata services
        IPNetwork.Parse("172.16.0.0/12"), // private network, including Docker's
        IPNetwork.Parse("192.0.0.0/24"), // protocol assignments
        IPNetwork.Parse("192.0.2.0/24"), // documentation
        IPNetwork.Parse("192.88.99.0/24"), // former IPv6 relays
        IPNetwork.Parse("192.168.0.0/16"), // private network
        IPNetwork.Parse("198.18.0.0/15"), // benchmarks
        IPNetwork.Parse("198.51.100.0/24"), // documentation
        IPNetwork.Parse("203.0.113.0/24"), // documentation
        IPNetwork.Parse("224.0.0.0/4"), // multicast
        IPNetwork.Parse("240.0.0.0/4") // reserved, and broadcast
    ];

    /// <summary>
    /// Whether an address is on the public internet. Only IPv4: devices at home often have a public IPv6 address too,
    /// so there an address doesn't tell.
    /// </summary>
    public static bool Contains(IPAddress address) =>
        address.AddressFamily == AddressFamily.InterNetwork && !NotPublic.Any(network => network.Contains(address));

    /// <summary>
    /// Opens each connection of an <see cref="HttpClient"/>, also after a redirect. Connects to the very address that was
    /// checked: looking the host up again could give another one.
    /// </summary>
    public static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, AddressFamily.InterNetwork, cancellationToken);
        var allowed = addresses.Where(Contains).ToArray();
        if (allowed.Length == 0)
            throw new HttpRequestException($"'{context.DnsEndPoint.Host}' is not on the public internet.");

        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(allowed, context.DnsEndPoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
