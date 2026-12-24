using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;

namespace FamkesMakeupCollection.Presentation.Server.Security;

/// <summary>Links to the account pages of this server, at the address people open it with.</summary>
/// <remarks>
/// That address comes from the settings, never from a request: whoever sends a request also makes up its Host header, and
/// could have somebody else emailed a link that hands its token to another website.
/// </remarks>
public sealed class AccountLinks : IAccountLinks
{
    private readonly IConfiguration _configuration;
    private readonly IServer _server;

    public AccountLinks(IConfiguration configuration, IServer server)
    {
        _configuration = configuration;
        _server = server;
    }

    public string ToRegister(string inviteToken) => To($"account/register/{Uri.EscapeDataString(inviteToken)}");

    public string ToConfirmEmail(string token) => To($"account/confirm-email/{Uri.EscapeDataString(token)}");

    public string ToConfirmEmailChange(string token) => To($"account/confirm-email-change/{Uri.EscapeDataString(token)}");

    public string ToUndoEmailChange(string token) => To($"account/undo-email-change/{Uri.EscapeDataString(token)}");

    public string ToResetPassword(string userId, string token) =>
        To($"account/reset-password/{Uri.EscapeDataString(userId)}/{Uri.EscapeDataString(token)}");

    private string To(string path)
    {
        // Behind a reverse proxy (Docker) the app's own URL (http://+:8080) is no use: prefer the public one.
        var publicBaseUrl = _configuration["PublicBaseUrl"];
        var baseUrl = string.IsNullOrWhiteSpace(publicBaseUrl)
            ? _server.Features.Get<IServerAddressesFeature>()?.Addresses.FirstOrDefault()
            : publicBaseUrl;
        return $"{baseUrl?.TrimEnd('/')}/{path}";
    }
}
