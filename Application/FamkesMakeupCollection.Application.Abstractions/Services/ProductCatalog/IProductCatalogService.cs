namespace FamkesMakeupCollection.Application.Abstractions.Services.ProductCatalog;

/// <summary>
/// An external catalog (INCI API) that knows which product a barcode belongs to. Looking one up is a query of its own
/// (see <see cref="Queries.FindProductByBarcode.FindProductByBarcodeQuery"/>).
/// </summary>
public interface IProductCatalogService
{
    /// <summary>
    /// Suggests a product the catalog does not know yet. It is reviewed there first, so it is not found right away.
    /// </summary>
    /// <exception cref="CatalogUnavailableException">The catalog is not configured, could not be reached or refused the product.</exception>
    Task SubmitAsync(NewCatalogProductDto product, CancellationToken cancellationToken = default);
}
