using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangeMemberRole;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.ChangeMemberRole;

public class ChangeMemberRoleCommandHandler : ICommandHandler<ChangeMemberRoleCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<ChangeMemberRoleCommandHandler> _logger;

    public ChangeMemberRoleCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<ChangeMemberRoleCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(ChangeMemberRoleCommand command, CancellationToken cancellationToken)
    {
        // Always their own collection, so only the owner can do this.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? new MakeupCollection { Key = _userContext.UserId };

        await _repository.SaveAsync(collection.ChangeRole(command.UserId, command.Role), cancellationToken);

        _logger.LogInformation("The role of {UserId} in the collection of {Owner} is {Role} now.",
            command.UserId, collection.Key, command.Role);
    }
}
