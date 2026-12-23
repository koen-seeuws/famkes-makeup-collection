using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

namespace FamkesMakeupCollection.Presentation.Server.Theme;

/// <summary>
/// The pictures that decorate the app: one's own from <see cref="ThemeOptions.PicturesPath"/>, named after the slot they
/// are for (e.g. "welcome.png"), or else the built-in ones.
/// </summary>
public sealed class ThemePictures
{
    /// <summary>The places in the app that show a picture. Nothing else is ever looked up on disk.</summary>
    public static readonly IReadOnlyList<string> Slots = ["logo", "welcome", "empty", "wishlist", "not-found", "background"];

    /// <summary>What the files can be called, and what has to be in them. The first one that exists is shown.</summary>
    private static readonly (string Extension, string ContentType)[] Formats =
    [
        (".png", "image/png"),
        (".jpg", "image/jpeg"),
        (".jpeg", "image/jpeg"),
        (".webp", "image/webp"),
        (".gif", "image/gif")
    ];

    /// <summary>Enough to recognise every format.</summary>
    private const int SignatureLength = 12;

    private readonly string? _folder;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ThemePictures> _logger;

    /// <summary>The files that can't be shown. Each is logged once: every page asks for its pictures again.</summary>
    private readonly ConcurrentDictionary<string, bool> _reported = new();

    public ThemePictures(IOptions<ThemeOptions> options, IWebHostEnvironment environment, ILogger<ThemePictures> logger)
    {
        _folder = string.IsNullOrWhiteSpace(options.Value.PicturesPath) ? null : Path.GetFullPath(options.Value.PicturesPath);
        _environment = environment;
        _logger = logger;
    }

    /// <summary>The picture for a slot; the caller disposes its content. Empty when there is no such slot.</summary>
    public ThemePicture? Open(string slot)
    {
        // From here on it is one of the fixed names, so it can't point outside the folder.
        if (!Slots.Contains(slot, StringComparer.Ordinal))
            return null;

        return OpenOwn(slot) ?? OpenBuiltIn(slot);
    }

    private ThemePicture? OpenOwn(string slot)
    {
        if (_folder is null)
            return null;

        foreach (var (extension, contentType) in Formats)
        {
            var path = Path.Combine(_folder, slot + extension);
            if (File.Exists(path) && OpenOwn(path, contentType) is { } picture)
                return picture;
        }

        return null;
    }

    private ThemePicture? OpenOwn(string path, string contentType)
    {
        FileStream? content = null;
        try
        {
            content = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, bufferSize: 81920, useAsync: true);

            Span<byte> signature = stackalloc byte[SignatureLength];
            var length = content.ReadAtLeast(signature, SignatureLength, throwOnEndOfStream: false);
            if (ContentTypeOf(signature[..length]) == contentType)
            {
                _reported.TryRemove(path, out _);
                content.Position = 0;
                return new ThemePicture(content, contentType, File.GetLastWriteTimeUtc(content.SafeFileHandle), content.Length);
            }

            if (_reported.TryAdd(path, true))
                _logger.LogWarning("The picture {Path} is not shown: it is not really of the kind {ContentType}.", path, contentType);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (_reported.TryAdd(path, true))
                _logger.LogWarning(exception, "The picture {Path} is not shown: it could not be read.", path);
        }

        content?.Dispose();
        return null;
    }

    private ThemePicture? OpenBuiltIn(string slot)
    {
        var file = _environment.WebRootFileProvider.GetFileInfo($"theme-default/{slot}.svg");
        return file.Exists ? new ThemePicture(file.CreateReadStream(), "image/svg+xml", file.LastModified, file.Length) : null;
    }

    /// <summary>Recognises the kind of image by its first bytes. Empty when it is anything else.</summary>
    private static string? ContentTypeOf(ReadOnlySpan<byte> content) =>
        content.StartsWith("GIF87a"u8) || content.StartsWith("GIF89a"u8) ? "image/gif" : PictureFormat.ContentTypeOf(content);
}

/// <summary>An opened picture. Whoever opened it disposes its content.</summary>
public sealed record ThemePicture(Stream Content, string ContentType, DateTimeOffset LastModified, long Length);
