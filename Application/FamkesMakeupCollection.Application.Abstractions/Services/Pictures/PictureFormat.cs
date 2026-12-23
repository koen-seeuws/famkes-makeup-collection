namespace FamkesMakeupCollection.Application.Abstractions.Services.Pictures;

/// <summary>
/// The kinds of images that can be added. Recognised by their first bytes, not by what the uploader calls them, so
/// nothing a browser would run (e.g. HTML or SVG) can be stored and served as a picture.
/// </summary>
public static class PictureFormat
{
    /// <summary>The content type of a JPEG, PNG or WebP image. Empty when it is anything else.</summary>
    public static string? ContentTypeOf(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
            return "image/jpeg";

        if (content.StartsWith((ReadOnlySpan<byte>)[0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]))
            return "image/png";

        // "RIFF", the file size in 4 bytes, "WEBP".
        if (content.Length >= 12 && content.StartsWith("RIFF"u8) && content[8..].StartsWith("WEBP"u8))
            return "image/webp";

        return null;
    }
}
