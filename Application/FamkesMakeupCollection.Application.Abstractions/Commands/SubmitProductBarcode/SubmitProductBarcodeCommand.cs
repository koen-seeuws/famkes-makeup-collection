namespace FamkesMakeupCollection.Application.Abstractions.Commands.SubmitProductBarcode;

/// <summary>
/// Suggests a product to the catalog (INCI API), after a lookup of its barcode found nothing. The catalog is shared by
/// everyone who uses it, so this is only sent when the user asks for it.
/// </summary>
/// <exception cref="ArgumentException">The barcode is not an EAN or UPC barcode, or the name or brand is missing.</exception>
/// <exception cref="Services.CatalogUnavailableException">The catalog is not configured, could not be reached or refused it.</exception>
public record SubmitProductBarcodeCommand : ICommand
{
    /// <summary>The EAN or UPC barcode, as typed or scanned.</summary>
    public required string Barcode { get; init; }
    public required string Name { get; init; }
    public required string Brand { get; init; }
}
