namespace FamkesMakeupCollection.Application.Abstractions.Queries.FindProductByBarcode;

/// <summary>
/// The product with this barcode in the external catalog (INCI API), to prefill the product form. Empty when the catalog
/// does not know the barcode.
/// </summary>
/// <exception cref="ArgumentException"><see cref="Barcode"/> is not an EAN or UPC barcode.</exception>
/// <exception cref="Services.CatalogUnavailableException">The catalog is not configured, could not be reached, or was asked too much this month.</exception>
public record FindProductByBarcodeQuery : IQuery<FindProductByBarcodeQueryReply?>
{
    /// <summary>The EAN or UPC barcode, as typed or scanned.</summary>
    public required string Barcode { get; init; }
}
