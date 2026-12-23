namespace FamkesMakeupCollection.Presentation.Contracts;

/// <summary>A product or tool on the wishlist was bought, or got as a gift: it moves into the collection.</summary>
public record AcquireItemRequest
{
    public required DateOnly PurchaseDate { get; init; }
    public decimal? PurchasePrice { get; init; }
    public PurchaseOrigin? PurchaseOrigin { get; init; }
}
