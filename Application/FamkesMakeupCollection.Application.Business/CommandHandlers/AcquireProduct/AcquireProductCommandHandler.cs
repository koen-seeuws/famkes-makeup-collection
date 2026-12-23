using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireProduct;
using FamkesMakeupCollection.Application.Abstractions.Persistence;
using FamkesMakeupCollection.Application.Business.Access;
using FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.AcquireProduct;

public class AcquireProductCommandHandler : ICommandHandler<AcquireProductCommand>
{
    private readonly EditableItems<Product> _editableProducts;
    private readonly IRepository<Product, Guid> _repository;
    private readonly ILogger<AcquireProductCommandHandler> _logger;

    public AcquireProductCommandHandler(EditableItems<Product> editableProducts, IRepository<Product, Guid> repository,
        ILogger<AcquireProductCommandHandler> logger)
    {
        _editableProducts = editableProducts;
        _repository = repository;
        _logger = logger;
    }

    public async Task HandleAsync(AcquireProductCommand command, CancellationToken cancellationToken)
    {
        var product = await _editableProducts.GetAsync(command.Key, cancellationToken);

        product = product.Acquire(command.PurchaseDate, command.PurchasePrice, command.PurchaseOrigin);

        await _repository.SaveAsync(product, cancellationToken);

        _logger.LogInformation("Moved product {ProductKey} from the wishlist to the collection of {Owner}.", product.Key, product.CollectionKey);
    }
}
