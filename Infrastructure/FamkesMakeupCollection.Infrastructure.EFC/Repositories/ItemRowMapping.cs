using System.Collections.Immutable;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;
using Domain = FamkesMakeupCollection.Core.Domain;

namespace FamkesMakeupCollection.Infrastructure.EFC.Repositories;

/// <summary>Maps what the rows of products and tools have in common.</summary>
internal static class ItemRowMapping
{
    /// <summary>
    /// Makes the tracked rows match the item's pictures: removes rows of deleted pictures, adds rows for new ones, and
    /// updates every row (including its position).
    /// </summary>
    public static void SynchronisePictures<TPicture>(List<TPicture> rows, Domain.ItemPictures pictures,
        Func<Domain.ItemPicture, TPicture> create)
        where TPicture : PictureRow
    {
        var existing = rows.ToDictionary(r => r.Key);

        // Deleted: removing from the required relationship makes EF delete the orphaned row.
        rows.RemoveAll(r => !pictures.Contains(r.Key));

        for (var position = 0; position < pictures.All.Count; position++)
        {
            var picture = pictures.All[position];

            if (!existing.TryGetValue(picture.Key, out var row))
            {
                // Added
                row = create(picture);
                rows.Add(row);
            }

            row.ContentType = picture.ContentType;
            row.IsThumbnail = picture.Key == pictures.ThumbnailKey;
            row.Position = position;
        }
    }

    public static Domain.ItemPictures ToItemPictures(IReadOnlyCollection<PictureRow> rows) => new()
    {
        All = rows
            .OrderBy(p => p.Position)
            .Select(p => new Domain.ItemPicture { Key = p.Key, ContentType = p.ContentType })
            .ToImmutableList(),
        ThumbnailKey = rows.FirstOrDefault(p => p.IsThumbnail)?.Key
    };

    public static void ApplyCommon(CollectionItem row, int quantity, CollectionStatus status, DateOnly? purchaseDate,
        decimal? retailPrice, decimal? purchasePrice, PurchaseOrigin? purchaseOrigin, string? notes, string? thumbnailUrl)
    {
        row.Quantity = quantity;
        row.Status = status;
        row.PurchaseDate = purchaseDate;
        row.RetailPrice = retailPrice;
        row.PurchasePrice = purchasePrice;
        row.PurchaseOrigin = purchaseOrigin;
        row.Notes = notes;
        row.ThumbnailUrl = thumbnailUrl;
    }
}
