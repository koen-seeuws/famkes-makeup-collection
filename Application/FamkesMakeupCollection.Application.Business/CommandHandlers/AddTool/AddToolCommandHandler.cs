using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business.Access;
using FamkesMakeupCollection.Application.Business.Pictures;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.AddTool;

public class AddToolCommandHandler : ICommandHandler<AddToolCommand, AddToolCommandReply>
{
    private readonly IRepository<Tool, Guid> _repository;
    private readonly IPictureStorageService _pictureStorage;
    private readonly EditableCollections _editableCollections;
    private readonly TimeProvider _time;
    private readonly ILogger<AddToolCommandHandler> _logger;

    public AddToolCommandHandler(IRepository<Tool, Guid> repository, IPictureStorageService pictureStorage,
        EditableCollections editableCollections, TimeProvider time, ILogger<AddToolCommandHandler> logger)
    {
        _repository = repository;
        _pictureStorage = pictureStorage;
        _editableCollections = editableCollections;
        _time = time;
        _logger = logger;
    }

    public async Task<AddToolCommandReply> HandleAsync(AddToolCommand command, CancellationToken cancellationToken)
    {
        var collectionKey = await _editableCollections.GetKeyAsync(command.CollectionKey, cancellationToken);

        var tool = Tool.Create(
            collectionKey,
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
            thumbnailUrl: command.ThumbnailUrl,
            addedAt: _time.GetUtcNow().UtcDateTime);

        List<Guid> added = [];
        try
        {
            // The images go before the tool: a picture of it always has an image.
            foreach (var content in command.Pictures)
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

            if (command.ThumbnailPictureIndex is { } index)
                tool = tool.SelectThumbnail(added[index]);

            await _repository.SaveAsync(tool, cancellationToken);
        }
        catch
        {
            // Nothing is saved, so nothing refers to the new images.
            await _pictureStorage.TryDeleteAllAsync(tool.CollectionKey, CollectionItemType.Tool, tool.Key, added, _logger);
            throw;
        }

        _logger.LogInformation("Added tool {ToolKey} with {PictureCount} pictures to the collection of {Owner}.",
            tool.Key, added.Count, tool.CollectionKey);

        return new AddToolCommandReply { Key = tool.Key };
    }
}
