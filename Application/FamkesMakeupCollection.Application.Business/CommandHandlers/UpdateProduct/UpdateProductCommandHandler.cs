using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateProduct;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business.Access;
using FamkesMakeupCollection.Application.Business.Pictures;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.UpdateProduct;

public class UpdateProductCommandHandler : ICommandHandler<UpdateProductCommand>
{
    private readonly EditableItems<Product> _editableProducts;
    private readonly IRepository<Product, Guid> _repository;
    private readonly IPictureStorageService _pictureStorage;
    private readonly ILogger<UpdateProductCommandHandler> _logger;

    public UpdateProductCommandHandler(EditableItems<Product> editableProducts, IRepository<Product, Guid> repository,
        IPictureStorageService pictureStorage, ILogger<UpdateProductCommandHandler> logger)
    {
        _editableProducts = editableProducts;
        _repository = repository;
        _pictureStorage = pictureStorage;
        _logger = logger;
    }

    public async Task HandleAsync(UpdateProductCommand command, CancellationToken cancellationToken)
    {
        var product = await _editableProducts.GetAsync(command.Key, cancellationToken);

        product = product.Update(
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
            thumbnailUrl: command.ThumbnailUrl);

        // Before adding any: that makes room when the item has the most pictures it can have.
        var deleted = command.Pictures.Deleted.Where(product.Pictures.Contains).Distinct().ToList();
        product = product.DeletePictures(deleted);

        List<Guid> added = [];
        try
        {
            // The images go before the product: a picture of it always has an image.
            foreach (var content in command.Pictures.Added)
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

            if (command.Pictures.Thumbnail is { } thumbnail)
                product = product.SelectThumbnail(thumbnail.AddedIndex is { } index ? added[index] : thumbnail.PictureKey);

            await _repository.SaveAsync(product, cancellationToken);

            // Last, as this can't be undone, and not stopped halfway when the browser goes away. When it fails, the
            // transaction is rolled back and the pictures are still there to delete again.
            await _pictureStorage.DeleteAllAsync(product.CollectionKey, CollectionItemType.Product, product.Key, deleted, CancellationToken.None);
        }
        catch
        {
            // Nothing is saved, so nothing refers to the new images.
            await _pictureStorage.TryDeleteAllAsync(product.CollectionKey, CollectionItemType.Product, product.Key, added, _logger);
            throw;
        }

        _logger.LogInformation("Updated product {ProductKey} in the collection of {Owner}, with {AddedPictureCount} pictures added and {DeletedPictureCount} deleted.",
            product.Key, product.CollectionKey, added.Count, deleted.Count);
    }
}
