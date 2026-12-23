using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.StopSharingCollection;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.StopSharingCollection;

public class StopSharingCollectionCommandHandler : ICommandHandler<StopSharingCollectionCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<StopSharingCollectionCommandHandler> _logger;

    public StopSharingCollectionCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<StopSharingCollectionCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(StopSharingCollectionCommand command, CancellationToken cancellationToken)
    {
        // Always their own collection, so only the owner can do this.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? new MakeupCollection { Key = _userContext.UserId };

        await _repository.SaveAsync(collection.RemoveMember(command.UserId), cancellationToken);

        _logger.LogInformation("The collection of {Owner} is no longer shared with {UserId}.", collection.Key, command.UserId);
    }
}
