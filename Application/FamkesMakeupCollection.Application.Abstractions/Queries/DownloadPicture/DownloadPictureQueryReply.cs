namespace FamkesMakeupCollection.Application.Abstractions.Queries.DownloadPicture;

/// <summary>A picture from another website.</summary>
public record DownloadPictureQueryReply
{
    /// <summary>The image itself: a JPEG, PNG or WebP.</summary>
    public required byte[] Content { get; init; }

    /// <summary>The kind of image, e.g. "image/jpeg".</summary>
    public required string ContentType { get; init; }
}
