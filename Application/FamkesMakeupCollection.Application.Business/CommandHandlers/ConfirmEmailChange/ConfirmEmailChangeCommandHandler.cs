using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ConfirmEmailChange;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.ConfirmEmailChange;

[NonTransactional]
public class ConfirmEmailChangeCommandHandler : ICommandHandler<ConfirmEmailChangeCommand, ConfirmEmailChangeCommandReply>
{
    private readonly IAccountService _accounts;
    private readonly IUserContext _userContext;

    public ConfirmEmailChangeCommandHandler(IAccountService accounts, IUserContext userContext)
    {
        _accounts = accounts;
        _userContext = userContext;
    }

    public async Task<ConfirmEmailChangeCommandReply> HandleAsync(ConfirmEmailChangeCommand command, CancellationToken cancellationToken) =>
        new() { Errors = await _accounts.ConfirmEmailChangeAsync(_userContext.UserId, command.Token, cancellationToken) };
}
