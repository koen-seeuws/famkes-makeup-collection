using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ResetPassword;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.ResetPassword;

/// <summary>Runs for someone who can't sign in: the token from the email is the authorization.</summary>
[NonTransactional]
public class ResetPasswordCommandHandler : ICommandHandler<ResetPasswordCommand, ResetPasswordCommandReply>
{
    private readonly IAccountService _accounts;

    public ResetPasswordCommandHandler(IAccountService accounts)
    {
        _accounts = accounts;
    }

    public async Task<ResetPasswordCommandReply> HandleAsync(ResetPasswordCommand command, CancellationToken cancellationToken) =>
        new() { Errors = await _accounts.ResetPasswordAsync(command.UserId, command.Token, command.Password, cancellationToken) };
}
