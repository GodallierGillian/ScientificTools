using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using ScientificTools.Core.Graphing.Raster;

namespace ScientificTools.Tests.Core;

/// <summary>
/// Tests of <see cref="PngEncoder"/> and of the pixels drawn by <see cref="RasterPlotSurface"/>.
/// </summary>
public sealed class PngEncoderTests
{
    /// <summary>
    /// The file has the expected structure, and its pixels are the ones given.
    /// </summary>
    [Fact]
    public void Encode_WritesAReadableImage()
    {
        const int Width = 37;
        const int Height = 23;
        var random = new Random(1);
        var pixels = new Rgba[Width * Height];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = new Rgba((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256));
        }

        byte[] file = PngEncoder.Encode(pixels, Width, Height);
        Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], file[..8]);
        Assert.Equal(["IHDR", "IDAT", "IEND"], ReadChunks(file).Select(c => c.Type));

        byte[] header = ReadChunks(file).First().Content;
        Assert.Equal(Width, BinaryPrimitives.ReadInt32BigEndian(header));
        Assert.Equal(Height, BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(4)));

        using var zlib = new ZLibStream(new MemoryStream(ReadChunks(file).ElementAt(1).Content), CompressionMode.Decompress);
        using var data = new MemoryStream();
        zlib.CopyTo(data);
        byte[] rows = data.ToArray();
        int stride = (Width * 4) + 1;
        Assert.Equal(stride * Height, rows.Length);
        var decoded = new byte[Width * 4];
        for (int y = 0; y < Height; y++)
        {
            Assert.Equal(2, rows[y * stride]);
            for (int i = 0; i < decoded.Length; i++)
            {
                decoded[i] += rows[(y * stride) + 1 + i];
            }

            for (int x = 0; x < Width; x++)
            {
                Assert.Equal(pixels[(y * Width) + x], new Rgba(decoded[x * 4], decoded[(x * 4) + 1], decoded[(x * 4) + 2], decoded[(x * 4) + 3]));
            }
        }
    }

    /// <summary>
    /// The end of a PNG file is always the same: its checksum is known.
    /// </summary>
    [Fact]
    public void Encode_WritesTheStandardChecksum()
        => Assert.Equal("0000000049454E44AE426082", Convert.ToHexString(PngEncoder.Encode([default], 1, 1)[^12..]));

    /// <summary>
    /// Colors are read and blended as before.
    /// </summary>
    [Fact]
    public void Surface_BlendsColors()
    {
        var surface = new RasterPlotSurface(4, 4);
        surface.FillRectangle(0, 0, 4, 4, "#ffffff");
        surface.FillRectangle(0, 0, 2, 4, "#ff0000", 0.5);
        Assert.Equal(new Rgba(255, 128, 128), surface.GetPixel(0, 0));
        Assert.Equal(new Rgba(255, 255, 255), surface.GetPixel(3, 3));
    }

    private static IEnumerable<(string Type, byte[] Content)> ReadChunks(byte[] file)
    {
        for (int position = 8; position < file.Length;)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(position));
            yield return (Encoding.ASCII.GetString(file, position + 4, 4), file[(position + 8)..(position + 8 + length)]);
            position += length + 12;
        }
    }
}
