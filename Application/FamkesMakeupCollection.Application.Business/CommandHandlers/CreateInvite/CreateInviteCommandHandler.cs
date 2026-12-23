using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.CreateInvite;
using FamkesMakeupCollection.Application.Abstractions.Services.Accounts;
using FamkesMakeupCollection.Application.Business.Decorators;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.CreateInvite;

[NonTransactional]
public class CreateInviteCommandHandler : ICommandHandler<CreateInviteCommand, CreateInviteCommandReply>
{
    private readonly IAccountService _accounts;
    private readonly IUserContext _userContext;

    public CreateInviteCommandHandler(IAccountService accounts, IUserContext userContext)
    {
        _accounts = accounts;
        _userContext = userContext;
    }

    public async Task<CreateInviteCommandReply> HandleAsync(CreateInviteCommand command, CancellationToken cancellationToken)
    {
        _userContext.EnsureAdmin();

        var note = string.IsNullOrWhiteSpace(command.Note) ? null : command.Note.Trim();

        var invite = await _accounts.CreateInviteAsync(_userContext.UserId, note, command.ValidFor, grantsAdmin: false,
            cancellationToken);

        return new CreateInviteCommandReply { Token = invite.Token, ExpiresAt = invite.ExpiresAt };
    }
}
