using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.RedeemInvite;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.RedeemInvite;

/// <summary>Runs for someone who is not signed in yet: the invite token is the authorization.</summary>
[NonTransactional]
public class RedeemInviteCommandHandler : ICommandHandler<RedeemInviteCommand, RedeemInviteCommandReply>
{
    private readonly IAccountService _accounts;

    public RedeemInviteCommandHandler(IAccountService accounts)
    {
        _accounts = accounts;
    }

    public async Task<RedeemInviteCommandReply> HandleAsync(RedeemInviteCommand command, CancellationToken cancellationToken)
    {
        var result = await _accounts.RedeemInviteAsync(command.Token, command.FirstName.Trim(), command.LastName.Trim(),
            command.Email.Trim(), command.Password, cancellationToken);

        return new RedeemInviteCommandReply { UserId = result.UserId, Errors = result.Errors };
    }
}
