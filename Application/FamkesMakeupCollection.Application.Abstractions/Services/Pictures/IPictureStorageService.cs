namespace FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

/// <summary>
/// Where the images of the owners' own pictures are kept, e.g. a folder on disk or Azure Blob Storage. Every
/// implementation keeps them under the same <see cref="PictureLocation.Path"/>.
/// </summary>
public interface IPictureStorageService
{
    /// <summary>Stores a picture, replacing one that is already there.</summary>
    /// <param name="content">The image, from its current position. Must be seekable, so it can be sent again.</param>
    /// <param name="contentType">The kind of image, e.g. "image/jpeg".</param>
    /// <exception cref="PictureStorageUnavailableException">The picture could not be stored.</exception>
    Task UploadAsync(PictureLocation location, Stream content, string contentType, CancellationToken cancellationToken = default);

    /// <summary>Opens a picture for reading; the caller disposes it. Empty when there is no picture there.</summary>
    /// <exception cref="PictureStorageUnavailableException">The picture could not be read.</exception>
    Task<Stream?> DownloadAsync(PictureLocation location, CancellationToken cancellationToken = default);

    /// <summary>Deletes a picture. Does nothing when there is no picture there.</summary>
    /// <exception cref="PictureStorageUnavailableException">The picture could not be deleted.</exception>
    Task DeleteAsync(PictureLocation location, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes everything in an item's folder, also images the collection doesn't know (anymore). Does nothing when there
    /// is no such folder.
    /// </summary>
    /// <exception cref="PictureStorageUnavailableException">
    /// Not everything could be deleted. Some pictures may be gone already; it can simply be tried again.
    /// </exception>
    Task DeleteFolderAsync(PictureFolder folder, CancellationToken cancellationToken = default);
}
