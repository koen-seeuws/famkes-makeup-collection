using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ConfirmEmail;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.ConfirmEmail;

/// <summary>Runs for someone who has no account yet: the token from the email is the authorization.</summary>
[NonTransactional]
public class ConfirmEmailCommandHandler : ICommandHandler<ConfirmEmailCommand, ConfirmEmailCommandReply>
{
    private readonly IAccountService _accounts;

    public ConfirmEmailCommandHandler(IAccountService accounts)
    {
        _accounts = accounts;
    }

    public async Task<ConfirmEmailCommandReply> HandleAsync(ConfirmEmailCommand command, CancellationToken cancellationToken) =>
        new() { Errors = await _accounts.ConfirmEmailAsync(command.Token, cancellationToken) };
}
