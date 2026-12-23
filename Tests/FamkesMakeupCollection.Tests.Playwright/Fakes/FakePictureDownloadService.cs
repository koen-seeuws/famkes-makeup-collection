using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

namespace FamkesMakeupCollection.Tests.Playwright.Fakes;

/// <summary>Stands in for other websites: the real service refuses to download from this computer, where tests run.</summary>
public sealed class FakePictureDownloadService : IPictureDownloadService
{
    public const string PictureUrl = $"https://{TestPictures.Host}/swatch.png";

    /// <summary>A URL of a page, rather than of a picture.</summary>
    public const string PageUrl = $"https://{TestPictures.Host}/swatch.html";

    /// <summary>Nothing can be downloaded here.</summary>
    public const string MissingUrl = $"https://{TestPictures.Host}/missing.png";

    public Task<byte[]> DownloadAsync(Uri url, int maxBytes, CancellationToken cancellationToken = default) => url.AbsoluteUri switch
    {
        PictureUrl => Task.FromResult(TestPictures.Blue),
        PageUrl => Task.FromResult("<html></html>"u8.ToArray()),
        _ => throw new PictureDownloadException("That picture could not be downloaded.")
    };
}
