using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.RenameColourFamily;

public class RenameColourFamilyCommandHandler : ICommandHandler<RenameColourFamilyCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<RenameColourFamilyCommandHandler> _logger;

    public RenameColourFamilyCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<RenameColourFamilyCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(RenameColourFamilyCommand command, CancellationToken cancellationToken)
    {
        // Somebody without a collection has no colour families either.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? MakeupCollection.New(_userContext.UserId);

        await _repository.SaveAsync(collection.RenameColourFamily(command.ColourFamilyKey, command.Name), cancellationToken);

        _logger.LogInformation("Renamed colour family {ColourFamilyKey} in the collection of {Owner}.", command.ColourFamilyKey, collection.Key);
    }
}
