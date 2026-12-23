using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireTool;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Application.Business.Access;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.AcquireTool;

public class AcquireToolCommandHandler : ICommandHandler<AcquireToolCommand>
{
    private readonly EditableItems<Tool> _editableTools;
    private readonly IRepository<Tool, Guid> _repository;
    private readonly ILogger<AcquireToolCommandHandler> _logger;

    public AcquireToolCommandHandler(EditableItems<Tool> editableTools, IRepository<Tool, Guid> repository,
        ILogger<AcquireToolCommandHandler> logger)
    {
        _editableTools = editableTools;
        _repository = repository;
        _logger = logger;
    }

    public async Task HandleAsync(AcquireToolCommand command, CancellationToken cancellationToken)
    {
        var tool = await _editableTools.GetAsync(command.Key, cancellationToken);

        tool = tool.Acquire(command.PurchaseDate, command.PurchasePrice, command.PurchaseOrigin);

        await _repository.SaveAsync(tool, cancellationToken);

        _logger.LogInformation("Moved tool {ToolKey} from the wishlist to the collection of {Owner}.", tool.Key, tool.CollectionKey);
    }
}
