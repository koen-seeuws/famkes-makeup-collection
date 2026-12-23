namespace FamkesMakeupCollection.Core.Domain;

/// <summary>A picture the owner took or uploaded of an item. The image itself is in the picture storage.</summary>
public record ItemPicture
{
    public required Guid Key { get; init; }

    /// <summary>The kind of image, e.g. "image/jpeg".</summary>
    public required string ContentType { get; init; }
}
