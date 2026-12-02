using System.Buffers.Binary;

namespace Bunlay.Core.Characters;

/// <summary>Reads the size of a PNG file from its header.</summary>
public static class PngInfo
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Reads the image size from the file header.</summary>
    /// <returns>The width and the height in pixels.</returns>
    /// <exception cref="InvalidDataException">The file is not a PNG file.</exception>
    public static (int Width, int Height) ReadSize(string path)
    {
        Span<byte> header = stackalloc byte[24];
        using FileStream stream = File.OpenRead(path);
        try
        {
            stream.ReadExactly(header);
        }
        catch (EndOfStreamException)
        {
            throw new InvalidDataException($"'{path}' is too short to be a PNG file.");
        }

        // A PNG starts with an 8-byte signature. The first chunk must be
        // IHDR, which holds the width and the height as big-endian numbers.
        if (!header[..8].SequenceEqual(Signature))
        {
            throw new InvalidDataException($"'{path}' is not a PNG file.");
        }
        if (header[12] != 'I' || header[13] != 'H' || header[14] != 'D' || header[15] != 'R')
        {
            throw new InvalidDataException($"'{path}' has no IHDR chunk where PNG requires it.");
        }

        int width = BinaryPrimitives.ReadInt32BigEndian(header[16..20]);
        int height = BinaryPrimitives.ReadInt32BigEndian(header[20..24]);
        return (width, height);
    }
}
