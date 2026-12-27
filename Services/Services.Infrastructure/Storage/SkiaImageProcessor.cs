using System.ComponentModel.DataAnnotations;
using Services.Application.Interfaces.Services;
using SkiaSharp;

namespace Services.Infrastructure.Storage;

public sealed class SkiaImageProcessor : IImageProcessor, IDisposable
{
    public const int ProfilePhotoSize = 512;
    public const long MaxPixels = 40_000_000;

    private const int WebpQuality = 85;

    // Una imagen de 40 megapíxeles ocupa hasta 160 MB al abrirla.
    private readonly SemaphoreSlim _slots = new(2);

    public async Task<ProcessedImage> CreateProfilePhotoAsync(
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        await _slots.WaitAsync(cancellationToken);

        try
        {
            return CreateProfilePhoto(content);
        }
        finally
        {
            _slots.Release();
        }
    }

    public void Dispose()
    {
        _slots.Dispose();
    }

    private static ProcessedImage CreateProfilePhoto(byte[] content)
    {
        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data);

        if (codec is null
            || codec.EncodedFormat is not (
                SKEncodedImageFormat.Jpeg
                or SKEncodedImageFormat.Png
                or SKEncodedImageFormat.Webp))
        {
            throw new ValidationException(
                "La foto debe ser una imagen JPEG, PNG o WebP.");
        }

        if ((long)codec.Info.Width * codec.Info.Height > MaxPixels)
        {
            throw new ValidationException(
                "La foto no puede superar los 40 megapíxeles.");
        }

        using var source = Decode(codec);
        using var colorSpace = SKColorSpace.CreateSrgb();
        using var surface = SKSurface.Create(new SKImageInfo(
            ProfilePhotoSize,
            ProfilePhotoSize,
            SKColorType.Rgba8888,
            SKAlphaType.Premul,
            colorSpace));

        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        ApplyOrientation(canvas, codec.EncodedOrigin);

        var side = Math.Min(source.Width, source.Height);
        var left = (source.Width - side) / 2f;
        var top = (source.Height - side) / 2f;

        canvas.DrawImage(
            source,
            new SKRect(left, top, left + side, top + side),
            new SKRect(0, 0, ProfilePhotoSize, ProfilePhotoSize),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Webp, WebpQuality);

        return new ProcessedImage(encoded.ToArray(), "image/webp");
    }

    private static SKImage Decode(SKCodec codec)
    {
        // JPEG se puede abrir ya reducido, lo que ahorra memoria y tiempo.
        var shortSide = Math.Min(codec.Info.Width, codec.Info.Height);
        var scale = Math.Min(1f, ProfilePhotoSize / (float)shortSide);
        var size = codec.GetScaledDimensions(scale);

        if (Math.Min(size.Width, size.Height) < Math.Min(ProfilePhotoSize, shortSide))
        {
            size = codec.Info.Size;
        }

        using var colorSpace = SKColorSpace.CreateSrgb();
        using var bitmap = new SKBitmap(new SKImageInfo(
            size.Width,
            size.Height,
            SKColorType.Rgba8888,
            SKAlphaType.Premul,
            colorSpace));

        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
        {
            throw new ValidationException("La imagen está dañada o incompleta.");
        }

        bitmap.SetImmutable();
        return SKImage.FromBitmap(bitmap);
    }

    // Los teléfonos guardan la foto acostada y anotan en EXIF cómo girarla.
    private static void ApplyOrientation(SKCanvas canvas, SKEncodedOrigin origin)
    {
        const float size = ProfilePhotoSize;

        var matrix = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, size, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, size, 0, -1, size, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, size, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, size, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, size, -1, 0, size, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, size, 0, 0, 1),
            _ => SKMatrix.Identity
        };

        canvas.Concat(in matrix);
    }
}
