using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

namespace FamkesMakeupCollection.Application.Abstractions.Queries.DownloadPicture;

/// <summary>
/// The picture at a public URL. It is not added to anything yet: like a picture from the user's device, their browser
/// makes it smaller first.
/// </summary>
/// <remarks>Throws a <see cref="PictureDownloadException"/> when there is no picture that can be added at the URL.</remarks>
public record DownloadPictureQuery : IQuery<DownloadPictureQueryReply>
{
    public required string Url { get; init; }
}
