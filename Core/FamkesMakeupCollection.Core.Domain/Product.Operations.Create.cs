using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

public partial record Product
{
    /// <summary>A product that is new in the collection (or on the wishlist) <paramref name="collectionKey"/>.</summary>
    public static Product Create(
        string collectionKey,
        string name,
        string brand,
        ProductCategory category,
        string? type = null,
        string? line = null,
        Guid? colourFamilyKey = null,
        string? shade = null,
        Guid? finishKey = null,
        string? edition = null,
        string? size = null,
        IEnumerable<Guid>? labelKeys = null,
        string? barcode = null,
        int quantity = 1,
        CollectionStatus status = CollectionStatus.Owned,
        UsageStatus? usageStatus = null,
        DateOnly? openedOn = null,
        int? periodAfterOpeningMonths = null,
        DateOnly? expiresOn = null,
        DateOnly? purchaseDate = null,
        decimal? retailPrice = null,
        decimal? purchasePrice = null,
        PurchaseOrigin? purchaseOrigin = null,
        string? notes = null,
        string? thumbnailUrl = null,
        DateTime? addedAt = null)
    {
        return ItemValidation.Validated(new Product
        {
            Key = Guid.NewGuid(),
            CollectionKey = collectionKey,
            Name = name,
            Brand = brand,
            Category = category,
            Type = type,
            Line = line,
            ColourFamilyKey = colourFamilyKey,
            Shade = shade,
            FinishKey = finishKey,
            Edition = edition,
            Size = size,
            LabelKeys = labelKeys?.ToList() ?? [],
            Barcode = barcode,
            Quantity = quantity,
            Status = status,
            UsageStatus = usageStatus,
            OpenedOn = openedOn,
            PeriodAfterOpeningMonths = periodAfterOpeningMonths,
            ExpiresOn = expiresOn,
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
