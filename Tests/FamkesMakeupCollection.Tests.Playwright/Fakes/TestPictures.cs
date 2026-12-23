using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Hashing;
using System.Text;

namespace FamkesMakeupCollection.Tests.Playwright.Fakes;

/// <summary>Small PNG pictures of a single colour.</summary>
public static class TestPictures
{
    /// <summary>A website with pictures. In the browser each of them is <see cref="Red"/>.</summary>
    public const string Host = "pictures.example.com";

    public static byte[] Red { get; } = Png(200, 40, 40);
    public static byte[] Green { get; } = Png(40, 200, 40);
    public static byte[] Blue { get; } = Png(40, 40, 200);

    /// <summary>A file to choose in a file input.</summary>
    public static FilePayload File(string name, byte[] picture) => new() { Name = name, MimeType = "image/png", Buffer = picture };

    private static byte[] Png(byte red, byte green, byte blue, int width = 60, int height = 80)
    {
        // Every row starts with the filter it uses: 0, none.
        byte[] row = [0, .. Enumerable.Repeat(new[] { red, green, blue }, width).SelectMany(pixel => pixel)];
        using var pixels = new MemoryStream();
        using (var zlib = new ZLibStream(pixels, CompressionLevel.Fastest, leaveOpen: true))
            for (var y = 0; y < height; y++)
                zlib.Write(row);

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8; // bits per colour
        header[9] = 2; // red, green and blue

        return [0x89, .. "PNG\r\n"u8, 0x1A, (byte)'\n', .. Chunk("IHDR", header), .. Chunk("IDAT", pixels.ToArray()), .. Chunk("IEND", [])];
    }

    private static byte[] Chunk(string type, byte[] data)
    {
        byte[] content = [.. Encoding.ASCII.GetBytes(type), .. data];
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        var checksum = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(checksum, Crc32.HashToUInt32(content));
        return [.. length, .. content, .. checksum];
    }
}
