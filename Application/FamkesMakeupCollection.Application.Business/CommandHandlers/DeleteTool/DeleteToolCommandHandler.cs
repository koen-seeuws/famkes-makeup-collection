using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteTool;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business.Access;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.DeleteTool;

public class DeleteToolCommandHandler : ICommandHandler<DeleteToolCommand>
{
    private readonly EditableItems<Tool> _editableTools;
    private readonly IRepository<Tool, Guid> _repository;
    private readonly IPictureStorageService _pictureStorage;
    private readonly ILogger<DeleteToolCommandHandler> _logger;

    public DeleteToolCommandHandler(EditableItems<Tool> editableTools, IRepository<Tool, Guid> repository,
        IPictureStorageService pictureStorage, ILogger<DeleteToolCommandHandler> logger)
    {
        _editableTools = editableTools;
        _repository = repository;
        _pictureStorage = pictureStorage;
        _logger = logger;
    }

    public async Task HandleAsync(DeleteToolCommand command, CancellationToken cancellationToken)
    {
        var tool = await _editableTools.GetAsync(command.Key, cancellationToken);

        await _repository.DeleteAsync(tool, cancellationToken);

        // Last, as this can't be undone, and not stopped halfway when the browser goes away. When it fails, the
        // transaction is rolled back and the tool is still there to delete again.
        await _pictureStorage.DeleteFolderAsync(new PictureFolder(tool.CollectionKey, CollectionItemType.Tool, tool.Key),
            CancellationToken.None);

        _logger.LogInformation("Deleted tool {ToolKey} and its pictures from the collection of {Owner}.", tool.Key, tool.CollectionKey);
    }
}
