using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.RedeemInvite;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;
using FamkesMakeupCollection.Application.Business.Decorators;
using FamkesMakeupCollection.Application.Business.Emails;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.RedeemInvite;

/// <summary>Runs for someone who is not signed in yet: the invite token is the authorization.</summary>
[NonTransactional]
public class RedeemInviteCommandHandler : ICommandHandler<RedeemInviteCommand, RedeemInviteCommandReply>
{
    private readonly IAccountService _accounts;
    private readonly IAccountLinks _links;
    private readonly IEmailService _emails;
    private readonly ILogger<RedeemInviteCommandHandler> _logger;

    public RedeemInviteCommandHandler(IAccountService accounts, IAccountLinks links, IEmailService emails,
        ILogger<RedeemInviteCommandHandler> logger)
    {
        _accounts = accounts;
        _links = links;
        _emails = emails;
        _logger = logger;
    }

    public async Task<RedeemInviteCommandReply> HandleAsync(RedeemInviteCommand command, CancellationToken cancellationToken)
    {
        var email = command.Email.Trim();

        // Without emails nobody could confirm anything, so then nobody has to.
        var result = await _accounts.RedeemInviteAsync(command.Token, command.FirstName.Trim(), command.LastName.Trim(),
            email, command.Password, confirmEmail: _emails.IsConfigured, cancellationToken);

        return new RedeemInviteCommandReply
        {
            UserId = result.UserId,
            Errors = result.ConfirmationToken is { } token ? await SendAsync(email, token, cancellationToken) : result.Errors
        };
    }

    /// <summary>Emails the link to confirm the address, and returns why that failed, if it did.</summary>
    private async Task<IReadOnlyList<string>> SendAsync(string email, string token, CancellationToken cancellationToken)
    {
        try
        {
            await _emails.SendAsync(
                AccountEmails.ConfirmEmail(email, _links.ToConfirmEmail(token), RedeemInviteCommand.ConfirmWithin), cancellationToken);
            return [];
        }
        catch (EmailUnavailableException ex)
        {
            // What went wrong is for administrators, so it is only logged.
            _logger.LogError(ex, "A link to confirm an email address could not be emailed: {Reason}", ex.Message);

            // So they can try again right away.
            await _accounts.ForgetRegistrationAsync(token, cancellationToken);
            return [$"We could not send an email to {email}, to confirm that it's yours. Check the address, or try again later."];
        }
    }
}
