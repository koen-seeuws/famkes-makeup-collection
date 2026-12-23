using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddLabel;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.AddLabel;

public class AddLabelCommandHandler : ICommandHandler<AddLabelCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<AddLabelCommandHandler> _logger;

    public AddLabelCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<AddLabelCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(AddLabelCommand command, CancellationToken cancellationToken)
    {
        // Somebody's collection is only stored once something is in it, or once it is shared.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? new MakeupCollection { Key = _userContext.UserId };

        await _repository.SaveAsync(collection.AddLabel(command.Name), cancellationToken);

        _logger.LogInformation("Added a label to the collection of {Owner}.", collection.Key);
    }
}
