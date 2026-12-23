using FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;

namespace FamkesMakeupCollection.Infrastructure.InciApi;

/// <summary>Suggests products to INCI API.</summary>
internal sealed class InciApiCatalogService(InciApiClient inciApi) : IProductCatalogService
{
    public Task SubmitAsync(NewCatalogProductDto product, CancellationToken cancellationToken = default) =>
        inciApi.SubmitProductAsync(new InciApiSubmission(product.Barcode.Value, product.Name, product.Brand), cancellationToken);
}
