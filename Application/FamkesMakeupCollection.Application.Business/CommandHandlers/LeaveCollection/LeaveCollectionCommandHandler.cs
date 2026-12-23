using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.LeaveCollection;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.LeaveCollection;

public class LeaveCollectionCommandHandler : ICommandHandler<LeaveCollectionCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<LeaveCollectionCommandHandler> _logger;

    public LeaveCollectionCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<LeaveCollectionCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(LeaveCollectionCommand command, CancellationToken cancellationToken)
    {
        var collection = await _repository.GetAsync(command.CollectionKey, cancellationToken);

        // One that doesn't exist answers the same as one that is not shared with them.
        if (collection?.RoleOf(_userContext.UserId) is null or CollectionRole.Owner)
            throw new KeyNotFoundException("This collection is not shared with you (any more).");

        await _repository.SaveAsync(collection.RemoveMember(_userContext.UserId), cancellationToken);

        _logger.LogInformation("{UserId} left the collection of {Owner}.", _userContext.UserId, collection.Key);
    }
}
