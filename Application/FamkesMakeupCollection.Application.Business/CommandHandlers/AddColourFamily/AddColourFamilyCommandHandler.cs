using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.AddColourFamily;

public class AddColourFamilyCommandHandler : ICommandHandler<AddColourFamilyCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<AddColourFamilyCommandHandler> _logger;

    public AddColourFamilyCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<AddColourFamilyCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(AddColourFamilyCommand command, CancellationToken cancellationToken)
    {
        // Somebody's collection is only stored once something is in it, or once it is shared.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? MakeupCollection.New(_userContext.UserId);

        await _repository.SaveAsync(collection.AddColourFamily(command.Name), cancellationToken);

        _logger.LogInformation("Added a colour family to the collection of {Owner}.", collection.Key);
    }
}
