namespace FamkesMakeupCollection.Presentation.Contracts.Products;

/// <summary>Suggests a product whose barcode the catalog (INCI API) does not know yet.</summary>
public record SubmitProductBarcodeRequest
{
    public required string Barcode { get; init; }
    public required string Name { get; init; }
    public required string Brand { get; init; }
}
