using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

public partial record Tool
{
    /// <summary>Moves the tool from the wishlist into the collection.</summary>
    public Tool Acquire(DateOnly purchaseDate, decimal? purchasePrice, PurchaseOrigin? purchaseOrigin = null)
    {
        if (Status == CollectionStatus.Owned)
            throw new InvalidOperationException($"Tool '{Name}' is already in the collection.");

        ItemValidation.EnsureValidPrice(purchasePrice, nameof(purchasePrice));

        return ItemValidation.Validated(this with
        {
            Status = CollectionStatus.Owned,
            PurchaseDate = purchaseDate,
            PurchasePrice = purchasePrice,
            PurchaseOrigin = purchaseOrigin
        });
    }
}
