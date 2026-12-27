using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddFinish;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.AddFinish;

public class AddFinishCommandHandler : ICommandHandler<AddFinishCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<AddFinishCommandHandler> _logger;

    public AddFinishCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<AddFinishCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(AddFinishCommand command, CancellationToken cancellationToken)
    {
        // Somebody's collection is only stored once something is in it, or once it is shared.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? MakeupCollection.New(_userContext.UserId);

        await _repository.SaveAsync(collection.AddFinish(command.Name), cancellationToken);

        _logger.LogInformation("Added a finish to the collection of {Owner}.", collection.Key);
    }
}
