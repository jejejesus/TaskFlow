using System.Buffers.Binary;
using System.ComponentModel.DataAnnotations;
using System.Text;
using Services.Infrastructure.Storage;
using SkiaSharp;

namespace Services.UnitTests.Infrastructure;

public sealed class SkiaImageProcessorTests : IDisposable
{
    private readonly SkiaImageProcessor _sut = new();

    public void Dispose()
    {
        _sut.Dispose();
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg, 1600, 900)]
    [InlineData(SKEncodedImageFormat.Png, 900, 1600)]
    [InlineData(SKEncodedImageFormat.Webp, 100, 60)]
    public async Task Creates_a_square_webp(SKEncodedImageFormat format, int width, int height)
    {
        var result = await _sut.CreateProfilePhotoAsync(
            CreateImage(width, height, format));

        using var codec = SKCodec.Create(SKData.CreateCopy(result.Content));
        Assert.Equal("image/webp", result.ContentType);
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        Assert.Equal(new SKSizeI(512, 512), codec.Info.Size);
    }

    [Fact]
    public async Task Crops_to_the_center()
    {
        // Los costados son azules; el centro cuadrado, de otros colores.
        using var bitmap = new SKBitmap(1200, 600);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Blue);
            canvas.DrawRect(300, 0, 600, 600, new SKPaint { Color = SKColors.Red });
        }

        using var result = await ProcessAsync(Encode(bitmap, SKEncodedImageFormat.Png));

        AssertColor(SKColors.Red, result.GetPixel(10, 256));
        AssertColor(SKColors.Red, result.GetPixel(500, 256));
    }

    // Cada valor de EXIF indica dónde quedó la esquina superior izquierda, que en
    // la imagen de prueba es roja.
    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(2, 1, 0)]
    [InlineData(3, 1, 1)]
    [InlineData(4, 0, 1)]
    [InlineData(5, 0, 0)]
    [InlineData(6, 1, 0)]
    [InlineData(7, 1, 1)]
    [InlineData(8, 0, 1)]
    public async Task Applies_the_exif_orientation(ushort orientation, int column, int row)
    {
        var jpeg = AddExif(CreateImage(800, 800, SKEncodedImageFormat.Jpeg), orientation);

        using var result = await ProcessAsync(jpeg);

        AssertColor(SKColors.Red, result.GetPixel(128 + 256 * column, 128 + 256 * row));
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg, 3200, 1000, 1600, 500)]
    [InlineData(SKEncodedImageFormat.Png, 1000, 3200, 500, 1600)]
    [InlineData(SKEncodedImageFormat.Webp, 100, 60, 100, 60)]
    [InlineData(SKEncodedImageFormat.Png, 4000, 1, 1600, 1)]
    public async Task Preview_reduces_without_cropping(
        SKEncodedImageFormat format, int width, int height, int expectedWidth, int expectedHeight)
    {
        var result = await _sut.CreatePreviewAsync(CreateImage(width, height, format));

        using var codec = SKCodec.Create(SKData.CreateCopy(result.Content));
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        Assert.Equal(new SKSizeI(expectedWidth, expectedHeight), codec.Info.Size);
    }

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(2, 1, 0)]
    [InlineData(3, 1, 1)]
    [InlineData(4, 0, 1)]
    [InlineData(5, 0, 0)]
    [InlineData(6, 1, 0)]
    [InlineData(7, 1, 1)]
    [InlineData(8, 0, 1)]
    public async Task Preview_applies_the_exif_orientation(ushort orientation, int column, int row)
    {
        var jpeg = AddExif(CreateImage(800, 400, SKEncodedImageFormat.Jpeg), orientation);

        var result = await _sut.CreatePreviewAsync(jpeg);

        using var bitmap = SKBitmap.Decode(result.Content);
        var (width, height) = orientation >= 5 ? (400, 800) : (800, 400);
        Assert.Equal(new SKSizeI(width, height), bitmap.Info.Size);
        for (var x = 0; x < 2; x++)
        {
            for (var y = 0; y < 2; y++)
            {
                AssertColor(
                    (x, y) == (column, row) ? SKColors.Red : SKColors.Lime,
                    bitmap.GetPixel(width / 4 + width / 2 * x, height / 4 + height / 2 * y));
            }
        }

        Assert.DoesNotContain("exif", Encoding.Latin1.GetString(result.Content), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Removes_the_metadata()
    {
        var jpeg = AddExif(CreateImage(800, 800, SKEncodedImageFormat.Jpeg), 1);
        Assert.Contains("Exif", Encoding.Latin1.GetString(jpeg));

        var result = await _sut.CreateProfilePhotoAsync(jpeg);

        Assert.DoesNotContain("exif", Encoding.Latin1.GetString(result.Content), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rejects_what_is_not_an_allowed_image()
    {
        var gif = Convert.FromBase64String(
            "R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7");

        await AssertRejectedAsync(gif);
        await AssertRejectedAsync("<svg xmlns=\"http://www.w3.org/2000/svg\"/>"u8.ToArray());
        await AssertRejectedAsync("no es una imagen"u8.ToArray());
    }

    [Fact]
    public async Task Rejects_truncated_images()
    {
        var png = CreateImage(800, 800, SKEncodedImageFormat.Png);

        await AssertRejectedAsync(png[..(png.Length / 2)]);
    }

    [Fact]
    public async Task Rejects_too_many_pixels_without_decoding()
    {
        // Un PNG pequeño cuyo encabezado declara 60 000 × 60 000.
        var png = CreateImage(10, 10, SKEncodedImageFormat.Png);
        BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(16), 60_000);
        BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(20), 60_000);
        BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(29), Crc32(png.AsSpan(12, 17)));

        var exception = await AssertRejectedAsync(png);

        Assert.Contains("megapíxeles", exception.Message);
    }

    private async Task<SKBitmap> ProcessAsync(byte[] content)
    {
        return SKBitmap.Decode((await _sut.CreateProfilePhotoAsync(content)).Content);
    }

    private async Task<ValidationException> AssertRejectedAsync(byte[] content)
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.CreatePreviewAsync(content));

        return await Assert.ThrowsAsync<ValidationException>(
            () => _sut.CreateProfilePhotoAsync(content));
    }

    private static void AssertColor(SKColor expected, SKColor actual)
    {
        Assert.InRange(Math.Abs(expected.Red - actual.Red), 0, 25);
        Assert.InRange(Math.Abs(expected.Green - actual.Green), 0, 25);
        Assert.InRange(Math.Abs(expected.Blue - actual.Blue), 0, 25);
    }

    // Verde, con el cuadrante superior izquierdo rojo.
    private static byte[] CreateImage(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Lime);
            canvas.DrawRect(0, 0, width / 2f, height / 2f, new SKPaint { Color = SKColors.Red });
        }

        return Encode(bitmap, format);
    }

    private static byte[] Encode(SKBitmap bitmap, SKEncodedImageFormat format)
    {
        using var data = bitmap.Encode(format, 95);
        return data.ToArray();
    }

    private static byte[] AddExif(byte[] jpeg, ushort orientation)
    {
        byte[] exif =
        [
            0xFF, 0xE1, 0x00, 0x22,
            .. "Exif\0\0"u8,
            .. "MM"u8, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,
            0x00, 0x01,
            0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01,
            (byte)(orientation >> 8), (byte)orientation, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00
        ];

        return [.. jpeg[..2], .. exif, .. jpeg[2..]];
    }

    private static uint Crc32(ReadOnlySpan<byte> data)
    {
        var crc = 0xFFFFFFFFu;

        foreach (var value in data)
        {
            crc ^= value;

            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }

        return ~crc;
    }
}
