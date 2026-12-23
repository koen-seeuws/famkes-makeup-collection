using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

/// <summary>Which picture of which item in which collection, and so where it is stored.</summary>
/// <param name="CollectionId">The collection's key: its owner's account id.</param>
public sealed record PictureLocation(string CollectionId, CollectionItemType ItemType, Guid ItemKey, Guid PictureKey)
{
    /// <summary>The path in the storage, with forward slashes: that of the item's <see cref="PictureFolder"/>/{picture key}.</summary>
    public string Path => $"{new PictureFolder(CollectionId, ItemType, ItemKey).Path}/{PictureKey:D}";
}
