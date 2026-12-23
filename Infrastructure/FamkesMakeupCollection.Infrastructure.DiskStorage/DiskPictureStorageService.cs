using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

namespace FamkesMakeupCollection.Infrastructure.DiskStorage;

/// <summary>Keeps each picture as a file, named by its <see cref="PictureLocation.Path"/>, in a folder on disk.</summary>
internal sealed class DiskPictureStorageService : IPictureStorageService
{
    private readonly string _rootFolder;
    private readonly ILogger<DiskPictureStorageService> _logger;

    public DiskPictureStorageService(IOptions<DiskStorageOptions> options, ILogger<DiskPictureStorageService> logger)
    {
        _rootFolder = Path.GetFullPath(options.Value.Path!);
        _logger = logger;

        _logger.LogInformation("Pictures are kept in {Folder}.", _rootFolder);
    }

    // The content type is not kept: files don't have one, and the collection knows it.
    public async Task UploadAsync(PictureLocation location, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        var path = FullPathOf(location.Path);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            await using var file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true);
            await content.CopyToAsync(file, cancellationToken);
        }
        catch (Exception exception)
        {
            // Don't leave half a picture behind, e.g. when the disk is full.
            TryDelete(path);

            if (IsDiskProblem(exception))
                throw Unavailable(exception, path, "The picture could not be saved. Try again later.");
            throw;
        }
    }

    public Task<Stream?> DownloadAsync(PictureLocation location, CancellationToken cancellationToken = default)
    {
        var path = FullPathOf(location.Path);

        try
        {
            return Task.FromResult<Stream?>(
                new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, bufferSize: 81920, useAsync: true));
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return Task.FromResult<Stream?>(null);
        }
        catch (Exception exception) when (IsDiskProblem(exception))
        {
            throw Unavailable(exception, path, "The picture could not be loaded. Try again later.");
        }
    }

    public Task DeleteAsync(PictureLocation location, CancellationToken cancellationToken = default)
    {
        var path = FullPathOf(location.Path);

        try
        {
            File.Delete(path);
        }
        catch (DirectoryNotFoundException)
        {
            return Task.CompletedTask;
        }
        catch (Exception exception) when (IsDiskProblem(exception))
        {
            throw Unavailable(exception, path, "The picture could not be deleted. Try again later.");
        }

        DeleteFolderWhenEmpty(Path.GetDirectoryName(path)!);
        return Task.CompletedTask;
    }

    public Task DeleteFolderAsync(PictureFolder folder, CancellationToken cancellationToken = default)
    {
        var path = FullPathOf(folder.Path);

        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
        }
        catch (Exception exception) when (IsDiskProblem(exception))
        {
            throw Unavailable(exception, path, "The pictures could not be deleted. Try again later.");
        }

        return Task.CompletedTask;
    }

    private string FullPathOf(string storagePath) => Path.Combine([_rootFolder, .. storagePath.Split('/')]);

    /// <summary>Tidies up the folder of an item without pictures. Leaving it behind does no harm.</summary>
    private void DeleteFolderWhenEmpty(string folder)
    {
        try
        {
            if (!Directory.EnumerateFileSystemEntries(folder).Any())
                Directory.Delete(folder);
        }
        catch (Exception exception) when (IsDiskProblem(exception))
        {
            _logger.LogDebug(exception, "The empty folder {Folder} could not be deleted.", folder);
        }
    }

    private void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (DirectoryNotFoundException)
        {
            // Then there is no half a picture either.
        }
        catch (Exception exception) when (IsDiskProblem(exception))
        {
            _logger.LogWarning(exception, "The unfinished picture {Path} could not be deleted.", path);
        }
    }

    private static bool IsDiskProblem(Exception exception) => exception is IOException or UnauthorizedAccessException;

    private PictureStorageUnavailableException Unavailable(Exception exception, string path, string message)
    {
        _logger.LogError(exception, "The picture storage on disk failed for {Path}.", path);
        return new PictureStorageUnavailableException(message, exception);
    }
}
