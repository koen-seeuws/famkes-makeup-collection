using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameFinish;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.RenameFinish;

public class RenameFinishCommandHandler : ICommandHandler<RenameFinishCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<RenameFinishCommandHandler> _logger;

    public RenameFinishCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<RenameFinishCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(RenameFinishCommand command, CancellationToken cancellationToken)
    {
        // Somebody without a collection has no finishes either.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? MakeupCollection.New(_userContext.UserId);

        await _repository.SaveAsync(collection.RenameFinish(command.FinishKey, command.Name), cancellationToken);

        _logger.LogInformation("Renamed finish {FinishKey} in the collection of {Owner}.", command.FinishKey, collection.Key);
    }
}
