using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.CreateFirstAdminInvite;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.CreateFirstAdminInvite;

/// <summary>Run by the server at startup, not by a user.</summary>
[NonTransactional]
public class CreateFirstAdminInviteCommandHandler : ICommandHandler<CreateFirstAdminInviteCommand, CreateFirstAdminInviteCommandReply?>
{
    private readonly IAccountService _accounts;

    public CreateFirstAdminInviteCommandHandler(IAccountService accounts)
    {
        _accounts = accounts;
    }

    public async Task<CreateFirstAdminInviteCommandReply?> HandleAsync(CreateFirstAdminInviteCommand command, CancellationToken cancellationToken)
    {
        if (await _accounts.HasAdminAsync(cancellationToken))
            return null;

        // Only the newest link works: the token of an earlier one was only ever logged.
        await _accounts.RevokeOpenAdminInvitesAsync(cancellationToken);

        var invite = await _accounts.CreateInviteAsync("system", "First administrator", email: null,
            command.ValidFor, grantsAdmin: true, cancellationToken);
        return new CreateFirstAdminInviteCommandReply { Token = invite.Token };
    }
}
