using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.CreateInvite;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Abstractions.Services.Emails;
using FamkesMakeupCollection.Application.Business.Decorators;
using FamkesMakeupCollection.Application.Business.Emails;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.CreateInvite;

[NonTransactional]
public class CreateInviteCommandHandler : ICommandHandler<CreateInviteCommand, CreateInviteCommandReply>
{
    private readonly IAccountService _accounts;
    private readonly IAccountLinks _links;
    private readonly IEmailService _emails;
    private readonly IUserContext _userContext;
    private readonly ILogger<CreateInviteCommandHandler> _logger;

    public CreateInviteCommandHandler(IAccountService accounts, IAccountLinks links, IEmailService emails,
        IUserContext userContext, ILogger<CreateInviteCommandHandler> logger)
    {
        _accounts = accounts;
        _links = links;
        _emails = emails;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task<CreateInviteCommandReply> HandleAsync(CreateInviteCommand command, CancellationToken cancellationToken)
    {
        _userContext.EnsureAdmin();

        var note = string.IsNullOrWhiteSpace(command.Note) ? null : command.Note.Trim();
        var email = string.IsNullOrWhiteSpace(command.Email) ? null : command.Email.Trim();

        if (email is not null && await _accounts.FindAccountByEmailAsync(email, cancellationToken) is not null)
            throw new InvalidOperationException("Somebody already has an account with this email address.");

        var invite = await _accounts.CreateInviteAsync(_userContext.UserId, note, email, command.ValidFor, grantsAdmin: false,
            cancellationToken);

        return new CreateInviteCommandReply
        {
            Token = invite.Token,
            ExpiresAt = invite.ExpiresAt,
            EmailError = email is null ? null : await SendAsync(invite, email, cancellationToken)
        };
    }

    /// <summary>Emails the invite, and returns why that failed, if it did: the invite itself exists either way.</summary>
    private async Task<string?> SendAsync(CreatedInviteDto invite, string email, CancellationToken cancellationToken)
    {
        var invitedBy = (await _accounts.GetAccountsAsync([_userContext.UserId], cancellationToken)).SingleOrDefault();
        try
        {
            await _emails.SendAsync(
                AccountEmails.Invite(email, invitedBy, _links.ToRegister(invite.Token), invite.ExpiresAt), cancellationToken);
            await _accounts.MarkInviteEmailedAsync(invite.Token, cancellationToken);
            return null;
        }
        catch (EmailUnavailableException ex)
        {
            _logger.LogWarning(ex, "An invite of {UserId} was created, but could not be emailed.", _userContext.UserId);
            return ex.Message;
        }
    }
}
