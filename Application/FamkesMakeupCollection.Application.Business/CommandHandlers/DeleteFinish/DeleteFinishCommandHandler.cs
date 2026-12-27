using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteFinish;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.DeleteFinish;

public class DeleteFinishCommandHandler : ICommandHandler<DeleteFinishCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<DeleteFinishCommandHandler> _logger;

    public DeleteFinishCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<DeleteFinishCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(DeleteFinishCommand command, CancellationToken cancellationToken)
    {
        // Somebody without a collection has no finishes either.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? MakeupCollection.New(_userContext.UserId);

        await _repository.SaveAsync(collection.DeleteFinish(command.FinishKey), cancellationToken);

        _logger.LogInformation("Deleted finish {FinishKey} from the collection of {Owner}.", command.FinishKey, collection.Key);
    }
}
