using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.DeleteColourFamily;

public class DeleteColourFamilyCommandHandler : ICommandHandler<DeleteColourFamilyCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<DeleteColourFamilyCommandHandler> _logger;

    public DeleteColourFamilyCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<DeleteColourFamilyCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(DeleteColourFamilyCommand command, CancellationToken cancellationToken)
    {
        // Somebody without a collection has no colour families either.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? MakeupCollection.New(_userContext.UserId);

        await _repository.SaveAsync(collection.DeleteColourFamily(command.ColourFamilyKey), cancellationToken);

        _logger.LogInformation("Deleted colour family {ColourFamilyKey} from the collection of {Owner}.", command.ColourFamilyKey, collection.Key);
    }
}
