using System.Buffers.Binary;
using System.IO.Compression;

namespace ScientificTools.Core.Graphing.Raster;

/// <summary>
/// A color with 8 bits per channel.
/// </summary>
/// <param name="R">The red channel.</param>
/// <param name="G">The green channel.</param>
/// <param name="B">The blue channel.</param>
/// <param name="A">The opacity.</param>
internal readonly record struct Rgba(byte R, byte G, byte B, byte A = 255);

/// <summary>
/// Writes PNG images with the .NET library only (ISO/IEC 15948, 8-bit RGBA, no interlacing).
/// </summary>
internal static class PngEncoder
{
    private const int BytesPerPixel = 4;
    private const byte UpFilter = 2;

    private static readonly uint[] CrcTable = CreateCrcTable();

    /// <summary>
    /// Encodes an image.
    /// </summary>
    /// <param name="pixels">The pixels, row by row.</param>
    /// <param name="width">The width of the image, in pixels.</param>
    /// <param name="height">The height of the image, in pixels.</param>
    /// <returns>The PNG file content.</returns>
    public static byte[] Encode(ReadOnlySpan<Rgba> pixels, int width, int height)
    {
        using var file = new MemoryStream();
        file.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);

        // Bit depth 8, color type 6 (RGBA), then the default compression, filter and interlace methods.
        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], height);
        header[8] = 8;
        header[9] = 6;
        WriteChunk(file, "IHDR"u8, header);

        using var data = new MemoryStream();
        using (var zlib = new ZLibStream(data, CompressionLevel.Optimal, leaveOpen: true))
        {
            // The rows of a graph look like the previous one: storing the difference makes the file smaller.
            int stride = width * BytesPerPixel;
            byte[] previous = new byte[stride];
            byte[] current = new byte[stride];
            byte[] line = new byte[stride + 1];
            line[0] = UpFilter;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Rgba pixel = pixels[(y * width) + x];
                    int offset = x * BytesPerPixel;
                    current[offset] = pixel.R;
                    current[offset + 1] = pixel.G;
                    current[offset + 2] = pixel.B;
                    current[offset + 3] = pixel.A;
                }

                for (int i = 0; i < stride; i++)
                {
                    line[i + 1] = unchecked((byte)(current[i] - previous[i]));
                }

                zlib.Write(line);
                (previous, current) = (current, previous);
            }
        }

        WriteChunk(file, "IDAT"u8, data.GetBuffer().AsSpan(0, (int)data.Length));
        WriteChunk(file, "IEND"u8, []);
        return file.ToArray();
    }

    private static void WriteChunk(Stream file, ReadOnlySpan<byte> type, ReadOnlySpan<byte> content)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, content.Length);
        file.Write(number);
        file.Write(type);
        file.Write(content);
        BinaryPrimitives.WriteUInt32BigEndian(number, ~UpdateCrc(UpdateCrc(uint.MaxValue, type), content));
        file.Write(number);
    }

    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            crc = CrcTable[(byte)(crc ^ value)] ^ (crc >> 8);
        }

        return crc;
    }

    private static uint[] CreateCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            uint value = i;
            for (int bit = 0; bit < 8; bit++)
            {
                value = (value & 1) != 0 ? 0xEDB88320 ^ (value >> 1) : value >> 1;
            }

            table[i] = value;
        }

        return table;
    }
}
