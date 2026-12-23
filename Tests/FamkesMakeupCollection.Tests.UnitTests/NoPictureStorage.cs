using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>For tests that are not about pictures.</summary>
internal sealed class NoPictureStorage : IPictureStorageService
{
    public Task UploadAsync(PictureLocation location, Stream content, string contentType, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<Stream?> DownloadAsync(PictureLocation location, CancellationToken cancellationToken = default) => Task.FromResult<Stream?>(null);

    public Task DeleteAsync(PictureLocation location, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task DeleteFolderAsync(PictureFolder folder, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
