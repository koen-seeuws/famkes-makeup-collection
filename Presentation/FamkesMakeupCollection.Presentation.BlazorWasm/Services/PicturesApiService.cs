using Microsoft.AspNetCore.Components;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Services;

/// <summary>Calls the server's <c>PicturesController</c> (<c>api/pictures</c>): the owner's own pictures of an item.</summary>
public sealed class PicturesApiService(HttpClient http, NavigationManager navigation) : ApiServiceBase(http, navigation)
{
    /// <summary>Where the browser finds a picture, for an <c>img</c> element.</summary>
    public static string UrlOf(CollectionItemType itemType, Guid itemKey, Guid pictureKey) =>
        $"api/pictures/{itemType}/{itemKey}/{pictureKey}";

    /// <summary>The image itself, e.g. to add it to another item too.</summary>
    public Task<byte[]> GetPictureAsync(CollectionItemType itemType, Guid itemKey, Guid pictureKey,
        CancellationToken cancellationToken = default) =>
        GetFileAsync(UrlOf(itemType, itemKey, pictureKey), cancellationToken);

    /// <summary>
    /// Downloads the JPEG, PNG or WebP picture at a public URL through the server, as other websites rarely let the
    /// browser read their pictures. It is not added to an item yet.
    /// </summary>
    /// <exception cref="ArgumentException">There is no picture that can be added at the URL.</exception>
    public async Task<DownloadedPicture> DownloadPictureAsync(string url, CancellationToken cancellationToken = default)
    {
        var (content, contentType) = await PostForFileAsync("api/pictures/download", new DownloadPictureRequest { Url = url }, cancellationToken);
        var name = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? Path.GetFileName(uri.LocalPath) : null;
        return new DownloadedPicture(string.IsNullOrEmpty(name) ? url : name, content, contentType);
    }
}
