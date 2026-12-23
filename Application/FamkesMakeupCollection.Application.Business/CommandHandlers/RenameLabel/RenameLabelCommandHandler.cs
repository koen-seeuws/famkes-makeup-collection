using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameLabel;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.RenameLabel;

public class RenameLabelCommandHandler : ICommandHandler<RenameLabelCommand>
{
    private readonly IRepository<MakeupCollection, string> _repository;
    private readonly IUserContext _userContext;
    private readonly ILogger<RenameLabelCommandHandler> _logger;

    public RenameLabelCommandHandler(IRepository<MakeupCollection, string> repository, IUserContext userContext,
        ILogger<RenameLabelCommandHandler> logger)
    {
        _repository = repository;
        _userContext = userContext;
        _logger = logger;
    }

    public async Task HandleAsync(RenameLabelCommand command, CancellationToken cancellationToken)
    {
        // Somebody without a collection has no labels either.
        var collection = await _repository.GetAsync(_userContext.UserId, cancellationToken)
            ?? new MakeupCollection { Key = _userContext.UserId };

        await _repository.SaveAsync(collection.RenameLabel(command.LabelKey, command.Name), cancellationToken);

        _logger.LogInformation("Renamed label {LabelKey} in the collection of {Owner}.", command.LabelKey, collection.Key);
    }
}
