namespace FamkesMakeupCollection.Core.Domain;

public static partial class CollectionItemOperations
{
    /// <summary>
    /// Deletes some of the item's own pictures; when the thumbnail is one of them, the thumbnail URL is used again. Ones
    /// the item doesn't have (any more) are skipped, e.g. because they were deleted in another tab.
    /// </summary>
    public static TItem DeletePictures<TItem>(this TItem item, IReadOnlyCollection<Guid> pictureKeys) where TItem : CollectionItem =>
        item with { Pictures = item.Pictures.Remove(pictureKeys) };
}
