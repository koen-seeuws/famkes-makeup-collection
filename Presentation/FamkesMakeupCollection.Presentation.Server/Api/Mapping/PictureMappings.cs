using FamkesMakeupCollection.Application.Abstractions.Commands;
using FamkesMakeupCollection.Presentation.Contracts.Pictures;

namespace FamkesMakeupCollection.Presentation.Server.Api.Mapping;

/// <summary>Reads the pictures sent along with an item, and turns what changes about its pictures into what the command changes.</summary>
internal static class PictureMappings
{
    /// <summary>What changes about an item's pictures, with <paramref name="added"/> as the new ones, sent along as files.</summary>
    public static PictureChanges ToPictureChanges(this PictureChangesRequest? changes, IReadOnlyList<byte[]> added) => new()
    {
        Added = added,
        Deleted = changes?.Deleted ?? [],
        Thumbnail = changes?.Thumbnail is { } thumbnail
            ? new ThumbnailChoice { PictureKey = thumbnail.PictureKey, AddedIndex = thumbnail.AddedIndex }
            : null
    };

    /// <summary>The files sent along with a request. Empty when there are none.</summary>
    public static async Task<IReadOnlyList<byte[]>> ReadAllAsync(this IReadOnlyList<IFormFile>? files, CancellationToken cancellationToken)
    {
        List<byte[]> contents = [];
        foreach (var file in files ?? [])
            contents.Add(await ReadAsync(file, cancellationToken));

        return contents;
    }

    private static async Task<byte[]> ReadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var content = new byte[file.Length];
        await using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(content, cancellationToken);
        return content;
    }
}
