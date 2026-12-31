using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business.Access;
using FamkesMakeupCollection.Application.Business.Pictures;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.AddProduct;

public class AddProductCommandHandler : ICommandHandler<AddProductCommand, AddProductCommandReply>
{
    private readonly IRepository<Product, Guid> _repository;
    private readonly IPictureStorageService _pictureStorage;
    private readonly EditableCollections _editableCollections;
    private readonly TimeProvider _time;
    private readonly ILogger<AddProductCommandHandler> _logger;

    public AddProductCommandHandler(IRepository<Product, Guid> repository, IPictureStorageService pictureStorage,
        EditableCollections editableCollections, TimeProvider time, ILogger<AddProductCommandHandler> logger)
    {
        _repository = repository;
        _pictureStorage = pictureStorage;
        _editableCollections = editableCollections;
        _time = time;
        _logger = logger;
    }

    public async Task<AddProductCommandReply> HandleAsync(AddProductCommand command, CancellationToken cancellationToken)
    {
        var collectionKey = await _editableCollections.GetKeyAsync(command.CollectionKey, cancellationToken);

        var product = Product.Create(
            collectionKey,
            name: command.Name,
            brand: command.Brand,
            category: command.Category,
            type: command.Type,
            line: command.Line,
            colourFamilyKey: command.ColourFamilyKey,
            shade: command.Shade,
            finishKey: command.FinishKey,
            edition: command.Edition,
            size: command.Size,
            labelKeys: command.LabelKeys,
            barcode: command.Barcode,
            quantity: command.Quantity,
            status: command.Status,
            usageStatus: command.UsageStatus,
            openedOn: command.OpenedOn,
            periodAfterOpeningMonths: command.PeriodAfterOpeningMonths,
            expiresOn: command.ExpiresOn,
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
            // The images go before the product: a picture of it always has an image.
            foreach (var content in command.Pictures)
            {
                // The validator only lets pictures through.
                var contentType = PictureFormat.ContentTypeOf(content)!;
                product = product.AddPicture(contentType);
                var pictureKey = product.Pictures.All[^1].Key;
                added.Add(pictureKey);

                using var image = new MemoryStream(content, writable: false);
                await _pictureStorage.UploadAsync(new PictureLocation(product.CollectionKey, CollectionItemType.Product, product.Key, pictureKey),
                    image, contentType, cancellationToken);
            }

            if (command.ThumbnailPictureIndex is { } index)
                product = product.SelectThumbnail(added[index]);

            await _repository.SaveAsync(product, cancellationToken);
        }
        catch
        {
            // Nothing is saved, so nothing refers to the new images.
            await _pictureStorage.TryDeleteAllAsync(product.CollectionKey, CollectionItemType.Product, product.Key, added, _logger);
            throw;
        }

        _logger.LogInformation("Added product {ProductKey} with {PictureCount} pictures to the collection of {Owner}.",
            product.Key, added.Count, product.CollectionKey);

        return new AddProductCommandReply { Key = product.Key };
    }
}
