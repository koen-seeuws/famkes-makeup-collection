using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ConfirmEmailChange;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;
using FamkesMakeupCollection.Application.Business.Emails;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.ConfirmEmailChange;

[NonTransactional]
public class ConfirmEmailChangeCommandHandler : ICommandHandler<ConfirmEmailChangeCommand, ConfirmEmailChangeCommandReply>
{
    private readonly IAccountService _accounts;
    private readonly OldAddressNotifier _oldAddress;
    private readonly IUserContext _userContext;

    public ConfirmEmailChangeCommandHandler(IAccountService accounts, OldAddressNotifier oldAddress, IUserContext userContext)
    {
        _accounts = accounts;
        _oldAddress = oldAddress;
        _userContext = userContext;
    }

    public async Task<ConfirmEmailChangeCommandReply> HandleAsync(ConfirmEmailChangeCommand command, CancellationToken cancellationToken)
    {
        var result = await _accounts.ConfirmEmailChangeAsync(_userContext.UserId, command.Token, cancellationToken);
        if (result.Before is { } before)
            await _oldAddress.NotifyAsync(before, result.UndoToken);

        return new ConfirmEmailChangeCommandReply { Errors = result.Errors };
    }
}
