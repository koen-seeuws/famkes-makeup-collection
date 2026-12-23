namespace FamkesMakeupCollection.Core.Domain;

public static partial class CollectionItemOperations
{
    /// <summary>
    /// Makes one of the item's own pictures its thumbnail, or goes back to its thumbnail URL when
    /// <paramref name="pictureKey"/> is empty. The URL itself is kept either way.
    /// </summary>
    public static TItem SelectThumbnail<TItem>(this TItem item, Guid? pictureKey) where TItem : CollectionItem =>
        item with { Pictures = item.Pictures.SelectThumbnail(pictureKey) };
}
