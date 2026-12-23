using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteProduct;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Business.Access;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.DeleteProduct;

public class DeleteProductCommandHandler : ICommandHandler<DeleteProductCommand>
{
    private readonly EditableItems<Product> _editableProducts;
    private readonly IRepository<Product, Guid> _repository;
    private readonly IPictureStorageService _pictureStorage;
    private readonly ILogger<DeleteProductCommandHandler> _logger;

    public DeleteProductCommandHandler(EditableItems<Product> editableProducts, IRepository<Product, Guid> repository,
        IPictureStorageService pictureStorage, ILogger<DeleteProductCommandHandler> logger)
    {
        _editableProducts = editableProducts;
        _repository = repository;
        _pictureStorage = pictureStorage;
        _logger = logger;
    }

    public async Task HandleAsync(DeleteProductCommand command, CancellationToken cancellationToken)
    {
        var product = await _editableProducts.GetAsync(command.Key, cancellationToken);

        await _repository.DeleteAsync(product, cancellationToken);

        // Last, as this can't be undone, and not stopped halfway when the browser goes away. When it fails, the
        // transaction is rolled back and the product is still there to delete again.
        await _pictureStorage.DeleteFolderAsync(new PictureFolder(product.CollectionKey, CollectionItemType.Product, product.Key),
            CancellationToken.None);

        _logger.LogInformation("Deleted product {ProductKey} and its pictures from the collection of {Owner}.", product.Key, product.CollectionKey);
    }
}
