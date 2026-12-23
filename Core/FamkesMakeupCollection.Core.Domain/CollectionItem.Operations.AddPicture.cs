namespace FamkesMakeupCollection.Core.Domain;

public static partial class CollectionItemOperations
{
    /// <summary>Adds a picture the owner took of the item, with a new key, as the last one of its pictures.</summary>
    public static TItem AddPicture<TItem>(this TItem item, string contentType) where TItem : CollectionItem =>
        item with { Pictures = item.Pictures.Add(new ItemPicture { Key = Guid.NewGuid(), ContentType = contentType }) };
}
