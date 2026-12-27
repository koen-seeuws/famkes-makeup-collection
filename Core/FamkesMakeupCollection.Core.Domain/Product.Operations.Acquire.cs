using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

public partial record Product
{
    /// <summary>Moves the product from the wishlist into the collection. It is in use from then on, unless that is changed.</summary>
    public Product Acquire(DateOnly purchaseDate, decimal? purchasePrice, PurchaseOrigin? purchaseOrigin = null)
    {
        if (Status == CollectionStatus.Owned)
            throw new InvalidOperationException($"Product '{Name}' is already in the collection.");

        ItemValidation.EnsureValidPrice(purchasePrice, nameof(purchasePrice));

        return ItemValidation.Validated(this with
        {
            Status = CollectionStatus.Owned,
            UsageStatus = Abstractions.UsageStatus.InUse,
            PurchaseDate = purchaseDate,
            PurchasePrice = purchasePrice,
            PurchaseOrigin = purchaseOrigin
        });
    }
}
