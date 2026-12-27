using System.ComponentModel.DataAnnotations;
using Services.Application.Interfaces.Services;
using SkiaSharp;

namespace Services.Infrastructure.Storage;

public sealed class SkiaImageProcessor : IImageProcessor, IDisposable
{
    public const int ProfilePhotoSize = 512;
    public const int PreviewMaxSide = 1600;
    public const long MaxPixels = 40_000_000;

    private const int WebpQuality = 85;

    // Una imagen de 40 megapíxeles ocupa hasta 160 MB al abrirla.
    private readonly SemaphoreSlim _slots = new(2);

    public Task<ProcessedImage> CreateProfilePhotoAsync(
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        return RunAsync(() => CreateProfilePhoto(content), cancellationToken);
    }

    public Task<ProcessedImage> CreatePreviewAsync(
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        return RunAsync(() => CreatePreview(content), cancellationToken);
    }

    private async Task<ProcessedImage> RunAsync(
        Func<ProcessedImage> process,
        CancellationToken cancellationToken)
    {
        await _slots.WaitAsync(cancellationToken);

        try
        {
            return process();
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
        using var codec = OpenCodec(data);

        var shortSide = Math.Min(codec.Info.Width, codec.Info.Height);
        using var source = Decode(codec, ProfilePhotoSize / (float)shortSide);
        using var colorSpace = SKColorSpace.CreateSrgb();
        using var surface = SKSurface.Create(new SKImageInfo(
            ProfilePhotoSize,
            ProfilePhotoSize,
            SKColorType.Rgba8888,
            SKAlphaType.Premul,
            colorSpace));

        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        ApplyOrientation(
            canvas,
            codec.EncodedOrigin,
            ProfilePhotoSize,
            ProfilePhotoSize);

        var side = Math.Min(source.Width, source.Height);
        var left = (source.Width - side) / 2f;
        var top = (source.Height - side) / 2f;

        canvas.DrawImage(
            source,
            new SKRect(left, top, left + side, top + side),
            new SKRect(0, 0, ProfilePhotoSize, ProfilePhotoSize),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        return Encode(surface);
    }

    private static ProcessedImage CreatePreview(byte[] content)
    {
        using var data = SKData.CreateCopy(content);
        using var codec = OpenCodec(data);

        var info = codec.Info;
        var scale = Math.Min(
            1f,
            PreviewMaxSide / (float)Math.Max(info.Width, info.Height));
        using var source = Decode(codec, scale);

        // Medidas antes de girar la imagen.
        var width = Math.Max(1, (int)MathF.Round(info.Width * scale));
        var height = Math.Max(1, (int)MathF.Round(info.Height * scale));
        var turned = codec.EncodedOrigin is SKEncodedOrigin.LeftTop
            or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom
            or SKEncodedOrigin.LeftBottom;
        var finalWidth = turned ? height : width;
        var finalHeight = turned ? width : height;

        using var colorSpace = SKColorSpace.CreateSrgb();
        using var surface = SKSurface.Create(new SKImageInfo(
            finalWidth,
            finalHeight,
            SKColorType.Rgba8888,
            SKAlphaType.Premul,
            colorSpace));

        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        ApplyOrientation(canvas, codec.EncodedOrigin, finalWidth, finalHeight);
        canvas.DrawImage(
            source,
            new SKRect(0, 0, width, height),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        return Encode(surface);
    }

    private static ProcessedImage Encode(SKSurface surface)
    {
        using var image = surface.Snapshot();
        using var encoded = image.Encode(SKEncodedImageFormat.Webp, WebpQuality);

        return new ProcessedImage(encoded.ToArray(), "image/webp");
    }

    private static SKCodec OpenCodec(SKData data)
    {
        var codec = SKCodec.Create(data);

        if (codec is null
            || codec.EncodedFormat is not (
                SKEncodedImageFormat.Jpeg
                or SKEncodedImageFormat.Png
                or SKEncodedImageFormat.Webp))
        {
            codec?.Dispose();
            throw new ValidationException("La imagen debe ser JPEG, PNG o WebP.");
        }

        if ((long)codec.Info.Width * codec.Info.Height > MaxPixels)
        {
            codec.Dispose();
            throw new ValidationException(
                "La imagen no puede superar los 40 megapíxeles.");
        }

        return codec;
    }

    private static SKImage Decode(SKCodec codec, float scale)
    {
        // JPEG se puede abrir ya reducido, lo que ahorra memoria y tiempo. Nunca más pequeño de
        // lo necesario, para no tener que ampliarlo.
        scale = Math.Min(1f, scale);
        var size = codec.GetScaledDimensions(scale);

        if (size.Width < (int)(codec.Info.Width * scale)
            || size.Height < (int)(codec.Info.Height * scale))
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
    private static void ApplyOrientation(
        SKCanvas canvas,
        SKEncodedOrigin origin,
        float width,
        float height)
    {
        var matrix = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, width, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, width, -1, 0, height, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, height, 0, 0, 1),
            _ => SKMatrix.Identity
        };

        canvas.Concat(in matrix);
    }
}
