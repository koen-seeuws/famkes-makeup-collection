using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangePassword;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.ChangePassword;

[NonTransactional]
public class ChangePasswordCommandHandler : ICommandHandler<ChangePasswordCommand>
{
    private readonly IAccountService _accounts;
    private readonly IUserContext _userContext;

    public ChangePasswordCommandHandler(IAccountService accounts, IUserContext userContext)
    {
        _accounts = accounts;
        _userContext = userContext;
    }

    public async Task HandleAsync(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        var errors = await _accounts.ChangePasswordAsync(_userContext.UserId, command.CurrentPassword, command.NewPassword,
            cancellationToken);
        if (errors.Count > 0)
            throw new CommandValidationException(errors);
    }
}
