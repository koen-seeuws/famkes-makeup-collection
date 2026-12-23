namespace FamkesMakeupCollection.Application.Abstractions.Queries.GetMyPicture;

public record GetMyPictureQueryReply
{
    /// <summary>The image; the caller disposes it.</summary>
    public required Stream Content { get; init; }

    /// <summary>The kind of image, e.g. "image/jpeg".</summary>
    public required string ContentType { get; init; }
}
