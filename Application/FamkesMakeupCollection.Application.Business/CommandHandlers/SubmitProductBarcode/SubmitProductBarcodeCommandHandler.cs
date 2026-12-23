using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.SubmitProductBarcode;
using FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;
using FamkesMakeupCollection.Application.Business.Decorators;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Business.CommandHandlers.SubmitProductBarcode;

[NonTransactional]
public sealed class SubmitProductBarcodeCommandHandler(IProductCatalogService catalog) : ICommandHandler<SubmitProductBarcodeCommand>
{
    public Task HandleAsync(SubmitProductBarcodeCommand command, CancellationToken cancellationToken) =>
        catalog.SubmitAsync(new NewCatalogProductDto
        {
            Barcode = Barcode.Parse(command.Barcode),
            Name = command.Name.Trim(),
            Brand = command.Brand.Trim()
        }, cancellationToken);
}
