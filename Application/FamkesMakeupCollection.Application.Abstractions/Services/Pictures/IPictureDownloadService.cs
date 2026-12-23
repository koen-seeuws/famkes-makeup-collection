namespace FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

/// <summary>Downloads pictures from other websites, so their owner can add a copy to an item.</summary>
public interface IPictureDownloadService
{
    /// <summary>
    /// Downloads what is at a URL on the public internet. Whether that is a picture is for the caller to check.
    /// </summary>
    /// <param name="url">An absolute http(s) URL.</param>
    /// <param name="maxBytes">Anything larger is refused, without downloading more than this.</param>
    /// <exception cref="PictureDownloadException">It could not be downloaded, or is too large.</exception>
    Task<byte[]> DownloadAsync(Uri url, int maxBytes, CancellationToken cancellationToken = default);
}
