using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteLabel;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.DeleteLabel;

public class DeleteLabelCommandHandler : ICommandHandler<DeleteLabelCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<DeleteLabelCommandHandler> _logger;

    public DeleteLabelCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<DeleteLabelCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(DeleteLabelCommand command, CancellationToken cancellationToken)
    {
        // Somebody without a collection has no labels either.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? new MakeupCollection { Key = _userContext.UserId };

        await _repository.SaveAsync(collection.DeleteLabel(command.LabelKey), cancellationToken);

        _logger.LogInformation("Deleted label {LabelKey} from the collection of {Owner}.", command.LabelKey, collection.Key);
    }
}
