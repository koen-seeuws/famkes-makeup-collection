using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

public partial record Tool
{
    /// <summary>Replaces what is known about the tool, except its pictures.</summary>
    public Tool Update(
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
        string? thumbnailUrl = null)
    {
        return ItemValidation.Validated(this with
        {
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
            ThumbnailUrl = thumbnailUrl
        });
    }
}
