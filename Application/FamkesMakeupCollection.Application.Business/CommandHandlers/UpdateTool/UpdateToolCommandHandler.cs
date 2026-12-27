using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateTool;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business.Access;
using FamkesMakeupCollection.Application.Business.Pictures;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.UpdateTool;

public class UpdateToolCommandHandler : ICommandHandler<UpdateToolCommand>
{
    private readonly EditableItems<Tool> _editableTools;
    private readonly IRepository<Tool, Guid> _repository;
    private readonly IPictureStorageService _pictureStorage;
    private readonly ILogger<UpdateToolCommandHandler> _logger;

    public UpdateToolCommandHandler(EditableItems<Tool> editableTools, IRepository<Tool, Guid> repository,
        IPictureStorageService pictureStorage, ILogger<UpdateToolCommandHandler> logger)
    {
        _editableTools = editableTools;
        _repository = repository;
        _pictureStorage = pictureStorage;
        _logger = logger;
    }

    public async Task HandleAsync(UpdateToolCommand command, CancellationToken cancellationToken)
    {
        var tool = await _editableTools.GetAsync(command.Key, cancellationToken);

        tool = tool.Update(
            name: command.Name,
            type: command.Type,
            brand: command.Brand,
            model: command.Model,
            colour: command.Colour,
            quantity: command.Quantity,
            condition: command.Condition,
            status: command.Status,
            purchaseDate: command.PurchaseDate,
            retailPrice: command.RetailPrice,
            purchasePrice: command.PurchasePrice,
            purchaseOrigin: command.PurchaseOrigin,
            notes: command.Notes,
            thumbnailUrl: command.ThumbnailUrl);

        // Before adding any: that makes room when the item has the most pictures it can have.
        var deleted = command.Pictures.Deleted.Where(tool.Pictures.Contains).Distinct().ToList();
        tool = tool.DeletePictures(deleted);

        List<Guid> added = [];
        try
        {
            // The images go before the tool: a picture of it always has an image.
            foreach (var content in command.Pictures.Added)
            {
                // The validator only lets pictures through.
                var contentType = PictureFormat.ContentTypeOf(content)!;
                tool = tool.AddPicture(contentType);
                var pictureKey = tool.Pictures.All[^1].Key;
                added.Add(pictureKey);

                using var image = new MemoryStream(content, writable: false);
                await _pictureStorage.UploadAsync(new PictureLocation(tool.CollectionKey, CollectionItemType.Tool, tool.Key, pictureKey),
                    image, contentType, cancellationToken);
            }

            if (command.Pictures.Thumbnail is { } thumbnail)
                tool = tool.SelectThumbnail(thumbnail.AddedIndex is { } index ? added[index] : thumbnail.PictureKey);

            await _repository.SaveAsync(tool, cancellationToken);

            // Last, as this can't be undone, and not stopped halfway when the browser goes away. When it fails, the
            // transaction is rolled back and the pictures are still there to delete again.
            await _pictureStorage.DeleteAllAsync(tool.CollectionKey, CollectionItemType.Tool, tool.Key, deleted, CancellationToken.None);
        }
        catch
        {
            // Nothing is saved, so nothing refers to the new images.
            await _pictureStorage.TryDeleteAllAsync(tool.CollectionKey, CollectionItemType.Tool, tool.Key, added, _logger);
            throw;
        }

        _logger.LogInformation("Updated tool {ToolKey} in the collection of {Owner}, with {AddedPictureCount} pictures added and {DeletedPictureCount} deleted.",
            tool.Key, tool.CollectionKey, added.Count, deleted.Count);
    }
}
