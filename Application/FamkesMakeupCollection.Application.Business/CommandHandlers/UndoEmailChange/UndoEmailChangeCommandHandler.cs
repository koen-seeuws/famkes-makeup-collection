using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.UndoEmailChange;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;
using FamkesMakeupCollection.Application.Business.Emails;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.UndoEmailChange;

/// <summary>Runs for someone who can't sign in: the token from the email is the authorization.</summary>
[NonTransactional]
public class UndoEmailChangeCommandHandler : ICommandHandler<UndoEmailChangeCommand, UndoEmailChangeCommandReply>
{
    private readonly IAccountService _accounts;
    private readonly OldAddressNotifier _oldAddress;

    public UndoEmailChangeCommandHandler(IAccountService accounts, OldAddressNotifier oldAddress)
    {
        _accounts = accounts;
        _oldAddress = oldAddress;
    }

    public async Task<UndoEmailChangeCommandReply> HandleAsync(UndoEmailChangeCommand command, CancellationToken cancellationToken)
    {
        var result = await _accounts.UndoEmailChangeAsync(command.Token, command.Password, cancellationToken);
        if (result.Before is { } before)
            await _oldAddress.NotifyAsync(before, result.UndoToken);

        return new UndoEmailChangeCommandReply { Errors = result.Errors };
    }
}
