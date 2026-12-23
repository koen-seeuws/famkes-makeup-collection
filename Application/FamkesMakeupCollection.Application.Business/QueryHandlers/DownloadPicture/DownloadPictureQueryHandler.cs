using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.DownloadPicture;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Business.QueryHandlers.DownloadPicture;

public class DownloadPictureQueryHandler : IQueryHandler<DownloadPictureQuery, DownloadPictureQueryReply>
{
    private readonly IPictureDownloadService _pictureDownload;

    public DownloadPictureQueryHandler(IPictureDownloadService pictureDownload)
    {
        _pictureDownload = pictureDownload;
    }

    public async Task<DownloadPictureQueryReply> HandleAsync(DownloadPictureQuery query, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(query.Url?.Trim(), UriKind.Absolute, out var url)
            || (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
            throw new PictureDownloadException("Enter the full URL of a picture, starting with https://.");

        var content = await _pictureDownload.DownloadAsync(url, CollectionItemLimits.MaxPictureBytes, cancellationToken);

        // Often the URL of the page a picture is on.
        var contentType = PictureFormat.ContentTypeOf(content)
            ?? throw new PictureDownloadException("That URL is not a JPEG, PNG or WebP picture. Copy the URL of the picture itself, not of the page it is on.");

        return new DownloadPictureQueryReply { Content = content, ContentType = contentType };
    }
}
