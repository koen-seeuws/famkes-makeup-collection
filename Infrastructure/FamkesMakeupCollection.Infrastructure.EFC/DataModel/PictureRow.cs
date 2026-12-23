namespace FamkesMakeupCollection.Infrastructure.EFC.DataModel;

/// <summary>
/// The columns of the owner's own pictures of products and tools. The images themselves are in the picture storage.
/// </summary>
public abstract class PictureRow
{
    public int Id { get; set; }

    /// <summary>The domain key of the picture (unique).</summary>
    public required Guid Key { get; set; }

    public required string ContentType { get; set; }

    /// <summary>Whether the owner chose it as the item's thumbnail, instead of the item's thumbnail URL.</summary>
    public bool IsThumbnail { get; set; }

    /// <summary>Preserves the order the pictures were added in.</summary>
    public int Position { get; set; }
}
