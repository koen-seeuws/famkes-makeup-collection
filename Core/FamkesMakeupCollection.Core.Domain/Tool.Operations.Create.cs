using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

public partial record Tool
{
    /// <summary>A tool that is new in the collection (or on the wishlist) <paramref name="collectionKey"/>.</summary>
    public static Tool Create(
        string collectionKey,
        string name,
        ToolType type = ToolType.Brush,
        string? brand = null,
        string? model = null,
        string? colour = null,
        int quantity = 1,
        ItemCondition condition = ItemCondition.Good,
        CollectionStatus status = CollectionStatus.Owned,
        DateOnly? purchaseDate = null,
        decimal? retailPrice = null,
        decimal? purchasePrice = null,
        PurchaseOrigin? purchaseOrigin = null,
        string? notes = null,
        string? thumbnailUrl = null,
        DateTime? addedAt = null)
    {
        return ItemValidation.Validated(new Tool
        {
            Key = Guid.NewGuid(),
            CollectionKey = collectionKey,
            Name = name,
            Type = type,
            Brand = brand,
            Model = model,
            Colour = colour,
            Quantity = quantity,
            Condition = condition,
            Status = status,
            PurchaseDate = purchaseDate,
            RetailPrice = retailPrice,
            PurchasePrice = purchasePrice,
            PurchaseOrigin = purchaseOrigin,
            Notes = notes,
            ThumbnailUrl = thumbnailUrl,
            AddedAt = addedAt
        });
    }
}
