using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.RevokeInvite;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.RevokeInvite;

[NonTransactional]
public class RevokeInviteCommandHandler : ICommandHandler<RevokeInviteCommand>
{
    private readonly IAccountService _accounts;
    private readonly IUserContext _userContext;
    private readonly ILogger<RevokeInviteCommandHandler> _logger;

    public RevokeInviteCommandHandler(IAccountService accounts, IUserContext userContext,
        ILogger<RevokeInviteCommandHandler> logger)
    {
        _accounts = accounts;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(RevokeInviteCommand command, CancellationToken cancellationToken)
    {
        _userContext.EnsureAdmin();

        if (!await _accounts.RevokeInviteAsync(command.Id, cancellationToken))
            throw new InvalidOperationException("That invite has already been used or revoked.");

        _logger.LogInformation("Invite {InviteId} was revoked by {UserId}.", command.Id, _userContext.UserId);
    }
}
