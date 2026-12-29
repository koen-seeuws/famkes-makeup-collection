using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangePreferences;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.ChangePreferences;

[NonTransactional]
public class ChangePreferencesCommandHandler : ICommandHandler<ChangePreferencesCommand>
{
    private readonly IAccountService _accounts;
    private readonly IUserContext _userContext;

    public ChangePreferencesCommandHandler(IAccountService accounts, IUserContext userContext)
    {
        _accounts = accounts;
        _userContext = userContext;
    }

    public Task HandleAsync(ChangePreferencesCommand command, CancellationToken cancellationToken) =>
        _accounts.ChangePreferencesAsync(_userContext.UserId, command.CapitaliseNames, cancellationToken);
}
